import hashlib,json,subprocess
from pathlib import Path
import UnityPy
import sys
sys.path.insert(0,str(Path.cwd()/'scripts'))
import unity_legacy_metadata
probe=Path('.tooling/windows-probe'); payload=Path('dist/1.0.0/This Is the Police Languages.app/Contents/Resources/ModPayload'); out=probe/'mac-ru';out.mkdir(exist_ok=True)
m=json.loads((payload/'manifests/ru.json').read_text())
records=[]
for e in m['entries']:
 name=e['path'].removeprefix('Contents/Resources/Data/');src=Path('/Applications/This Is the Police.app')/e['path'];dst=out/name;dst.parent.mkdir(parents=True,exist_ok=True)
 if e['operation']=='new-file':dst.write_bytes((payload/e['payload']).read_bytes());continue
 base=src
 if e.get('basePatch'):
  base=out/(Path(name).name+'.base');subprocess.run(['/usr/bin/bspatch',str(src),str(base),str(payload/e['basePatch'])],check=True)
 subprocess.run(['/usr/bin/bspatch',str(base),str(dst),str(payload/e['payload'])],check=True)
 assert hashlib.sha256(dst.read_bytes()).hexdigest()==e['outputSha256']
 if name.endswith('.dll'):continue
 a={o.path_id:o.get_raw_data() for o in UnityPy.load(str(src)).objects};b={o.path_id:o.get_raw_data() for o in UnityPy.load(str(dst)).objects};w={o.path_id:o.get_raw_data() for o in UnityPy.load(str(probe/'source-v2/Police_Data'/name)).objects}
 changed=[k for k in a if a[k]!=b[k]]
 records.append(dict(path=name,changed=changed,conflicts=[k for k in changed if a[k]!=w[k]],extraIds=list(b.keys()-a.keys())))
(probe/'object-closure.json').write_text(json.dumps(records,indent=2));print(json.dumps(records,indent=2))
