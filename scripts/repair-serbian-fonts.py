#!/usr/bin/env python3
"""Build face-specific Serbian fallbacks and derive both offline release payloads.

Preserves all native glyphs, translation bytes and other locale helpers. Uses
the game's embedded Roboto faces and pinned licensed upstream family files.
"""
import argparse
import hashlib
import io
import json
import math
from pathlib import Path
import shutil
import subprocess
import zipfile

import freetype
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

ROOT=Path(__file__).resolve().parents[1]
VENDOR=ROOT/'localization/fonts/vendor/serbian-roles'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text())
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n')

def finalize_licenses(payload):
    """Bind every new license to Serbian's selected-language install manifest."""
    cat=read(payload/'catalog.json');lang=next(l for l in cat['languages'] if l['siteLocale']=='sr');m=read(payload/lang['manifest'])
    for f in sorted(VENDOR.iterdir()):
        if f.suffix not in ['.txt','.json']:continue
        name='SerbianRoles-'+f.name;shutil.copyfile(f,payload/'LICENSES'/name);m['licenseFiles'][name]=sha(f)
    write(payload/lang['manifest'],m)
    cat['files']={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file() and f.name!='catalog.json'};write(payload/'catalog.json',cat)

def atlas(font_path,source,required,folder,slug):
    tt=TTFont(font_path);cmap=tt.getBestCmap();assert not required-set(cmap),(font_path,required-set(cmap))
    native=source['m_fontInfo'];point=64.;cap=native['CapHeight']*point/native['PointSize']
    # Normalize the common cap line, never individual glyph heights. Keep
    # descenders and shared baseline from the actual family face.
    source_cap=tt['OS/2'].sCapHeight
    scale=cap/(source_cap*point/tt['head'].unitsPerEm)
    face=freetype.Face(str(font_path));face.set_char_size(round(256*scale*64))
    tiles=[];pad=11;spread=8
    for cp in sorted(required):
        face.load_char(chr(cp),freetype.FT_LOAD_RENDER|freetype.FT_LOAD_NO_HINTING)
        g=face.glyph;b=g.bitmap;w=math.ceil(b.width/4);h=math.ceil(b.rows/4)
        advance=tt['hmtx'].metrics[cmap[cp]][0]*point*scale/tt['head'].unitsPerEm
        assert advance>0
        mask=np.zeros(((h+2*pad)*4,(w+2*pad)*4),dtype=np.uint8)
        mask[pad*4:pad*4+b.rows,pad*4:pad*4+b.width]=np.frombuffer(bytes(b.buffer),dtype=np.uint8).reshape(b.rows,abs(b.pitch))[:,:b.width]
        inside=mask>=128;signed=np.where(inside,distance_transform_edt(inside)-.5,-(distance_transform_edt(~inside)-.5))/4
        alpha=Image.fromarray(np.clip(128+signed*127/spread,0,255).astype(np.uint8)).resize((w+2*pad,h+2*pad),Image.Resampling.LANCZOS)
        tile=Image.new('RGBA',alpha.size,(255,255,255,0));tile.putalpha(alpha)
        tiles.append((tile,dict(id=cp,width=float(w),height=float(h),xOffset=g.bitmap_left/4,yOffset=g.bitmap_top/4,xAdvance=advance,scale=1.)))
    size=256
    while True:
        x=y=1;row=0;positions=[]
        for tile,g in tiles:
            if x+tile.width>=size:x=1;y+=row+1;row=0
            if y+tile.height>=size:break
            positions.append((x,y));x+=tile.width+1;row=max(row,tile.height)
        if len(positions)==len(tiles):break
        size*=2;assert size<=4096
    im=Image.new('RGBA',(size,size),(255,255,255,0));glyphs=[]
    for (tile,g),(x,y) in zip(tiles,positions):
        im.paste(tile,(x,y));g.update(x=float(x+pad),y=float(y+pad));glyphs.append(g)
    name=source['m_Name'];png=slug+'.png';im.save(folder/png)
    record=dict(name='*:'+name,familyName='VN Revival Serbian '+name,atlas=png,atlasSize=size,glyphs=glyphs,spread=spread,pointSize=point,capHeight=cap,ascender=max(g['yOffset'] for g in glyphs),descender=min(g['yOffset']-g['height'] for g in glyphs),catalogScale=1)
    write(folder/(slug+'.json'),record)
    return dict(face=name,fontSha256=sha(font_path),weight=tt['OS/2'].usWeightClass,capHeight=cap,scale=scale,codepoints=sorted(required),recordSha256=sha(folder/(slug+'.json')),atlasSha256=sha(folder/png))

