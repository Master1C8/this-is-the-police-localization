#!/usr/bin/env python3
"""Read only pinned nontext prefab references; no multilingual table decoding."""
import hashlib
import json
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

ROOT=Path(__file__).resolve().parents[1]
DATA=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(DATA/'resources.assets')=='79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c'
generator=TypeTreeGenerator('5.4.5f1');generator.load_local_dll_folder(str(DATA/'Managed'))
env=UnityPy.load(str(DATA/'resources.assets'));env.typetree_generator=generator
objects={o.path_id:o for o in env.objects}
def read(pid):return objects[pid].read_typetree()
def hierarchy(go):
    result=[]
    for _ in range(20):
        value=read(go);result.append({'pathId':go,'name':value['m_Name']})
        transforms=[]
        for component in value['m_Component']:
            pointer=component[1] if isinstance(component,tuple) else component['component']
            assert pointer['m_FileID']==0
            pid=pointer['m_PathID']
            if objects[pid].type.name in ['Transform','RectTransform']:transforms.append(pid)
        assert len(transforms)==1
        parent=read(transforms[0])['m_Father']
        assert parent['m_FileID']==0
        if not parent['m_PathID']:return result
        go=read(parent['m_PathID'])['m_GameObject']['m_PathID']
    raise ValueError('Unexpected hierarchy depth')
rows=[]
for pid in [43208,45444,49652]:
    value=read(pid);pointer=value['Siren'];assert pointer['m_FileID']==0
    siren=read(pointer['m_PathID'])
    card_chain=hierarchy(value['m_GameObject']['m_PathID'])
    siren_chain=hierarchy(siren['m_GameObject']['m_PathID'])
    rows.append({'pathId':pid,'rawSha256':hashlib.sha256(objects[pid].get_raw_data()).hexdigest(),
                 'sirenPointer':pointer,'cardHierarchy':card_chain,'sirenHierarchy':siren_chain,
                 'sirenIsInsideCardHierarchy':card_chain[0]['pathId'] in {x['pathId'] for x in siren_chain}})
output=ROOT/'localization/review/ru-ui-upstream-closure-01/original-card-siren-references.json'
assert not output.exists()
result={'kind':'source-only-nontext-prefab-pointer-diagnostic','sourceResourceSha256':sha(DATA/'resources.assets'),
        'rows':rows,'scriptSha256':sha(Path(__file__)),'scope':'Original nontext ResourceCard/Siren/GameObject/Transform records only; no localized text table read.'}
output.write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(rows))
