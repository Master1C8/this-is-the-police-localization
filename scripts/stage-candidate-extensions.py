#!/usr/bin/env python3
"""Bind reviewed UI/code addenda in an unlaunched disposable game candidate."""
import argparse
import copy
import hashlib
import importlib.util
import json
import shutil
import struct
from pathlib import Path
import UnityPy
import unity_legacy_metadata
from localization_inventory import source_rows, preserved_sources, load_ui

ROOT=Path(__file__).resolve().parents[1]

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def load_module(name,path):
    spec=importlib.util.spec_from_file_location(name,path)
    module=importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module

def encode_localizer(data):
    output=bytearray()
    def pointer(value):output.extend(struct.pack('<iq',value['m_FileID'],value['m_PathID']))
    def string(value):
        value=value.encode('utf-8');output.extend(struct.pack('<i',len(value)));output.extend(value)
        output.extend(b'\0'*((-len(output))%4))
    pointer(data['m_GameObject']);output.extend(struct.pack('<i',data['m_Enabled']))
    pointer(data['m_Script']);string(data['m_Name']);pointer(data['Text']);string(data['TextId'])
    return bytes(output)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--run',type=Path,required=True)
    parser.add_argument('--adapter',type=Path,required=True)
    parser.add_argument('--fonts',type=Path,required=True)
    args=parser.parse_args()
    run=args.run.resolve();run.relative_to(ROOT/'localization/candidates')
    assert not (run/'extensions-intent.json').exists(),'Reconcile prior partial staging; never silently retry'
    evidence_path=run/'evidence.json';evidence=json.loads(evidence_path.read_text())
    assert 'pid' not in evidence and evidence['profilePrepared'] is False,'Only unlaunched candidates may be changed'
    candidate=ROOT/'localization/ru/text.ru.draft.jsonl'
    assert sha(candidate)==evidence['candidateSha256']
    rows=[json.loads(line) for line in candidate.read_text().splitlines()]
    assets=ROOT/'localization/assets'
    validator=load_module('validator',ROOT/'scripts/validate-localization-assets.py')
    validator.validate_candidate(source_rows(assets),rows,preserved_sources(assets))
    extensions=[row for row in rows if row['uid'].startswith(('ui:','code:'))]
    assert len(extensions)==62
    ui=[row for row in extensions if row['uid'].startswith('ui:')]
    localizers=json.loads((assets/'ui-localizers.json').read_text())
    ui_lookup={(item['asset'],item['pathId']):item for item in load_ui(assets)}
    adapter=json.loads((args.adapter/'extensions-evidence.json').read_text())
    assert adapter['candidateSha256']==sha(candidate)
    assert adapter['parentAssemblySha256']==sha(Path(evidence['app'])/'Contents/Resources/Data/Managed/Assembly-CSharp.dll')
    assert adapter['outputAssemblySha256']==sha(args.adapter/'Assembly-CSharp.dll')
    assert adapter['originalMethodInstructionProjectionExact'] and adapter['projectionIncludesExceptionTopology']
    font_index=json.loads((args.fonts/'index.json').read_text())
    assert font_index['candidateSha256']==sha(candidate)
    (run/'main-only-build-evidence.json').write_bytes(evidence_path.read_bytes())
    intent={'candidateSha256':sha(candidate),'adapterEvidenceSha256':sha(args.adapter/'extensions-evidence.json'),
            'commitBoundary':'Per-asset atomic replacement; not a multi-file transaction. No launch permitted until extensions-evidence.json commits complete staging.'}
    (run/'extensions-intent.json').write_text(json.dumps(intent,indent=2)+'\n')
    data=Path(evidence['app'])/'Contents/Resources/Data'
    encoder=load_module('encoder',ROOT/'scripts/prepare-localization-assets.py')
    reports=[]
    for asset in sorted({row['binding']['asset'] for row in ui}|{'resources.assets'}):
        path=data/asset;env=UnityPy.load(str(path));objects={obj.path_id:obj for obj in env.objects}
        file=next(iter(objects.values())).assets_file
        before={pid:obj.get_raw_data() for pid,obj in objects.items()}
        original_type_count=len(file.types);original_scripts=copy.deepcopy(file.script_types)
        changed=set();additions=[];go_changes=[]
        if asset=='resources.assets':
            doc=encoder.parse_text(before[39290],expected_slots=9)
            assert len(doc['rows'])==10235
            core=copy.deepcopy(doc['rows']);keys={row['id'] for row in core}
            for row in extensions:
                assert row['id'] not in keys;keys.add(row['id'])
                doc['rows'].append({'ordinal':len(doc['rows']),'id':row['id'],'values':[row['source']]*8+[row['target']]})
            objects[39290].set_raw_data(encoder.encode_text(doc));changed.add(39290)
        prototype=next(row for row in localizers if row['asset']==asset)
        proto=objects[prototype['pathId']]
        assert encode_localizer(prototype['data'])==before[proto.path_id], 'Localizer binary schema differs'
        next_id=max(objects)+1
        for row in [row for row in ui if row['binding']['asset']==asset]:
            binding=row['binding'];source=ui_lookup[(asset,binding['pathId'])]
            assert source['data'][binding['field']]==row['source']==binding['expectedSource']
            go_id=source['data']['m_GameObject']['m_PathID']
            assert source['data']['m_GameObject']['m_FileID']==0
            assert not any(old['asset']==asset and old['data']['Text']=={'m_FileID':0,'m_PathID':binding['pathId']} for old in localizers)
            go=objects[go_id];go_raw=go.get_raw_data();tree=go.read_typetree();components=tree['m_Component']
            assert struct.unpack_from('<i',go_raw)[0]==len(components)
            for index,(class_id,pointer) in enumerate(components):
                assert struct.unpack_from('<iiq',go_raw,4+16*index)==(class_id,pointer['m_FileID'],pointer['m_PathID'])
            count=len(components);end=4+16*count
            rebuilt=struct.pack('<i',count+1)+go_raw[4:end]+struct.pack('<iiq',114,0,next_id)+go_raw[end:]
            assert struct.pack('<i',count)+rebuilt[4:end]+rebuilt[end+16:]==go_raw
            go.set_raw_data(rebuilt);changed.add(go_id)
            record=copy.deepcopy(prototype['data'])
            record.update(m_GameObject={'m_FileID':0,'m_PathID':go_id},m_Enabled=1,m_Name='',Text={'m_FileID':0,'m_PathID':binding['pathId']},TextId=row['id'])
            obj=copy.copy(proto);obj.path_id=next_id;obj.set_raw_data(encode_localizer(record));file.objects[next_id]=obj
            additions.append({'uid':row['uid'],'key':row['id'],'gameObject':go_id,'textObject':binding['pathId'],'newLocalizer':next_id,'data':record})
            go_changes.append((go_id,tree,next_id));next_id+=1
        payload=file.save();temporary=path.with_name(path.name+'.extensions.tmp');assert not temporary.exists()
        temporary.write_bytes(payload);temporary.replace(path)
        readback=UnityPy.load(str(path));after={obj.path_id:obj for obj in readback.objects}
        assert set(after)==set(before)|{entry['newLocalizer'] for entry in additions}
        assert {pid for pid in before if before[pid]!=after[pid].get_raw_data()}==changed
        assert len(next(iter(after.values())).assets_file.types)==original_type_count
        assert next(iter(after.values())).assets_file.script_types==original_scripts
        for go_id,old,new_id in go_changes:
            new=after[go_id].read_typetree()
            assert new['m_Component']==old['m_Component']+[(114,{'m_FileID':0,'m_PathID':new_id})]
            assert {key:value for key,value in old.items() if key!='m_Component'}=={key:value for key,value in new.items() if key!='m_Component'}
        for entry in additions:
            assert after[entry['newLocalizer']].get_raw_data()==encode_localizer(entry['data'])
            assert after[entry['textObject']].get_raw_data()==before[entry['textObject']], 'Serialized English text must stay exact'
        if asset=='resources.assets':
            verified=encoder.parse_text(after[39290].get_raw_data(),expected_slots=9)
            assert verified['rows'][:10235]==core and len(verified['rows'])==10297
            for row,stored in zip(extensions,verified['rows'][10235:]):
                assert stored['id']==row['id'] and stored['values']==[row['source']]*8+[row['target']]
            assert verified['languages']==doc['languages'] and verified['defaultLanguage']==doc['defaultLanguage']
        reports.append({'asset':asset,'sha256':sha(path),'originalObjectsCompared':len(before),'changedOriginalObjectIds':sorted(changed),'addedLocalizers':additions,'originalTypeAndScriptTablesExact':True,'serializedEnglishTextObjectsExact':True})
    assert sum(len(report['addedLocalizers']) for report in reports)==47
    for filename in ['Assembly-CSharp.dll','UnityEngine.dll','PoliceProbeBridge.dll']:
        source=args.adapter/filename
        if source.exists():(data/'Managed'/filename).write_bytes(source.read_bytes())
    fonts=run/'font-probe';assert not fonts.exists();shutil.copytree(args.fonts,fonts)
    receipt={'status':'all62display-bindings-staged-readback-passed-runtime-pending','candidateSha256':sha(candidate),'reports':reports,
             'localizedUiBindings':47,'localizedCodeBindings':15,'runtimeTableOccurrences':10297,'addedRuntimeKeys':62,
             'original10235RowsNineValuesExactAgainstMainCandidate':True,'allEightOriginalSlotsPreserved':True,
             'adapterEvidenceSha256':sha(args.adapter/'extensions-evidence.json'),'adapterEvidence':adapter,
             'fontIndexSha256':sha(fonts/'index.json'),'originalInstallationTouched':False,'runtime':'not-launched'}
    evidence['adapter']['files']=copy.deepcopy(evidence['adapter']['files'])
    for item in evidence['adapter']['files']:item['outputSha256']=sha(data/'Managed'/item['path'])
    evidence['adapter']['extensionEvidenceSha256']=sha(args.adapter/'extensions-evidence.json')
    evidence.update(patchedSha256=sha(data/'resources.assets'),candidateScope='All10297 source occurrences bound:10235main+47serializedUI+15code',extensionsStaged=True,extensionsReceipt='extensions-evidence.json')
    evidence_path.write_text(json.dumps(evidence,ensure_ascii=False,indent=2)+'\n')
    (run/'extensions-evidence.json').write_text(json.dumps(receipt,ensure_ascii=False,indent=2)+'\n')
    print('Staged47 native UITextLocalizer components and15 code bindings;10297 table rows read back; original text fields and original slots preserved; runtime pending.')

if __name__=='__main__':main()
