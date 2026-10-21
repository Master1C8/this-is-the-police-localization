#!/usr/bin/env python3
"""Stage verified automatic font hooks into an unlaunched disposable candidate."""
import argparse
import hashlib
import json
import shutil
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--run',type=Path,required=True);p.add_argument('--adapter',type=Path,required=True)
p.add_argument('--bridge',type=Path)
a=p.parse_args();run=a.run.resolve();run.relative_to(ROOT/'localization/candidates')
assert not (run/'launch-intent.json').exists() and not (run/'font-runtime-intent.json').exists()
e=json.loads((run/'evidence.json').read_text());adapter=json.loads((a.adapter/'font-adapter-evidence.json').read_text())
assert e['candidateSha256']==adapter['candidateSha256'] and not e.get('pid')
data=Path(e['app'])/'Contents/Resources/Data/Managed';data.relative_to(run)
assert sha(data/'Assembly-CSharp.dll')==adapter['parentAssemblySha256']
assert sha(a.adapter/'Assembly-CSharp.dll')==adapter['outputAssemblySha256']
assert sha(a.adapter/'VnrFontRuntime.dll')==adapter['fontRuntimeSha256']
if not a.bridge:
 assert not adapter['qaBridgePresent'] and not e['adapter'].get('disposableQABridge')
 assert not (data/'PoliceProbeBridge.dll').exists()
intent={'candidateSha256':e['candidateSha256'],'adapterEvidenceSha256':sha(a.adapter/'font-adapter-evidence.json'),'bridgeSha256':sha(a.bridge) if a.bridge else None,'transactionBoundary':'Per-file replacements; launch forbidden until final staging receipt exists.'}
(run/'font-runtime-intent.json').write_text(json.dumps(intent,indent=2)+'\n')
for name in ['Assembly-CSharp.dll','VnrFontRuntime.dll']:
 shutil.copyfile(a.adapter/name,data/name)
 assert sha(data/name)==sha(a.adapter/name)
if a.bridge:shutil.copyfile(a.bridge,data/'PoliceProbeBridge.dll')
for row in e['adapter']['files']:
 if row['path']=='Assembly-CSharp.dll':row['outputSha256']=sha(data/row['path'])
e['adapter']['files'].append({'path':'VnrFontRuntime.dll','outputSha256':sha(data/'VnrFontRuntime.dll'),'sourceSha256':None})
e['adapter']['qaBridgeSha256']=sha(data/'PoliceProbeBridge.dll') if a.bridge else None
e['automaticFonts']={'adapter':str(a.adapter),'adapterEvidenceSha256':intent['adapterEvidenceSha256'],'runtimeSha256':adapter['fontRuntimeSha256'],'runtime':'pending','records':15,'externalFontFilesRequired':False}
(run/'before-font-runtime-evidence.json').write_bytes((run/'evidence.json').read_bytes())
(run/'evidence.json').write_text(json.dumps(e,ensure_ascii=False,indent=2)+'\n')
# Prevent an accidental QA font-probe command from satisfying automatic-load tests.
if (run/'font-probe').exists():(run/'font-probe').rename(run/'unused-manual-font-probe')
(run/'font-runtime-staging.json').write_text(json.dumps(dict(intent,status='readback-passed-runtime-pending',adapter=adapter,manualFontProbeFolderAbsent=not (run/'font-probe').exists()),indent=2)+'\n')
print('Automatic embedded font runtime staged; manual FontProbe folder absent; native tests pending.')
