#!/usr/bin/env python3
"""Trace serialized UI text to hierarchy and serialized controller fields."""
import collections, hashlib, json, struct
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from localization_inventory import load_ui

ROOT=Path(__file__).resolve().parents[1]
DATA=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
OUT=ROOT/'localization/review/ui-consumers.json'

def pointers(value, path=''):
    if isinstance(value,dict):
        if set(value)=={'m_FileID','m_PathID'}:
            yield path,value
        else:
            for k,v in value.items():
                yield from pointers(v,path+'/'+k)
    elif isinstance(value,(list,tuple)):
        for i,v in enumerate(value):
            yield from pointers(v,path+'/'+str(i))

def main():
    gaps=json.loads((ROOT/'localization/review/ui-source-gaps.json').read_text())
    ui=load_ui(ROOT/'localization/assets')
    by_asset=collections.defaultdict(list)
    for row in ui: by_asset[row['asset']].append(row)
    scripts={o.path_id:o.read().m_ClassName for o in UnityPy.load(str(DATA/'globalgamemanagers.assets')).objects if o.type.name=='MonoScript'}
    generator=TypeTreeGenerator('5.4.5f1')
    generator.load_local_dll_folder(str(DATA/'Managed'))
    all_results=[]; failures=[]
    for asset,rows in by_asset.items():
        print('Tracing',asset,flush=True)
        env=UnityPy.load(str(DATA/asset)); env.typetree_generator=generator
        gos={};transforms={};classes={};mono={};reverse=collections.defaultdict(list)
        objects={o.path_id:o for o in env.objects}
        for o in env.objects:
            if o.type.name=='GameObject':gos[o.path_id]=o.read_typetree()
            elif o.type.name in ['Transform','RectTransform']:transforms[o.path_id]=o.read_typetree()
            elif o.type.name=='MonoBehaviour':
                raw=o.get_raw_data();fid,pid=struct.unpack_from('<iq',raw,16)
                ext=o.assets_file.externals[fid-1].path if 0<fid<=len(o.assets_file.externals) else ''
                cls=scripts.get(pid,'') if Path(ext).name=='globalgamemanagers.assets' else ''
                classes[o.path_id]=cls
        ui_ids={r['pathId'] for r in rows}
        for pid,cls in classes.items():
            # Never invoke the known unsafe SVG generated reader or deserialize
            # localization tables containing other languages for this analysis.
            if not cls or cls.startswith(('SVG','TMP_')) or cls.endswith('Database') or cls in ['TextMeshProUGUI','TextMeshPro','Text']:continue
            try:tree=objects[pid].read_typetree(check_read=True)
            except Exception as e:
                failures.append({'asset':asset,'pathId':pid,'class':cls,'error':str(e)});continue
            mono[pid]=tree
            for path,ptr in pointers(tree):
                if path in ['/m_Script','/m_GameObject']:continue # Script header and ownership are not dataflow edges.
                if not 0<=ptr['m_FileID']<=len(objects[pid].assets_file.externals):
                    failures.append({'asset':asset,'pathId':pid,'class':cls,'field':path,'error':'Invalid external pointer in generated tree'})
                    continue
                fid=ptr['m_FileID'];target_asset=asset if fid==0 else Path(objects[pid].assets_file.externals[fid-1].path).name
                if target_asset==asset and ptr['m_PathID']:
                    reverse[ptr['m_PathID']].append({'controller':cls,'controllerPathId':pid,'field':path})
        go_trans={t['m_GameObject']['m_PathID']:pid for pid,t in transforms.items()}
        def hierarchy(go):
            parts=[];seen=set()
            while go and go not in seen:
                seen.add(go);g=gos.get(go)
                if not g:break
                parts.append({'pathId':go,'name':g['m_Name'],'activeSelf':g['m_IsActive'],
                    'components':[{'pathId':p['m_PathID'],'class':classes.get(p['m_PathID'],str(kind))} for kind,p in g['m_Component']]})
                transform=transforms.get(go_trans.get(go),{})
                parent=transforms.get(transform.get('m_Father',{}).get('m_PathID'),{})
                go=parent.get('m_GameObject',{}).get('m_PathID',0)
            return list(reversed(parts))
        for row in rows:
            chain=hierarchy(row['data']['m_GameObject']['m_PathID'])
            ancestor_references=[]
            for depth,g in enumerate(reversed(chain)):
                targets=[('GameObject',g['pathId']),('Transform',go_trans.get(g['pathId']))]
                # A parent window may be referenced by its controller component,
                # rather than by its GameObject or Transform. Keep that incoming
                # edge too; it is needed to locate Show(...) callers.
                targets += [('Component',c['pathId']) for c in g['components']
                            if c['pathId'] in classes and classes[c['pathId']]
                            not in ['TextMeshProUGUI','TextMeshPro','Text','UITextLocalizer']]
                for kind,target in targets:
                    for edge in reverse.get(target,[]):
                        ancestor_references.append(dict(edge,targetKind=kind,targetPathId=target,ancestorDepth=depth))
            all_results.append({'asset':asset,'pathId':row['pathId'],
                'value':row['data'].get('m_text',row['data'].get('m_Text','')),
                'hierarchy':chain,'path':'/'.join(g['name'] for g in chain),
                'references':reverse[row['pathId']], 'ancestorReferences':ancestor_references,
                'status':'evidence-only; semantic dataflow review pending'})
    result={'schemaVersion':2,'rows':all_results,'failures':failures,
        'summary':{'textObjects':len(all_results),'objectsWithControllerReference':sum(bool(r['references']) for r in all_results),
        'objectsWithAncestorReference':sum(bool(r['ancestorReferences']) for r in all_results),
        'readFailures':len(failures),'sourceGate':'not-inferred'},
        'limitations':['Only serialized controller edges within the same asset are indexed; ancestor references are candidate dataflow, not proof of a text assignment.'],
        'inputs':{'uiSourceGapsSha256':hashlib.sha256((ROOT/'localization/review/ui-source-gaps.json').read_bytes()).hexdigest()}}
    OUT.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n')
    print(json.dumps(result['summary']))

if __name__=='__main__':main()
