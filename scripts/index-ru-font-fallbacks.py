#!/usr/bin/env python3
"""Resolve original font fallback chains plus an explicit synthetic probe subset."""
import argparse,hashlib,json,re
from pathlib import Path
import UnityPy

ROOT=Path(__file__).resolve().parents[1]
RU='АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя'
def sha(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
    return h.hexdigest()
def main():
    ap=argparse.ArgumentParser();ap.add_argument('--locale',choices=['ru'],required=True);ap.add_argument('--probe-fonts',type=Path,required=True);ap.add_argument('--output',type=Path,required=True);ap.add_argument('--candidate',type=Path);a=ap.parse_args()
    if a.output.exists():raise SystemExit('Refusing to overwrite an existing font-chain receipt')
    assets=ROOT/'localization/assets';data=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
    idx=json.loads((assets/'fonts/index.json').read_text());pins={r['path']:r['sha256'] for r in json.loads((assets/'installation-files.json').read_text())}
    fonts={};externals={}
    for asset in sorted({r['asset'] for r in idx}):
        if sha(data/asset)!=pins[asset]:raise ValueError('Original font asset version differs: '+asset)
        e=UnityPy.load(str(data/asset));first=next(iter(e.objects));externals[asset]=[Path(x.path).name for x in first.assets_file.externals]
    for r in idx:
        d=json.loads((assets/r['output']).read_text());fonts[(r['asset'],r['pathId'])]={'record':r,'data':d,'glyphs':{g['id'] for g in d['m_glyphInfoList']}}
    custom={}
    for p in a.probe_fonts.glob('*.json'):
        if p.name=='index.json' or p.name.endswith('-index.json'):continue
        d=json.loads(p.read_text());custom[d['name']]={g['id'] for g in d.get('glyphs',[d.get('glyph')]) if g}
    required=set(map(ord,RU))
    corpus=None
    if a.candidate:
        from localization_inventory import source_rows,preserved_sources
        import importlib.util
        rows=[json.loads(line) for line in a.candidate.read_text().splitlines()]
        spec=importlib.util.spec_from_file_location('candidate_validator',ROOT/'scripts/validate-localization-assets.py')
        validator=importlib.util.module_from_spec(spec);spec.loader.exec_module(validator)
        preserve=preserved_sources(assets)
        validator.validate_candidate(source_rows(assets),rows,preserve)
        codepoints={}
        authored=0
        for row in rows:
            if row['uid'] in preserve or not row['source']:continue
            authored+=1
            visible=re.sub(r'<[^<>]*>|\{[^{}]*\}','',row['target'])
            for char in set(visible):
                if char.isspace() or ord(char)<32:continue
                codepoints.setdefault(ord(char),[]).append(row['uid'])
        required=set(codepoints)
        corpus={'candidateSha256':sha(a.candidate),'nonemptyInScopeOccurrences':authored,
                'visibleCodepoints':len(required),'codepointOccurrences':codepoints,
                'policy':'Remove protected markup/placeholders before glyph collection; whitespace/control characters excluded. Dynamic names are separately represented by translated source roster. Excluded credits do not add target glyph requirements.'}
    def coverage(key,seen=None):
        seen=set() if seen is None else seen
        if key in seen:return set(),[]
        seen.add(key);f=fonts[key];result=f['glyphs']|custom.get(f['record']['name'],set());chain=[]
        for ptr in f['data'].get('fallbackFontAssets',[]):
            fid=ptr['m_FileID'];asset=key[0] if fid==0 else externals[key[0]][fid-1];target=(asset,ptr['m_PathID'])
            if target not in fonts:raise ValueError('Unknown fallback '+repr(target))
            glyphs,rest=coverage(target,seen);result|=glyphs;chain.append(fonts[target]['record']['name']);chain+=rest
        return result,chain
    rows=[]
    for key,f in fonts.items():
        effective,chain=coverage(key);record={'asset':key[0],'pathId':key[1],'name':f['record']['name'],'sourceSha256':sha(assets/f['record']['output']),'primaryRuMissing':len(required-f['glyphs']),'effectiveRuMissingWithProbe':len(required-effective),'fallbackChain':chain}
        if corpus:
            record['missingCorpusCodepoints']=sorted(required-effective)
            record['missingCorpusCharacters']=''.join(chr(codepoint) for codepoint in sorted(required-effective))
        rows.append(record)
    result={'schemaVersion':1,'status':'static-glyph-chain-only; actual face readability acceptance is separate','requiredCodepoints':sorted(required),'probeFontIndexSha256':sha(a.probe_fonts/'index.json'),'fonts':rows,'limits':'Asian-only standalone faces may have no Russian glyphs; locale role reachability is not inferred. No final-corpus glyph audit. Handwriting already resolves to packaged MarckScript via its original fallback chain.'}
    if corpus:
        result['corpus']=corpus
        result['requiredSetKind']='actual target-corpus visible codepoints; not only Cyrillic alphabet'
        result['limits']='Global-corpus coverage matrix is a diagnostic superset, not proof that every face renders every string. Asian-only fallback faces and limited LCD/pixel roles require actual reachability analysis. Runtime loading, glyph geometry and layout are not established.'
    a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({'fontFaces':len(rows),'actualRuntimeAcceptance':False}))
if __name__=='__main__':main()
