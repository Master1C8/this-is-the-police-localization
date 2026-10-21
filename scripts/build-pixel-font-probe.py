#!/usr/bin/env python3
"""Build OFL Cyrillic fallback candidates for pixel and narrow LCD font roles."""
import argparse, hashlib, json, math, shutil
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt
from fontTools.ttLib import TTFont

ROOT=Path(__file__).resolve().parents[1]
VENDOR=ROOT/'localization/fonts/vendor/press-start-2p'
FONT=VENDOR/'PressStart2P-Regular.ttf'
RU='АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя'
EXTRA='«»“”„’–—…№'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--output',type=Path,required=True);ap.add_argument('--locale',choices=['ru'],required=True);ap.add_argument('--roles',choices=['pixel','lcd','all'],default='pixel');a=ap.parse_args()
    out=a.output.resolve();out.relative_to(ROOT)
    if out.exists():raise SystemExit('Refusing to overwrite a prior candidate')
    assert sha(FONT)=='034c77f1f05ec89421e4a63f0e3a4ca1ecf852cc6d2bf611f126f275728e017d'
    tt=TTFont(FONT);cmap=tt.getBestCmap();characters=sorted(set(RU+EXTRA),key=ord)
    missing=[c for c in characters if ord(c) not in cmap];assert not missing,repr(missing)
    out.mkdir(parents=True)
    for name in ['OFL.txt','FONTLOG.txt','provenance.json']:shutil.copy2(VENDOR/name,out/name)
    pil=ImageFont.truetype(str(FONT),112);assert pil.getname()[0]=='Press Start 2P'
    cap=-pil.getbbox('H',anchor='ls')[1];spread=8;super_sample=4;pad=spread+3
    records=[]
    roles=[]
    if a.roles in ['pixel','all']:roles += [('sharedassets12.assets',248),('sharedassets13.assets',117)]
    if a.roles in ['lcd','all']:roles += [('resources.assets',38774)]
    for asset,pid in roles:
        source=ROOT/'localization/assets/fonts'/asset/(str(pid)+'.json')
        d=json.loads(source.read_text());info=d['m_fontInfo'];ratio=info['CapHeight']/cap
        cell=next(g['xAdvance'] for g in d['m_glyphInfoList'] if g['id']==65)
        atlas=Image.new('RGBA',(1024,1024),(255,255,255,0));cursor_x=cursor_y=1;row_h=0;glyphs=[]
        for char in characters:
            # Original Silkscreen A/a atlas cells were compared bit-exact: its
            # lowercase displays uppercase. Preserve that typographic behavior.
            visible=char.upper() if char in RU else char
            raw=Image.new('L',(240,260));draw=ImageDraw.Draw(raw);base_x,base_y=40,200
            draw.text((base_x,base_y),visible,font=pil,fill=255,anchor='ls')
            bbox=raw.getbbox();assert bbox,char
            left,top,right,bottom=bbox
            # Keep the LCD's original narrow monospaced cell. Its display has
            # seven cells; a square pixel face at cap-height scale overlaps them.
            ratio_x=min(ratio,(cell-2)/(right-left)) if pid==38774 else ratio
            w=(right-left)*ratio_x;h=(bottom-top)*ratio
            tw,th=math.ceil(w)+2*pad,math.ceil(h)+2*pad
            transform=(1/(ratio_x*super_sample),0,left-pad/ratio_x,
                       0,1/(ratio*super_sample),top-pad/ratio)
            mask=raw.transform((tw*super_sample,th*super_sample),Image.Transform.AFFINE,transform,Image.Resampling.BICUBIC)
            binary=np.array(mask)>=128
            signed=np.where(binary,distance_transform_edt(binary)-.5,
                            -(distance_transform_edt(~binary)-.5))/super_sample
            alpha=Image.fromarray(np.clip(128+signed*127/spread,0,255).astype(np.uint8),'L')
            alpha=alpha.resize((tw,th),Image.Resampling.LANCZOS)
            tile=Image.new('RGBA',(tw,th),(255,255,255,0));tile.putalpha(alpha)
            if cursor_x+tw>=atlas.width:cursor_x=1;cursor_y+=row_h+1;row_h=0
            assert cursor_y+th<atlas.height,'Atlas capacity exceeded'
            atlas.paste(tile,(cursor_x,cursor_y))
            original_advance=pil.getlength(visible)*ratio_x
            xoffset=(cell-w)/2 if pid==38774 else (left-base_x)*ratio_x+(cell-original_advance)/2
            glyphs.append(dict(id=ord(char),x=float(cursor_x+pad),y=float(cursor_y+pad),
                width=w,height=h,xOffset=xoffset,yOffset=(base_y-top)*ratio,xAdvance=cell,scale=1.0))
            cursor_x+=tw+1;row_h=max(row_h,th)
        name=('vn-revival-digital-' if pid==38774 else 'vn-revival-pixel-')+str(pid);png=out/(name+'.png');atlas.save(png)
        record=dict(name=d['m_Name'],familyName='VN Revival Digital Cyrillic' if pid==38774 else 'VN Revival Pixel Cyrillic',atlas=png.name,
                    glyphs=glyphs,spread=spread)
        (out/(name+'.json')).write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n')
        records.append(dict(name=d['m_Name'],sourceFontSha256=sha(source),glyphs=len(glyphs),
            atlasSha256=sha(png),atlasSize=list(atlas.size),pointSize=info['PointSize'],
            capHeight=info['CapHeight'],cellAdvance=cell,lowercaseDisplay='uppercase as in source LCDMono2' if pid==38774 else 'uppercase as in source Silkscreen',
            maxAscender=max(g['yOffset'] for g in glyphs),minDescender=min(g['yOffset']-g['height'] for g in glyphs),
            horizontalPolicy='fit within original narrow cell with one-unit margins' if pid==38774 else 'original cap-height scale'))
    receipt=dict(status='static-passed-runtime-pending',locale=a.locale,roles=a.roles,fonts=records,
        upstreamFace=pil.getname(),upstreamVersion=tt['name'].getDebugName(5),fontSha256=sha(FONT),
        requiredCharacters=RU+EXTRA,cmapMissing=[],originalGameAssetsModified=False,
        license='SIL Open Font License 1.1; derived names VN Revival Pixel Cyrillic and/or VN Revival Digital Cyrillic, as recorded in each font config',
        method='Scale the common baseline and cap height, retain the game role cell advance; signed-distance fallback atlas only.')
    (out/'index.json').write_text(json.dumps(receipt,ensure_ascii=False,indent=2)+'\n')
    (out/'DERIVATION.md').write_text('# VN Revival Cyrillic fallback candidates\n\nDerived from pinned Press Start 2P under SIL OFL 1.1.\nRole-specific baseline/cap metrics and original monospaced advances.\nOriginal Silkscreen and LCD A/a bitmap equality was verified; lowercase uses uppercase shapes.\nLCD glyphs fit inside the original narrow cell. Original atlases stay untouched.\nDerived resource names are VN Revival Pixel Cyrillic and VN Revival Digital Cyrillic, as applicable.\nRetain OFL.txt, FONTLOG.txt and copyright notices with distribution.\nRuntime readability remains pending.\n')
    print(json.dumps(receipt,ensure_ascii=False,indent=2))

if __name__=='__main__':main()
