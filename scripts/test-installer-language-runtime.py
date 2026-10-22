#!/usr/bin/env python3
"""Run packaged settings-publication code in the game's actual legacy Mono, without Unity scenes."""
import argparse
import base64
import hashlib
import json
import re
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    p=argparse.ArgumentParser();p.add_argument('--payload',required=True,type=Path);p.add_argument('--tools',required=True,type=Path);p.add_argument('--candidates',required=True,type=Path);p.add_argument('--output',required=True,type=Path);a=p.parse_args()
    payload=a.payload.resolve();payload.relative_to(ROOT/'localization/candidates')
    out=a.output.resolve();out.relative_to(ROOT/'.tooling');assert not out.exists();out.mkdir()
    tools=a.tools.resolve();tools.relative_to(ROOT/'.tooling')
    catalog=json.loads((payload/'catalog.json').read_text())
    source=Path('/Applications/This Is the Police.app/Contents/Resources/Data/Managed')
    results=[]
    for i,language in enumerate(catalog['languages'],1):
        loc=language['siteLocale'];probe=out/loc;probe.mkdir()
        m=json.loads((payload/language['manifest']).read_text())
        assert sha(payload/language['manifest'])==catalog['files'][language['manifest']]
        for f in source.glob('*.dll'):
            if f.name not in ['UnityEngine.dll','Assembly-CSharp.dll','VnrFontRuntime.dll']:(probe/f.name).symlink_to(f)
        for name in ['UnityEngine.dll','Assembly-CSharp.dll']:
            entry=next(x for x in m['entries'] if x['path'].endswith('/Managed/'+name))
            assert sha(source/name)==entry['sourceSha256'] and sha(payload/entry['payload'])==entry['patchSha256']
            subprocess.run(['/usr/bin/bspatch',str(source/name),str(probe/name),str(payload/entry['payload'])],check=True)
            assert sha(probe/name)==entry['outputSha256']
        font=next(x for x in m['entries'] if x['path'].endswith('/Managed/VnrFontRuntime.dll'))
        assert font['operation']=='new-file' and sha(payload/font['payload'])==font['outputSha256']
        (probe/'VnrFontRuntime.dll').write_bytes((payload/font['payload']).read_bytes())
        candidate=a.candidates.resolve()/loc/'candidate.jsonl';assert sha(candidate)==m['candidateSha256']
        rows=[json.loads(x) for x in candidate.read_text().splitlines()]
        targets=out/(loc+'.targets.b64');targets.write_text('\n'.join(base64.b64encode(r['target'].encode()).decode() for r in rows)+'\n')
        value=json.loads((ROOT/'localization/runtime-locales.json').read_text())['locales'][loc]['runtimeValue']
        command=[str(tools/'LegacyMonoHost'),'/Applications/This Is the Police.app/Contents/Frameworks/MonoEmbedRuntime/osx/libmono.0.dylib',str(probe),str(tools/'LaunchLanguageProbe.exe'),str(probe),str(value),str(targets)]
        r=subprocess.run(command,text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,timeout=45)
        (out/(loc+'.log')).write_text(r.stdout)
        assert r.returncode==0 and f'PASS|{value}|{language["runtimeLocale"]}|' in r.stdout,(loc,r.stdout)
        shaped=int(re.search(r'\|shaped=(\d+)',r.stdout).group(1))
        if loc in ['ar','fa','he','hi','th']:assert shaped==10297,(loc,'Complex-script shaper did not run on the full corpus')
        results.append({'locale':loc,'runtimeValue':value,'runtimeLocale':language['runtimeLocale'],'result':'pass','shapedTargetOccurrences':shaped,'assemblySha256':sha(probe/'Assembly-CSharp.dll'),'logSha256':sha(out/(loc+'.log'))})
        print(f'{i}/{len(catalog["languages"])} {loc}: native Mono startup locale PASS',flush=True)
    (out/'runtime-checks.json').write_text(json.dumps({'status':'pass','catalogSha256':sha(payload/'catalog.json'),'results':results,'boundary':'Real packaged assembly patches and game Mono; existing-English settings overridden at native publication, selected enum serialized/restored, null-current behavior retained. Uninitialized settings replace the Unity constructor; no game scenes, profiles or saves loaded.'},indent=2)+'\n')
if __name__=='__main__':main()
