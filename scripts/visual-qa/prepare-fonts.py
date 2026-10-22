#!/usr/bin/env python3
"""Generate additive locale glyphs and optional HarfBuzz maps from pinned OFL fonts."""
import argparse
import copy
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import re
import shutil
import subprocess
import unicodedata

import freetype
import fontTools
import uharfbuzz
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt
from fontTools.ttLib import TTFont

ROOT=Path(__file__).resolve().parents[2]
VENDOR=ROOT/'localization/fonts/vendor/noto-qa'
def read(p):return json.loads(p.read_text())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n')
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--locale',required=True);p.add_argument('--output',type=Path,required=True);p.add_argument('--catalog-scale',type=float,default=1);p.add_argument('--candidate',type=Path,help='Explicit immutable installer/editorial candidate; never read a changing worker file');a=p.parse_args();out=a.output.absolute();out.relative_to(ROOT/'localization');assert not out.exists();assert .7<=a.catalog_scale<=1
 assert fontTools.__version__=='4.60.2' and uharfbuzz.__version__=='0.51.7','Pinned shaping tools required'
 progress=read(ROOT/'localization/multilingual/locales'/a.locale/'progress.json');assert progress['translatedDistinctKeys']==progress['totalTranslatableDistinctKeys']==8229
 candidate=a.candidate.resolve() if a.candidate else Path(progress['draftFile']).resolve();candidate.relative_to(ROOT)
 if not a.candidate:assert sha(candidate)==progress['artifactHashes'][progress['draftFile']]
 rows=[json.loads(x) for x in candidate.read_text().splitlines()]
 corpus=sorted({r['target'] for r in rows});assert all(isinstance(x,str) for x in corpus)
 assert not any(0xE000<=ord(c)<=0xF8FF for value in corpus for c in value),'Authored text must not already contain prepared PUA glyphs'
 provenance=read(VENDOR/'provenance.json');complex_mode=a.locale in ['ar','fa','he','hi','th'];font_name={'ko':'NotoSansCJKkr-Regular.otf','zh-TW':'NotoSansCJKtc-Regular.otf','ar':'NotoSansArabicLatin-Regular.ttf','fa':'NotoSansArabicLatin-Regular.ttf','he':'NotoSansHebrewLatin-Regular.ttf','hi':'NotoSansDevanagariLatin-Regular.ttf','th':'NotoSansThaiLatin-Regular.ttf'}.get(a.locale,'NotoSans-Regular.ttf');font=VENDOR/font_name;assert sha(font)==provenance['outputs'][font_name]['sha256']
 out.mkdir(parents=True);mapping={};spans={};instances=[];right=False;mode=0;recipe=None
 config=read(ROOT/'localization/runtime-locales.json')['locales'][a.locale];culture=config.get('cultureDataLocale',config['culture'])
 culture_data=json.loads(subprocess.check_output(['/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/dotnet',str(ROOT/'scripts/locale-qa-adapter/bin/Debug/net8.0/LocaleQaAdapter.dll'),'--culture',culture],text=True));write(out/'culture-strings.json',culture_data)
 corpus=sorted(set(corpus)|set(culture_data['strings']))
 available=set()
 for r in read(ROOT/'localization/assets/fonts/index.json'):available.update(g['id'] for g in read(ROOT/'localization/assets'/r['output'])['m_glyphInfoList'])
 if complex_mode:
  recipe=Path(__file__).with_name('font-tools')/'sonic-complex-fonts.py';assert sha(recipe)==provenance['complexRecipeSha256'];spec=importlib.util.spec_from_file_location('sonic_complex',recipe);module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
  # This game uses <b> as well as ordinary TMP rich-text tags. Placeholders
  # such as <RandomSurname> are resolved by native code, never treated as tags.
  module.KNOWN_TMP_TAG=re.compile(r'<br\s*/?>|</?(?:b|i|u|s|color|size|style)(?:=[^<>]*)?>',re.I)
  class GameFontAugmenter(module.FontAugmenter):
   def is_script_character(self,c):return super().is_script_character(c) and not c.isdigit()
   def compensate_ltr_run(self,value):
    if self.spec['baseDirection']!='R' or not any(unicodedata.bidirectional(c) in {'L','EN','AN'} for c in value):return value
    start=0;end=len(value)
    while start<end and (value[start].isspace() or value[start] in ":;,،؛"):start+=1
    while end>start and value[end-1].isspace():end-=1
    return value[:start]+value[start:end][::-1]+value[end:]
  augmenter=GameFontAugmenter(font,module.LOCALE_SPECS[a.locale]);right=augmenter.spec['baseDirection']=='R';mode={'ar':1,'fa':1,'he':2,'hi':3,'th':4}[a.locale]
  for text in corpus:
   shaped=augmenter.shape_rich_text(text)
   if shaped!=text:module.validate_shaped_value(text,shaped,augmenter,a.locale);mapping[text]=shaped
  font=out/'shaped-font.ttf';augmenter.save(font);spans=augmenter.span_mappings;instances=augmenter.rows
  required={int(r['codepoint'][2:],16) for r in instances}
  assert not required & available,'Prepared PUA collides with original game glyphs'
  required.update(ord(c) for text in corpus for c in text if not augmenter.is_span_character(c) and not c.isspace() and not unicodedata.category(c).startswith('C'))
 else:
  # Uppercase labels are transformed by native TMP after lookup.
  # A glyph in an unrelated native face is not reachable from every window.
  # Supply the full locale alphabet in the direct additive fallback. Existing
  # native glyphs still take precedence; source faces/atlases stay unchanged.
  required={ord(c) for text in corpus for c in text+text.upper() if not c.isspace() and not unicodedata.category(c).startswith('C')}
 required.add(32)
 tt=TTFont(font);cmap=tt.getBestCmap();missing=sorted(required-set(cmap));assert not missing,missing
 face=freetype.Face(str(font));face.set_pixel_sizes(0,256);upem=tt['head'].unitsPerEm;glyph_order=tt.getGlyphOrder();point=64.;spread=8;pad=11;tiles=[]
 for cp in sorted(required):
  name=cmap[cp];gid=tt.getGlyphID(name);face.load_glyph(gid,freetype.FT_LOAD_RENDER | freetype.FT_LOAD_NO_HINTING);g=face.glyph;bitmap=g.bitmap
  advance=tt['hmtx'].metrics[name][0]*point/upem
  if bitmap.width==0 or bitmap.rows==0:
   assert cp==32 or advance==0,(cp,advance);tiles.append((cp,None,{'id':cp,'x':0.,'y':0.,'width':0.,'height':0.,'xOffset':0.,'yOffset':0.,'xAdvance':advance,'scale':1.}));continue
  raw=np.frombuffer(bytes(bitmap.buffer),dtype=np.uint8).reshape(bitmap.rows,abs(bitmap.pitch))[:,:bitmap.width];width=math.ceil(bitmap.width/4);height=math.ceil(bitmap.rows/4)
  mask=np.zeros(((height+pad*2)*4,(width+pad*2)*4),dtype=np.uint8);mask[pad*4:pad*4+bitmap.rows,pad*4:pad*4+bitmap.width]=raw;inside=mask>=128
  signed=np.where(inside,distance_transform_edt(inside)-.5,-(distance_transform_edt(~inside)-.5))/4
  alpha=Image.fromarray(np.clip(128+signed*127/spread,0,255).astype(np.uint8)).resize((width+pad*2,height+pad*2),Image.Resampling.LANCZOS);tile=Image.new('RGBA',alpha.size,(255,255,255,0));tile.putalpha(alpha)
  glyph={'id':cp,'width':float(width),'height':float(height),'xOffset':g.bitmap_left/4,'yOffset':g.bitmap_top/4,'xAdvance':advance,'scale':1.}
  assert advance>=0;tiles.append((cp,tile,glyph))
 size=256
 while True:
  x=y=1;row_h=0;placements=[]
  for cp,tile,glyph in tiles:
   if tile is None:placements.append((None,glyph));continue
   if x+tile.width>=size:x=1;y+=row_h+1;row_h=0
   if y+tile.height>=size:break
   placements.append(((x,y),glyph));x+=tile.width+1;row_h=max(row_h,tile.height)
  if len(placements)==len(tiles):break
  size*=2;assert size<=8192,'Atlas capacity exceeded; use a justified multi-atlas mechanism'
 atlas=Image.new('RGBA',(size,size),(255,255,255,0));glyphs=[]
 for (_,tile,glyph),(position,_) in zip(tiles,placements):
  if position is not None:atlas.paste(tile,position);glyph.update(x=float(position[0]+pad),y=float(position[1]+pad))
  glyphs.append(glyph)
 atlas_path=out/'locale.png';atlas.save(atlas_path);cap=tt['OS/2'].sCapHeight*point/upem if hasattr(tt['OS/2'],'sCapHeight') else 46.
 record={'name':'*','familyName':'VN Revival '+a.locale+' additive fallback','atlas':atlas_path.name,'atlasSize':size,'glyphs':glyphs,'spread':spread,'pointSize':point,'capHeight':cap,'ascender':max(g['yOffset'] for g in glyphs),'descender':min(g['yOffset']-g['height'] for g in glyphs),'catalogScale':a.catalog_scale};write(out/'locale.json',record)
 import base64
 enc=lambda s:base64.b64encode(s.encode()).decode()
 with (out/'shaping-map.tsv').open('w') as f:
  f.write(f'VNREVIVAL1\t{mode}\t{int(right)}\n')
  for kind,data in [('E',mapping),('S',spans)]:
   for logical,shaped in sorted(data.items()):f.write(f'{kind}\t{enc(logical)}\t{enc(shaped)}\n')
 shutil.copyfile(VENDOR/'OFL-1.1.txt',out/'OFL-1.1.txt')
 report={'locale':a.locale,'candidateSha256':sha(candidate),'sourceFont':font_name,'sourceFontSha256':provenance['outputs'][font_name]['sha256'],'preparedFontSha256':sha(font),'fontTools':'4.60.2','harfBuzz':'0.51.7','privateUseGlyphInstances':len(instances),'exactMappings':len(mapping),'spanMappings':len(spans),'rightToLeft':right,'glyphCount':len(glyphs),'glyphCodepoints':sorted(required),'atlasSize':[size,size],'atlasSha256':sha(atlas_path),'shapingMapSha256':sha(out/'shaping-map.tsv'),'recordSha256':sha(out/'locale.json'),'minAdvance':min(g['xAdvance'] for g in glyphs),'spaceAdvance':next(g['xAdvance'] for g in glyphs if g['id']==32),'authoredTranslationsModified':False,'scriptRecipeSha256':sha(recipe) if recipe else None,'license':'OFL-1.1','runtime':'not-run','visual':'pending','method':'Complete direct fallback for locale corpus; native glyphs take precedence. Complex scripts use corpus-bound positioned HarfBuzz instances. One shared baseline at64px with positive space advance. Original game glyphs/atlases preserved.'};assert report['spaceAdvance']>0;write(out/'font-evidence.json',report);print(json.dumps({k:report[k] for k in ['locale','glyphCount','privateUseGlyphInstances','atlasSize','exactMappings','spanMappings','runtime']}))

if __name__=='__main__':main()
