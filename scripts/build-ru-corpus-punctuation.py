#!/usr/bin/env python3
"""Prepare corpus-required punctuation from each original face's own glyphs."""
import argparse
import copy
import hashlib
import json
import math
from pathlib import Path
from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[1]

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def edt_1d(values):
    """Exact squared Euclidean distance transform via a parabola envelope."""
    n = len(values)
    vertices = [0] * n
    bounds = [-float('inf')] + [float('inf')] * n
    last = 0
    for q in range(1, n):
        while True:
            v = vertices[last]
            crossing = ((values[q] + q*q) - (values[v] + v*v)) / (2*(q-v))
            if crossing > bounds[last] or last == 0:
                break
            last -= 1
        last += 1
        vertices[last] = q
        bounds[last] = crossing
        bounds[last+1] = float('inf')
    result = []
    index = 0
    for q in range(n):
        while bounds[index+1] < q:
            index += 1
        delta = q - vertices[index]
        result.append(delta*delta + values[vertices[index]])
    return result

def distances(mask, seeds_are_ink):
    width, height = mask.size
    pixels = list(mask.getdata())
    intermediate = [None] * (width*height)
    for x in range(width):
        values = [0.0 if bool(pixels[y*width+x]) == seeds_are_ink else 1e9 for y in range(height)]
        for y, value in enumerate(edt_1d(values)):
            intermediate[y*width+x] = value
    result = []
    for y in range(height):
        result.extend(edt_1d(intermediate[y*width:(y+1)*width]))
    return result

