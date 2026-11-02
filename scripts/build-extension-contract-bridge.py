#!/usr/bin/env python3
"""Freeze authored fixtures as C# constants and compile the disposable QA bridge."""
import argparse
import hashlib
import json
import shutil
import subprocess
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--fixtures',type=Path,required=True)
parser.add_argument('--output',type=Path,required=True)
args=parser.parse_args()
out=args.output.resolve();out.relative_to(ROOT/'localization/probes')
assert not out.exists()
rows=json.loads(args.fixtures.read_text())['rows']
assert len(rows)==62 and sum(r['ui'] for r in rows)==47
assert len({r['id'] for r in rows})==62
out.mkdir(parents=True)
shutil.copyfile(args.fixtures,out/'fixtures.json')
lines=['public static class VnrExtensionFixtureData { public static readonly VnrExtensionFixture[] Rows = new VnrExtensionFixture[] {']
for row in rows:
    fields=[]
    for name in ['id','source','target','original','value','prefix','ui']:
        value=row[name]
        literal=('true' if value else 'false') if isinstance(value,bool) else json.dumps(value,ensure_ascii=True)
        fields.append(name+'='+literal)
    lines.append('new VnrExtensionFixture { '+', '.join(fields)+' },')
lines.append('}; }')
(out/'ExtensionFixtureData.cs').write_text('\n'.join(lines)+'\n')
sources=['FontProbe.cs','PoliceProbeBridge.cs','ExtensionContracts.cs','PersistentFontContracts.cs','ScreenshotProtocol.cs','DirectionContracts.cs']
for name in sources: shutil.copyfile(ROOT/'scripts/visual-qa'/name,out/name)
managed=Path('/Applications/This Is the Police.app/Contents/Resources/Data/Managed')
references=[managed/name for name in ['mscorlib.dll','System.dll','System.Core.dll','UnityEngine.dll','UnityEngine.UI.dll','Assembly-CSharp.dll']]
command=['/opt/homebrew/bin/dotnet','/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/sdk/8.0.131/Roslyn/bincore/csc.dll','-noconfig','-nostdlib','-target:library','-out:'+str(out/'PoliceProbeBridge.dll')]
command+=['-r:'+str(p) for p in references]
command+=[str(out/name) for name in sources+['ExtensionFixtureData.cs']]
subprocess.run(command,check=True)
e={'status':'compiled-runtime-pending','mustNotShip':True,'fixtureCount':62,'fixtureSourceSha256':sha(args.fixtures),'fixtureBoundary':'Exact supplied source/target strings embedded as C# constants; no runtime JSON wrapper dependency. No wording generated.','compilerArgs':command,'referenceSha256':{str(p):sha(p) for p in references},'hashes':{p.name:sha(p) for p in sorted(out.iterdir()) if p.is_file()}}
(out/'evidence.json').write_text(json.dumps(e,indent=2)+'\n')
print(json.dumps({'output':str(out),'fixtureCount':62,'bridgeSha256':sha(out/'PoliceProbeBridge.dll')}))
