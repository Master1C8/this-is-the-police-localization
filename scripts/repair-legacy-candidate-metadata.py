#!/usr/bin/env python3
"""Restore source script identities without changing any translated object data."""
import argparse
import copy
import hashlib
import json
import re
import struct
import subprocess
from pathlib import Path
import UnityPy
import unity_legacy_metadata as legacy

ROOT=Path(__file__).resolve().parents[1]
ORIGINAL=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
ASSETS=['resources.assets','level5','level12','level13','level18','level20','globalgamemanagers']
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def load(p):
    env=UnityPy.load(str(p));return {o.path_id:o for o in env.objects}

def repair(path, original):
    source, current=load(original),load(path)
    assert set(source)<=set(current)
    script_indices={}
    for obj in source.values():
        if obj.type.name=='MonoBehaviour':
            pointer=struct.unpack_from('<iq',obj.get_raw_data(),16)
            script_indices.setdefault(pointer,set()).add(legacy.entry(obj)['scriptTypeIndex'])
    expected={pid:legacy.entry(obj)['scriptTypeIndex'] for pid,obj in source.items()}
    for pid in set(current)-set(source):
        obj=current[pid];assert obj.type.name=='MonoBehaviour'
        pointer=struct.unpack_from('<iq',obj.get_raw_data(),16)
        matches=script_indices[pointer]
        assert len(matches)==1, 'Ambiguous source script identity for appended component'
        expected[pid]=next(iter(matches))
    before=path.read_bytes();fixed=bytearray(before);changes=[];allowed=set()
    for pid,obj in current.items():
        meta=legacy.entry(obj);offset=meta['offset']
        assert offset+2<=obj.assets_file.header.data_offset
        if pid in source:
            assert obj.class_id==source[pid].class_id and obj.type_id==source[pid].type_id
        if meta['scriptTypeIndex']!=expected[pid]:
            struct.pack_into(meta['endian']+'h',fixed,offset,expected[pid])
            allowed.update([offset,offset+1])
            changes.append({'pathId':pid,'before':meta['scriptTypeIndex'],'after':expected[pid],'offset':offset})
    assert len(before)==len(fixed)
    assert {i for i,(a,b) in enumerate(zip(before,fixed)) if a!=b}<=allowed
    path.write_bytes(fixed)
    after=load(path)
    assert set(after)==set(current)
    for pid,obj in after.items():
        assert legacy.entry(obj)['scriptTypeIndex']==expected[pid]
        assert obj.get_raw_data()==current[pid].get_raw_data(), 'Object payload changed during metadata-only repair'
    return {'asset':path.name,'sourceSha256':sha(original),'beforeSha256':hashlib.sha256(before).hexdigest(),
            'afterSha256':sha(path),'originalObjects':len(source),'addedObjects':len(current)-len(source),
            'correctedHeaders':len(changes),'changes':changes,'allObjectPayloadsExact':True,
            'sameFileLength':True,'onlyAllowedTwoByteMetadataFieldsChanged':True}

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--source-run',type=Path,required=True);p.add_argument('--output',type=Path,required=True)
p.add_argument('--profile-name',required=True);a=p.parse_args()
source=a.source_run.resolve();out=a.output.resolve()
source.relative_to(ROOT/'localization/candidates');out.relative_to(ROOT/'localization/candidates')
assert not out.exists() and re.fullmatch(r'PoliceRUProbe[A-Za-z0-9_-]+',a.profile_name)
profile=Path.home()/'Library/Application Support/VNRevivalQA'/a.profile_name;assert not profile.exists()
e=json.loads((source/'evidence.json').read_text());assert e['processStoppedVerified']
assert not e['adapter']['disposableQABridge'] and e['candidateSha256']==sha(ROOT/'localization/ru/text.ru.draft.jsonl')
source_app=Path(e['app']);assert sha(source_app/'Contents/Resources/Data/resources.assets')==e['patchedSha256']
for row in e['adapter']['files']:assert sha(source_app/'Contents/Resources/Data/Managed'/row['path'])==row['outputSha256']
pins={Path(row['path']).name:row['sha256'] for row in json.loads((ROOT/'localization/assets/installation-files.json').read_text())}
for name in ASSETS:assert sha(ORIGINAL/name)==pins[name]
out.mkdir(parents=True);app=out/'Police RU Probe.app'
subprocess.run(['/bin/cp','-cR',str(source_app),str(app)],check=True)
data=app/'Contents/Resources/Data';reports=[]
for name in ASSETS:
    reports.append(repair(data/name,ORIGINAL/name))
global_path=data/'globalgamemanagers';env=UnityPy.load(str(global_path))
settings=next(o for o in env.objects if o.type.name=='PlayerSettings');v=settings.read_typetree()
assert v['companyName']=='VNRevivalQA';v['productName']=a.profile_name;v['runInBackground']=1
settings.save_typetree(v);global_path.write_bytes(settings.assets_file.save())
# Recheck after the normal writer: the new compatibility layer must retain all indices.
baseline=load(ORIGINAL/'globalgamemanagers');check=load(global_path)
assert all(legacy.entry(check[pid])['scriptTypeIndex']==legacy.entry(obj)['scriptTypeIndex'] for pid,obj in baseline.items())
(out/'Settings.xml').write_bytes((source/'Settings.xml').read_bytes())
result=copy.deepcopy(e)
for key in ['pid','launchIntentId','cleanupReceipt','runtimeObservation','samples']:
    result.pop(key,None)
result.update(app=str(app),profile=str(profile),profilePrepared=False,processStoppedVerified=False,
              patchedSha256=sha(data/'resources.assets'),qaGlobalGameManagersSha256=sha(global_path),
              localeConfigSha256=sha(out/'Settings.xml'),status='metadata-repaired-object-payloads-exact-runtime-pending',
              runtime='not-launched',qaEngineSettings='QA-only runInBackground=1; source final player settings remain unmodified')
result['metadataRepair']='metadata-repair.json'
(out/'evidence.json').write_text(json.dumps(result,indent=2)+'\n')
receipt={'kind':'legacy-per-object-script-identity-repair','candidateSha256':e['candidateSha256'],
         'sourceRunEvidenceSha256':sha(source/'evidence.json'),'assets':reports,
         'changedTranslatedStrings':0,'objectDataChanged':False,'runtime':'not-run',
         'recipeSha256':sha(Path(__file__)),'compatibilityLayerSha256':sha(ROOT/'scripts/unity_legacy_metadata.py'),
         'boundary':'Only individual script-index header fields restored in six production containers. Appended localizers use original script-pointer identity. QA-only player settings separately updated for isolated profile/background execution.'}
(out/'metadata-repair.json').write_text(json.dumps(receipt,indent=2)+'\n')
print(json.dumps({'run':str(out),'correctedHeaders':sum(x['correctedHeaders'] for x in reports),
                  'assets':[{k:r[k] for k in ['asset','correctedHeaders','allObjectPayloadsExact']} for r in reports]}))
