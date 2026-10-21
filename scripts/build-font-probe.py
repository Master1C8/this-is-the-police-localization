#!/usr/bin/env python3
"""Extend SDF en-dash strokes into em dashes on NEW, custom-locale atlases.

No original atlas/asset is modified. The center of a straight stroke is extended
without scaling its caps or distance field. Final corpus font work remains separate.
"""
import argparse, copy, hashlib, json, math
from pathlib import Path
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
A=ROOT/'localization/assets'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--output',type=Path,required=True);args=ap.parse_args()
    out=args.output.resolve();out.relative_to(ROOT)
    if out.exists():raise SystemExit('Refusing to overwrite prior font evidence')
    out.mkdir(parents=True)
    objects={(r['asset'],r['pathId']):r for r in json.loads((A/'objects.json').read_text())}
    records=[]
    for f in json.loads((A/'fonts/index.json').read_text()):
        t=json.loads((A/f['output']).read_text());glyphs=t['m_glyphInfoList']
        if len(glyphs)>1000 or not any(g['id']==8211 for g in glyphs):continue
        assert not any(g['id']==8212 for g in glyphs)
        atlas=t['atlas'];assert atlas['m_FileID']==0
        src=A/objects[(f['asset'],atlas['m_PathID'])]['output']
        source_sha=sha(src)
        assert source_sha==objects[(f['asset'],atlas['m_PathID'])]['sha256'], 'Source atlas changed'
        image=Image.open(src).convert('RGBA');W,H=image.size
        dash=next(g for g in glyphs if g['id']==8211);pad=10
        sx,sy=int(dash['x']),int(dash['y'])
        sw,sh=math.ceil(dash['width']),math.ceil(dash['height'])
        # This TMP generation stores atlas glyph y from the TOP. Its renderer
        # explicitly computes UV.y = 1 - (glyph.y + ...)/AtlasHeight.
        crop=image.crop((sx-pad,sy-pad,sx+sw+pad,sy+sh+pad))
        assert crop.getchannel('A').getextrema()[1]>128, 'Expected a visible SDF stroke'
        extra=max(1,round(t['m_fontInfo']['PointSize']-dash['xAdvance']))
        nw,nh=crop.width+extra,crop.height
        extended=Image.new('RGBA',(nw,nh),(255,255,255,0));middle=crop.width//2
        extended.paste(crop.crop((0,0,middle,crop.height)),(0,0))
        for x in range(extra):extended.paste(crop.crop((middle,0,middle+1,crop.height)),(middle+x,0))
        extended.paste(crop.crop((middle,0,crop.width,crop.height)),(middle+extra,0))
        # Both original caps and every source column stay bit-exact.
        assert extended.crop((0,0,middle,nh)).tobytes()==crop.crop((0,0,middle,nh)).tobytes()
        assert extended.crop((middle+extra,0,nw,nh)).tobytes()==crop.crop((middle,0,crop.width,nh)).tobytes()
        # Original atlases are densely packed. Use a small NEW fallback atlas
        # rather than overlapping cells or enlarging/replacing an original.
        FW=2**math.ceil(math.log2(nw+4));FH=2**math.ceil(math.log2(nh+4))
        image=Image.new('RGBA',(FW,FH),(255,255,255,0));x=y=2;image.paste(extended,(x,y))
        glyph=copy.deepcopy(dash);glyph.update(id=8212,x=float(x+pad),y=float(y+pad),
            width=dash['width']+extra,xAdvance=dash['xAdvance']+extra)
        name=f['asset']+'-'+str(f['pathId'])
        path=out/(name+'.png');image.save(path)
        record={'name':f['name'],'atlas':path.name,'glyph':glyph}
        (out/(name+'.json')).write_text(json.dumps(record,indent=2)+'\n')
        records.append(dict(record,sourceFontSha256=sha(A/f['output']),sourceAtlasSha256=sha(src),
            newAtlasSha256=sha(path),originalAtlasUnchanged=sha(src)==source_sha,
            atlasSize=[FW,FH],extendedColumns=extra))
    (out/'index.json').write_text(json.dumps({'fonts':records,'status':'static-passed-runtime-pending',
        'method':'Extend existing straight en-dash stroke at center; preserve original caps and SDF values. New atlas files only.',
        'provenance':'Locally derived from the installed game SDF font strokes. No external font or translated artwork used. Redistribution rights for commercial source assets are not asserted.',
        'originalAssetsModified':False},indent=2)+'\n')
    print('Prepared',len(records),'new fallback font probe atlases; originals unchanged; runtime pending')

if __name__=='__main__':main()
