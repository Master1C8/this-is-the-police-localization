#!/usr/bin/env python3
"""Resolve original Unity resource paths to preserved exported investigation PNGs."""
import hashlib
import json
from pathlib import Path
import UnityPy

ROOT=Path('/Users/antonkrutov/Desktop/This is police')
ASSETS=ROOT/'localization/assets'
DATA=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
OUTPUT=ROOT/'localization/review/investigation-resource-map.json'

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def main():
    if OUTPUT.exists():
        raise ValueError('Mapping already exists; verify/reuse it, never overwrite evidence')
    installation=json.loads((ASSETS/'installation-files.json').read_text())
    installed={row['path']:row['sha256'] for row in installation}
    for name in ['globalgamemanagers','resources.assets']:
        if sha(DATA/name)!=installed[name]:
            raise ValueError('Installed source version changed: '+name)
    manager=UnityPy.load(str(DATA/'globalgamemanagers'))
    resource_objects=[obj for obj in manager.objects if obj.type.name=='ResourceManager']
    if len(resource_objects)!=1:
        raise ValueError('Expected one resource manager')
    container=resource_objects[0].read_typetree()['m_Container']
    environments={}
    def resolve(asset,pointer):
        if asset not in environments:
            env=UnityPy.load(str(DATA/asset))
            environments[asset]=(env,{obj.path_id:obj for obj in env.objects})
        env,objects=environments[asset]
        if pointer['m_FileID']:
            asset=Path(env.file.externals[pointer['m_FileID']-1].path).name
        if asset not in environments:
            env=UnityPy.load(str(DATA/asset));environments[asset]=(env,{obj.path_id:obj for obj in env.objects})
        return asset,environments[asset][1][pointer['m_PathID']]
    # Preserve typed duplicates. Resources.Load<Sprite> chooses Sprite, not Texture2D.
    resources={}
    for path,pointer in container:
        if not path.startswith('investigations/'):
            continue
        asset=Path(manager.file.externals[pointer['m_FileID']-1].path).name if pointer['m_FileID'] else 'globalgamemanagers'
        if asset not in environments:
            env=UnityPy.load(str(DATA/asset));environments[asset]=(env,{obj.path_id:obj for obj in env.objects})
        obj=environments[asset][1][pointer['m_PathID']]
        resources.setdefault(path,[]).append((asset,obj))
    exports={(row['asset'],row['pathId']):row for row in json.loads((ASSETS/'objects.json').read_text()) if row['type']=='Texture2D' and row.get('output')}
    manifest={row['path']:row['sha256'] for row in json.loads((ASSETS/'output-manifest.json').read_text())}
    items=json.loads((ASSETS/'context/InvestigationDatabase.json').read_text())['data']['Items']
    mappings={};image_count=0
    for investigation in items:
        id=investigation['Id'];prefix='investigations/'+id.lower()+'/'
        images={}
        expected=['frame'+str(i).zfill(2) for i in range(1,investigation['NumFrames']+1)]
        for label in ['main','begin','end']+expected:
            path=prefix+label;entries=resources.get(path,[])
            sprites=[(asset,obj) for asset,obj in entries if obj.type.name=='Sprite']
            textures=[(asset,obj) for asset,obj in entries if obj.type.name=='Texture2D']
            if not sprites and label in ['main','begin','end']:
                continue
            if len(sprites)!=1 or len(textures)!=1:
                raise ValueError('Missing/ambiguous typed resource: '+path)
            sprite_asset,sprite=sprites[0];tree=sprite.read_typetree();texture_asset,texture=resolve(sprite_asset,tree['m_RD']['texture'])
            if (texture_asset,texture.path_id)!=(textures[0][0],textures[0][1].path_id):
                raise ValueError('Sprite texture disagrees with resource path: '+path)
            export=exports[(texture_asset,texture.path_id)];png=ASSETS/export['output']
            if sha(png)!=manifest[export['output']]:
                raise ValueError('Export changed: '+str(png))
            images[label]={'resourcePath':path,'sprite':{'asset':sprite_asset,'pathId':sprite.path_id},
                           'texture':{'asset':texture_asset,'pathId':texture.path_id},'spriteRect':tree['m_Rect'],
                           'png':str(png),'pngSha256':manifest[export['output']]}
            image_count+=1
        if any(label not in images for label in expected):
            raise ValueError('Incomplete frame mapping: '+id)
        if any(index<1 or index>investigation['NumFrames'] for index in investigation['CorrectOrder']):
            raise ValueError('Invalid original frame order: '+id)
        mappings[id]={'databaseRecord':investigation,'images':images,'scope':'Original visual context only; artwork stays unchanged.'}
    result={'schemaVersion':1,'status':'exact-resource-linkage-verified-not-semantic-or-runtime-acceptance',
            'inputs':{str(DATA/name):installed[name] for name in ['globalgamemanagers','resources.assets']},
            'contextSha256':sha(ASSETS/'context/InvestigationDatabase.json'),
            'consumerSha256':sha(ASSETS/'code/InvestigationDatabase.cs'),
            'mechanism':'InvestigationDatabase.GetInvestigationFramePath -> typed ResourceManager m_Container Sprite -> exact texture PPtr -> existing PNG. Resource keys are case-normalized for lookup; never match Frame01 basename alone.',
            'investigations':mappings,'investigationCount':len(mappings),'imageCount':image_count,
            'preserveExactly':'CorrectOrder, frame numbers, identities, arrests and all original image bytes unchanged.',
            'limits':'Static native resource linkage only. Wording author must inspect actual relevant frames; no semantic/visual/runtime review is implied.'}
    temporary=OUTPUT.with_suffix('.tmp');temporary.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n');temporary.replace(OUTPUT)
    print(json.dumps({'investigations':len(mappings),'mappedImages':image_count,'output':str(OUTPUT)}))

if __name__=='__main__':
    main()