def sdf(mask, spread=8):
    ink = distances(mask, True)
    empty = distances(mask, False)
    pixels = list(mask.getdata())
    alpha = [max(0, min(255, round(128 + (math.sqrt(empty[i])-.5 if pixel else -(math.sqrt(ink[i])-.5))*127/spread))) for i, pixel in enumerate(pixels)]
    result = Image.new('RGBA', mask.size, (255,255,255,0))
    channel = Image.new('L', mask.size)
    channel.putdata(alpha)
    result.putalpha(channel)
    return result

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--base', type=Path, required=True)
    parser.add_argument('--candidate', type=Path, required=True)
    args = parser.parse_args()
    out = args.output.resolve()
    out.relative_to(ROOT)
    assert not out.exists(), 'Never overwrite a font candidate'
    assets = ROOT / 'localization/assets'
    index = json.loads((assets / 'fonts/index.json').read_text())
    objects = {(row['asset'],row['pathId']):row for row in json.loads((assets/'objects.json').read_text())}
    configs = {}
    for path in args.base.glob('*.json'):
        if path.name == 'index.json' or path.name.endswith('-index.json'):
            continue
        data = json.loads(path.read_text())
        configs[data['name']] = (path, data)
    out.mkdir(parents=True)
    records = []
    for face in index:
        if face['name'] not in configs:
            continue
        old_path, old = configs[face['name']]
        # Pixel/LCD already have these characters. Preserve their verified assets.
        if old.get('glyphs'):
            for path in [old_path, args.base/old['atlas']]:
                (out/path.name).write_bytes(path.read_bytes())
            continue
        original_path = assets / face['output']
        original = json.loads(original_path.read_text())
        glyphs = {glyph['id']:glyph for glyph in original['m_glyphInfoList']}
        assert all(codepoint in glyphs for codepoint in [78,111,44,45,8221])
        assert 8222 not in glyphs and 8470 not in glyphs
        atlas_record = objects[(face['asset'],original['atlas']['m_PathID'])]
        atlas_path = assets / atlas_record['output']
        assert sha(atlas_path) == atlas_record['sha256']
        source = Image.open(atlas_path).convert('RGBA')
        def crop(glyph, image=source):
            padding = 10
            x,y = int(glyph['x']),int(glyph['y'])
            raw = image.crop((x-padding,y-padding,x+math.ceil(glyph['width'])+padding,y+math.ceil(glyph['height'])+padding)).getchannel('A')
            return raw.point(lambda value: 255 if value >= 128 else 0),padding
        cap = original['m_fontInfo']['CapHeight']
        baseline = math.ceil(cap)+30
        masks = []
        # Keep the em dash's existing metrics; re-encode all three with one spread.
        em = copy.deepcopy(old['glyph'])
        raw,padding = crop(em,Image.open(args.base/old['atlas']).convert('RGBA'))
        masks.append((em,raw,padding))
        low = copy.deepcopy(glyphs[8221])
        low.update(id=8222,yOffset=glyphs[44]['yOffset'])
        raw,padding = crop(glyphs[8221])
        masks.append((low,raw,padding))
        # Numero uses this face's N, raised small o and horizontal stroke.
        # Compose at a shared baseline, then derive fresh SDF distances.
        canvas = Image.new('L',(math.ceil(glyphs[78]['xAdvance']+cap+60),baseline+40))
        origin = 20
        def place(codepoint,left,top,scale=1,scale_y=None):
            glyph = glyphs[codepoint]
            raw,pad = crop(glyph)
            sy = scale if scale_y is None else scale_y
            if scale != 1 or sy != 1:
                raw = raw.resize((max(1,round(raw.width*scale)),max(1,round(raw.height*sy))),Image.Resampling.LANCZOS).point(lambda value:255 if value>=128 else 0)
            x=round(origin+left-pad*scale)
            y=round(baseline-top-pad*sy)
            layer=Image.new('L',canvas.size)
            layer.paste(raw,(x,y))
            canvas.paste(ImageChops.lighter(canvas,layer))
        place(78,glyphs[78]['xOffset'],glyphs[78]['yOffset'])
        small_scale=.55
        small_left=glyphs[78]['xAdvance']+max(1,cap*.025)
        place(111,small_left,cap,small_scale)
        small_bottom=cap-glyphs[111]['height']*small_scale
        # A handwriting hyphen can be much wider than the raised o. Match the
        # underline's width while retaining its original vertical stroke weight.
        underline_scale=(glyphs[111]['width']*small_scale)/glyphs[45]['width']
        place(45,small_left,small_bottom-max(1,cap*.045),underline_scale,1)
        bounds=canvas.getbbox()
        assert bounds and bounds[1]>=10 and bounds[3]<canvas.height-10
        left,top,right,bottom=bounds
        padding=10
        raw=canvas.crop((left-padding,top-padding,right+padding,bottom+padding))
        number={'id':8470,'x':0.,'y':0.,'width':float(right-left),'height':float(bottom-top),
                'xOffset':float(left-origin),'yOffset':float(baseline-top),
                'xAdvance':float(right-origin+max(2,cap*.05)),'scale':1.}
        masks.append((number,raw,padding))
        output_atlas=Image.new('RGBA',(512,256),(255,255,255,0))
        cursor=1
        output_glyphs=[]
        for glyph,mask,padding in masks:
            assert cursor+mask.width<output_atlas.width and mask.height+2<output_atlas.height
            output_atlas.paste(sdf(mask),(cursor,1))
            glyph.update(x=float(cursor+padding),y=float(1+padding))
            output_glyphs.append(glyph)
            cursor+=mask.width+2
        filename=old_path.stem
        png=out/(filename+'.png')
        output_atlas.save(png)
        config={'name':face['name'],'atlas':png.name,'glyphs':output_glyphs,'spread':8.0}
        (out/old_path.name).write_text(json.dumps(config,ensure_ascii=False,indent=2)+'\n')
        records.append({'name':face['name'],'sourceFontSha256':sha(original_path),'sourceAtlasSha256':sha(atlas_path),
                        'previousFallbackSha256':sha(old_path),'config':old_path.name,'atlasSha256':sha(png),
                        'codepoints':[8212,8222,8470],'newGlyphs':[8222,8470],
                        'baselinePolicy':'Original face metrics; low quote uses comma vertical origin; Numero N stays on original baseline.'})
    assert len(records)==12, f'Unexpected base punctuation faces: {len(records)}'
    receipt={'status':'static-candidate-runtime-and-readability-pending','candidateSha256':sha(args.candidate),
             'fonts':records,'originalAtlasesModified':False,'artworkModified':False,
             'provenance':'Derived locally from each installed original face; no existing Russian translation wording consulted.',
             'distribution':'Local QA candidate only. Font redistribution rights are not established by possession; release should use a verified patch recipe against the installed game.',
             'method':'Original glyph masks composed at shared baseline; exact Euclidean SDF with spread8. No new wording.',
             'builderSha256':sha(Path(__file__)), 'runtime':'not-run'}
    (out/'index.json').write_text(json.dumps(receipt,ensure_ascii=False,indent=2)+'\n')
    print('Prepared12 same-face punctuation candidates; originals unchanged; runtime pending.')

if __name__ == '__main__':
    main()
