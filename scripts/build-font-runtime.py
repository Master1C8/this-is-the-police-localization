#!/usr/bin/env python3
"""Compile the locale-scoped font loader with exact embedded glyph resources."""
import argparse
import hashlib
import json
import shutil
import subprocess
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--fonts',type=Path,required=True);p.add_argument('--output',type=Path,required=True)
a=p.parse_args();fonts=a.fonts.resolve();out=a.output.resolve();out.relative_to(ROOT/'localization')
assert not out.exists()
index=json.loads((fonts/'index.json').read_text());configs=sorted(x for x in fonts.glob('*.json') if x.name!='index.json' and not x.name.endswith('-index.json'))
assert len(configs)==15
files=set(configs)
for config in configs:
 record=json.loads(config.read_text());atlas=fonts/record['atlas'];assert atlas.parent==fonts and atlas.is_file();files.add(atlas)
assert len(files)==30
out.mkdir(parents=True);shutil.copyfile(ROOT/'scripts/font-runtime/VnrFontRuntime.cs',out/'VnrFontRuntime.cs')
managed=Path('/Applications/This Is the Police.app/Contents/Resources/Data/Managed')
references=[managed/name for name in ['mscorlib.dll','System.dll','System.Core.dll','UnityEngine.dll','UnityEngine.UI.dll','Assembly-CSharp.dll']]
command=['/opt/homebrew/bin/dotnet','/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/sdk/8.0.131/Roslyn/bincore/csc.dll','-noconfig','-nostdlib','-target:library','-out:'+str(out/'VnrFontRuntime.dll')]
command+=['-r:'+str(x) for x in references]
command+=['-resource:'+str(x)+',VNRevival.Fonts.'+x.name for x in sorted(files)]
command+=[str(out/'VnrFontRuntime.cs')]
subprocess.run(command,check=True)
e={'status':'compiled-embedded-resources-runtime-pending','candidateSha256':index['candidateSha256'],'fontIndexSha256':sha(fonts/'index.json'),'fontRecords':15,'embeddedFiles':{x.name:sha(x) for x in sorted(files)},'references':{str(x):sha(x) for x in references},'sourceSha256':sha(out/'VnrFontRuntime.cs'),'dllSha256':sha(out/'VnrFontRuntime.dll'),'compilerArgs':command,'qaCommandsOrHooks':False,'policy':'Locale1000 only; clone native font assets; restore original references on leaving locale. No installed game, profiles, artwork, network or filesystem writes at runtime.'}
(out/'font-runtime-evidence.json').write_text(json.dumps(e,indent=2)+'\n')
print(json.dumps({'output':str(out),'embeddedFiles':len(files),'dllSha256':e['dllSha256']}))
