#!/usr/bin/env python3
"""Refresh a full isolated candidate while reusing unchanged, verified runtime bytes."""
import argparse
import copy
import hashlib
import importlib.util
import json
import plistlib
import re
import subprocess
from pathlib import Path
import UnityPy
import unity_legacy_metadata  # Preserve per-object indices, even when layout types are shared.
from localization_inventory import source_rows,preserved_sources

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def rawsha(o):return hashlib.sha256(o.get_raw_data()).hexdigest()
def module(name,path):
 s=importlib.util.spec_from_file_location(name,path);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--source-run',type=Path,required=True);p.add_argument('--output',type=Path,required=True);p.add_argument('--candidate',type=Path,required=True);p.add_argument('--profile-name',required=True);a=p.parse_args()
source=a.source_run.resolve();source.relative_to(ROOT/'localization/candidates');out=a.output.resolve();out.relative_to(ROOT/'localization/candidates')
assert not out.exists() and re.fullmatch(r'PoliceRUProbe[A-Za-z0-9_-]+',a.profile_name)
profile=Path.home()/'Library/Application Support/VNRevivalQA'/a.profile_name;assert not profile.exists()
before= json.loads((source/'evidence.json').read_text());source_app=Path(before['app']);source_app.relative_to(source)
assert not before['adapter'].get('disposableQABridge'), 'This recipe refreshes the unhooked candidate only'
data=source_app/'Contents/Resources/Data';assert sha(data/'resources.assets')==before['patchedSha256']
assert not (data/'Managed/PoliceProbeBridge.dll').exists()
for r in before['adapter']['files']:assert sha(data/'Managed'/r['path'])==r['outputSha256']
rows=[json.loads(x) for x in a.candidate.read_text().splitlines()]
validator=module('ru_validator',ROOT/'scripts/validate-localization-assets.py');validator.validate_candidate(source_rows(ROOT/'localization/assets'),rows,preserved_sources(ROOT/'localization/assets'))
exporter=module('ru_exporter',ROOT/'scripts/prepare-localization-assets.py')
env=UnityPy.load(str(data/'resources.assets'));hashes={o.path_id:rawsha(o) for o in env.objects};text=next(o for o in env.objects if o.path_id==39290);document=exporter.parse_text(text.get_raw_data(),expected_slots=9)
main=[r for r in rows if r['uid'].startswith('TextDatabase/')];extra=[r for r in rows if r['uid'].startswith(('ui:','code:'))]
assert len(main)==10235 and len(extra)==62 and len(document['rows'])==10297
supplement={r['id']:r for r in extra};assert len(supplement)==62
changed=[];old_values=[]
for old,new in zip(document['rows'][:10235],main):
 assert old['id']==new['id'] and old['ordinal']==new['ordinal'] and old['values'][0]==new['source']
 old_values.append(list(old['values']))
 if old['values'][8]!=new['target']:changed.append({'uid':new['uid'],'id':new['id'],'before':old['values'][8],'after':new['target']})
 old['values'][8]=new['target']
for row in document['rows'][10235:]:
 current=supplement.pop(row['id']);assert row['values']==[current['source']]*8+[current['target']], 'Changed supplemental binding requires its own adapter preflight'
assert not supplement and changed
out.mkdir(parents=True);app=out/'Police RU Probe.app';subprocess.run(['/bin/cp','-cR',str(source_app),str(app)],check=True);target=app/'Contents/Resources/Data'
text.set_raw_data(exporter.encode_text(document));(target/'resources.assets').write_bytes(text.assets_file.save())
rebuilt=UnityPy.load(str(target/'resources.assets'));after={o.path_id:rawsha(o) for o in rebuilt.objects};assert set(hashes)==set(after)
assert [pid for pid in hashes if hashes[pid]!=after[pid]]==[39290]
check=exporter.parse_text(next(o for o in rebuilt.objects if o.path_id==39290).get_raw_data(),expected_slots=9)
for row,original,current in zip(check['rows'][:10235],old_values,main):assert row['values'][:8]==original[:8] and row['values'][8]==current['target']
global_path=target/'globalgamemanagers';global_env=UnityPy.load(str(global_path));settings=next(o for o in global_env.objects if o.type.name=='PlayerSettings');values=settings.read_typetree();assert values['companyName']=='VNRevivalQA';values['productName']=a.profile_name;settings.save_typetree(values);global_path.write_bytes(settings.assets_file.save())
verify=next(o for o in UnityPy.load(str(global_path)).objects if o.type.name=='PlayerSettings').read_typetree();assert verify['productName']==a.profile_name and verify['companyName']=='VNRevivalQA'
plist=app/'Contents/Info.plist';info=plistlib.loads(plist.read_bytes());assert info['CFBundleIdentifier']=='fun.vnrevival.qa.police.ru'
(out/'Settings.xml').write_bytes((source/'Settings.xml').read_bytes())
e=copy.deepcopy(before)
for key in ['pid','cleanupReceipt','runtimeObservation','samples','launchIntentId','unhookedBuildReceipt']:e.pop(key,None)
e.update(app=str(app),profile=str(profile),profilePrepared=False,processStoppedVerified=False,candidateSha256=sha(a.candidate),patchedSha256=sha(target/'resources.assets'),builderSha256=sha(Path(__file__)),runtime='not-launched',status='full-candidate-refreshed-readback-passed-runtime-pending',candidateScope='All10297source occurrences bound; unhooked release runtime reused only after exact62supplemental binding comparison.')
e['automaticFonts']['runtime']='Previously tested unchanged embedded font bytes; current text-specific visual acceptance pending'
(out/'evidence.json').write_text(json.dumps(e,ensure_ascii=False,indent=2)+'\n')
receipt={'kind':'current-main-text-refreshed-with-verified-runtime-reuse','candidateBeforeSha256':before['candidateSha256'],'candidateAfterSha256':sha(a.candidate),'sourceRunEvidenceSha256':sha(source/'evidence.json'),'changes':changed,'sourceObjectsCompared':len(hashes),'changedResourceObjectIds':[39290],'allOriginalEightSlotsExact':True,'all62SupplementalBindingInputsExact':True,'unchangedRuntimeFiles':{r['path']:sha(target/'Managed'/r['path']) for r in e['adapter']['files']},'qaBridgeAbsent':True,'isolatedProfile':str(profile),'profileCreated':False,'builderSha256':sha(Path(__file__)),'runtime':'not-run; source mechanism equivalence is not final artifact execution'}
(out/'text-refresh-receipt.json').write_text(json.dumps(receipt,ensure_ascii=False,indent=2)+'\n');print(json.dumps({'output':str(out),'candidateSha256':e['candidateSha256'],'changedTextOccurrences':len(changed),'changedBinaryObjects':[39290],'runtime':'not-run'}))
