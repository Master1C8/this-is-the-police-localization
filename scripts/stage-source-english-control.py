#!/usr/bin/env python3
"""Prepare an original-assets English control; never decode shipped Russian text."""
import argparse
import hashlib
import json
import plistlib
import re
import subprocess
from pathlib import Path
import UnityPy
import unity_legacy_metadata

ROOT=Path(__file__).resolve().parents[1]
SOURCE=Path('/Applications/This Is the Police.app')
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--hook',type=Path,required=True)
p.add_argument('--output',type=Path,required=True)
p.add_argument('--profile-name',required=True)
a=p.parse_args();hook=a.hook.resolve();out=a.output.resolve()
hook.relative_to(ROOT/'localization/probes');out.relative_to(ROOT/'localization/candidates')
assert not out.exists() and re.fullmatch(r'PoliceRUProbe[A-Za-z0-9_-]+',a.profile_name)
profile=Path.home()/'Library/Application Support/VNRevivalQA'/a.profile_name
assert not profile.exists()
h=json.loads((hook/'qa-hook-evidence.json').read_text())
assert h['sourceBaseline'] and h['releaseInstructionProjectionExact'] and h['mustNotShip']
pins={'resources.assets':'79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c',
      'Managed/Assembly-CSharp.dll':'cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6',
      'Managed/UnityEngine.dll':'5f3c9fdb48d95220acb924bc129eb56b4cff16757d1dcd68fdb8503af7eca51e'}
data=SOURCE/'Contents/Resources/Data'
for name,digest in pins.items():assert sha(data/name)==digest
assert h['releaseAssemblySha256']==pins['Managed/Assembly-CSharp.dll']
assert sha(hook/'Assembly-CSharp.dll')==h['outputAssemblySha256']
assert sha(hook/'PoliceProbeBridge.dll')==h['bridgeSha256']
out.mkdir(parents=True);app=out/'Police Source Control.app'
subprocess.run(['/bin/cp','-cR',str(SOURCE),str(app)],check=True)
target=app/'Contents/Resources/Data'
for name,digest in pins.items():assert sha(target/name)==digest
for name in ['Assembly-CSharp.dll','PoliceProbeBridge.dll']:(target/'Managed'/name).write_bytes((hook/name).read_bytes())
assert not (target/'Managed/VnrFontRuntime.dll').exists()
global_path=target/'globalgamemanagers';env=UnityPy.load(str(global_path))
obj=next(o for o in env.objects if o.type.name=='PlayerSettings');v=obj.read_typetree()
assert 'runInBackground' in v
v['companyName']='VNRevivalQA';v['productName']=a.profile_name;v['runInBackground']=1;obj.save_typetree(v)
global_path.write_bytes(obj.assets_file.save())
info_path=app/'Contents/Info.plist';info=plistlib.loads(info_path.read_bytes())
info['CFBundleIdentifier']='fun.vnrevival.qa.police.source-control';info['CFBundleName']='Police Source Control'
info_path.write_bytes(plistlib.dumps(info))
config=(ROOT/'localization/candidates/ru-unhooked-1b31ca900e66-01/Settings.xml').read_bytes()
encoding='utf-16' if config.startswith((b'\xff\xfe',b'\xfe\xff')) else 'utf-8'
config_text=config.decode(encoding)
assert config_text.count('RussianVNRevival')==1
(out/'Settings.xml').write_bytes(config_text.replace('RussianVNRevival','English').encode(encoding))
e={'status':'source-english-control-ready-runtime-pending',
   'controlKind':'unmodified-source-english-with-single-disposable-hook',
   'candidateSha256':sha(ROOT/'localization/ru/text.ru.draft.jsonl'),
   'candidateFingerprintRole':'Comparison target only; no Russian localization installed in this control.',
   'runtimeLocale':'English','allEightOriginalLanguageSlotsExact':True,
   'patchedSha256':pins['resources.assets'],'sourceSha256':pins['resources.assets'],
   'app':str(app),'profile':str(profile),'profilePrepared':False,'processStoppedVerified':False,
   'qaGlobalGameManagersSha256':sha(global_path),
   'qaEngineSettings':'runInBackground=1 only in disposable control, to prevent observer starvation while owner uses other apps; final game payload unchanged.',
   'adapter':{'disposableQABridge':True,'qaBridgeSha256':h['bridgeSha256'],
              'files':[{'path':n,'outputSha256':sha(target/'Managed'/n)} for n in ['Assembly-CSharp.dll','UnityEngine.dll']]},
   'qaHook':h,'localeConfigSha256':sha(out/'Settings.xml'),
   'originalInstallationModified':False,'runtime':'not-launched',
   'sourceTextRead':'No multilingual text table decoded. Original English selected before UI observation; control diagnoses ResourceCard references only.',
   'scriptSha256':sha(Path(__file__))}
(out/'evidence.json').write_text(json.dumps(e,indent=2)+'\n')
print(json.dumps({'run':str(out),'controlKind':e['controlKind'],'mustNotShip':True}))