def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--output',required=True,type=Path);a=p.parse_args()
    out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists();out.mkdir(parents=True)
    pin=read(VENDOR/'provenance.json')
    for n,h in pin['files'].items():assert sha(ROOT/n)==h,n
    mac=ROOT/'localization/candidates/direction-repair-macos-20261024-01/ModPayload'
    win=ROOT/'localization/candidates/direction-repair-windows-20261024-01/ModPayload'
    catalog=read(mac/'catalog.json');lang=next(l for l in catalog['languages'] if l['siteLocale']=='sr');manifest=read(mac/lang['manifest'])
    helper=next(e for e in manifest['entries'] if e['path'].endswith('/VnrFontRuntime.dll'))
    old=out/'old.dll';old.write_bytes((mac/helper['payload']).read_bytes());assert sha(old)==helper['outputSha256']
    resources=out/'resources';subprocess.run(['dotnet',str(ROOT/'scripts/runtime-resources/bin/Debug/net8.0/RuntimeResources.dll'),str(old),str(resources)],check=True)
    originals=read(resources/'resources.json');roles=[]
    fonts=out/'fonts';fonts.mkdir()
    sources={'Roboto-Regular SDF':'Roboto-Regular.ttf','RobotoCondensed-Regular SDF':'RobotoCondensed-Regular.ttf','RobotoSlab-Regular SDF':'RobotoSlab.ttf','Lato-Black SDF':'Lato-Black.ttf','OpenSans-ExtraBold SDF':'OpenSans.ttf','MarckScript-Regular SDF':'MarckScript-Regular.ttf','GiveYouGlory SDF':'MarckScript-Regular.ttf','GloriaHallelujah SDF':'MarckScript-Regular.ttf','NothingYouCouldDo SDF':'MarckScript-Regular.ttf'}
    for role,n in [('Roboto-Black SDF','95.ttf'),('Roboto-Bold SDF','96.ttf'),('Roboto-Thin SDF','97.ttf')]:sources[role]=ROOT/'localization/assets/fonts/sharedassets0.assets'/n
    # Only script characters missing from each face are added. ASCII, common
    # Cyrillic, spacing and every native glyph retain their exact original data.
    candidate=ROOT/read(ROOT/'localization/runtime-locales.json')['locales']['sr']['candidatePath']
    assert sha(candidate)==manifest['candidateSha256']
    corpus=''.join(json.loads(line)['target'] for line in candidate.read_text().splitlines())+'ЂђЈјЉљЊњЋћЏџ'
    required={ord(c) for c in corpus+corpus.upper() if '\u0400'<=c<='\u04ff'}
    index=read(ROOT/'localization/assets/fonts/index.json')
    for i,(role,file) in enumerate(sources.items()):
        font_path=file if isinstance(file,Path) else VENDOR/file
        font=TTFont(font_path)
        if 'fvar' in font:
            axes={ax.axisTag:(800 if role=='OpenSans-ExtraBold SDF' and ax.axisTag=='wght' else ax.defaultValue) for ax in font['fvar'].axes}
            font=instantiateVariableFont(font,axes,inplace=False);font_path=fonts/(role.replace(' ','-')+'.ttf');font.save(font_path)
        native=read(ROOT/'localization/assets'/next(r['output'] for r in index if r['name']==role))
        missing=required-{g['id'] for g in native['m_glyphInfoList']}
        assert missing
        roles.append(atlas(font_path,native,missing,resources,'serbian-role-'+str(i)))
    # Exact old resources are retained, with only optional role records added.
    for name,h in originals.items():
        f=resources/('shaping-map.tsv' if name=='VNRevival.ShapingMap' else name[len('VNRevival.Fonts.'):]);assert sha(f)==h
    (out/'LocaleFontRuntime.cs').write_text((ROOT/'scripts/visual-qa/LocaleFontRuntime.cs').read_text().replace('LOCALE_ID','1021'))
    shutil.copyfile(ROOT/'scripts/visual-qa/LocaleTextShaper.cs',out/'LocaleTextShaper.cs')
    managed=Path('/Applications/This Is the Police.app/Contents/Resources/Data/Managed')
    dll=out/'VnrFontRuntime.dll';args=['dotnet','/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/sdk/8.0.131/Roslyn/bincore/csc.dll','-noconfig','-nostdlib','-target:library','-out:'+str(dll)]
    args+=['-r:'+str(managed/n) for n in ['mscorlib.dll','System.dll','System.Core.dll','UnityEngine.dll','UnityEngine.UI.dll','Assembly-CSharp.dll']]
    args+=['-resource:'+str(f)+',VNRevival.Fonts.'+f.name for f in sorted(resources.iterdir()) if f.suffix in ['.json','.png'] and f.name!='resources.json']
    args+=['-resource:'+str(resources/'shaping-map.tsv')+',VNRevival.ShapingMap',str(out/'LocaleFontRuntime.cs'),str(out/'LocaleTextShaper.cs')]
    subprocess.run(args,check=True)
    for platform,src in [('macos',mac),('windows',win)]:
        target=out/platform/'ModPayload';shutil.copytree(src,target)
        cat=read(src/'catalog.json')
        for n,h in cat['files'].items():assert sha(src/n)==h
        lang=next(l for l in cat['languages'] if l['siteLocale']=='sr');m=read(target/lang['manifest']);entry=next(e for e in m['entries'] if e['path'].endswith('/VnrFontRuntime.dll'))
        blob=target/entry['payload'];old_bytes=zipfile.ZipFile(blob).read('file') if entry.get('compressed') else blob.read_bytes()
        assert hashlib.sha256(old_bytes).hexdigest()==helper['outputSha256'],'Platform helper mismatch'
        name='blobs/'+sha(dll)+('.vnrzip' if entry.get('compressed') else '.dll');dest=target/name
        if entry.get('compressed'):
            with zipfile.ZipFile(dest,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:z.writestr('file',dll.read_bytes())
            with zipfile.ZipFile(dest) as z:assert z.read('file')==dll.read_bytes()
            entry['payloadSha256']=sha(dest)
        else:shutil.copyfile(dll,dest)
        entry.update(payload=name,outputSha256=sha(dll),outputBytes=dll.stat().st_size)
        write(target/lang['manifest'],m)
        licenses=target/'LICENSES'/'serbian-roles';licenses.mkdir()
        for f in VENDOR.glob('*txt'):shutil.copyfile(f,licenses/f.name)
        # Keep old content-addressed blob: other manifests may share it.
        cat['files']={str(f.relative_to(target)):sha(f) for f in target.rglob('*') if f.is_file() and f.name!='catalog.json'};write(target/'catalog.json',cat)
        finalize_licenses(target)
        for l in cat['languages']:
            if l['siteLocale']!='sr':assert (target/l['manifest']).read_bytes()==(src/l['manifest']).read_bytes()
        for before,after in zip(read(src/lang['manifest'])['entries'],m['entries']):
            if not before['path'].endswith('/VnrFontRuntime.dll'):assert before==after
    write(out/'repair-receipt.json',dict(status='compiled-awaiting-native-review',locale='sr',candidateSha256=sha(candidate),helperSha256=sha(dll),roles=roles,originalResources=originals,otherLocaleManifestsExact=True,allTranslationAndGamePatchesExact=True,compilerArgs=args,recipeSha256=sha(Path(__file__))))
    print(json.dumps(dict(output=str(out),roles=len(roles),helperSha256=sha(dll))))

if __name__=='__main__':main()
