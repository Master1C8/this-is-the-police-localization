#!/usr/bin/env python3
"""Trace the three existing Lead localizers through original native GameObject parents."""
import hashlib,json,struct
from pathlib import Path
import UnityPy
ROOT=Path(__file__).resolve().parents[1];D=Path('/Applications/This Is the Police.app/Contents/Resources/Data');A=ROOT/'localization/assets';OUT=ROOT/'localization/review/puzzle-context/lead-ui-context.json'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 siblings_output=OUT.with_name('lead-slot-children.json')
 if OUT.exists() or siblings_output.exists():raise ValueError('Preserve immutable evidence')
 hashes={r['path']:r['sha256'] for r in json.loads((A/'installation-files.json').read_text())}
 for n in ['resources.assets','globalgamemanagers.assets']:assert sha(D/n)==hashes[n]
 env=UnityPy.load(str(D/'resources.assets'));objects={o.path_id:o for o in env.objects}
 scripts=UnityPy.load(str(D/'globalgamemanagers.assets'));names={o.path_id:o.read_typetree()['m_ClassName'] for o in scripts.objects if o.type.name=='MonoScript'}
 def component_info(obj):
  if obj.type.name!='MonoBehaviour':return obj.type.name
  raw=obj.get_raw_data();fid,pid=struct.unpack_from('<iq',raw,16)
  external=Path(obj.assets_file.externals[fid-1].path).name if fid else 'resources.assets'
  return names.get(pid,'UNKNOWN') if external=='globalgamemanagers.assets' else 'MonoBehaviour@'+external+':'+str(pid)
 traces=[];siblings=[]
 for binding in json.loads((A/'ui-localizers.json').read_text()):
  if binding['data'].get('TextId')!='Lead':continue
  go=binding['data']['m_GameObject'];assert go['m_FileID']==0
  current=go['m_PathID'];chain=[];seen=set()
  while current:
   assert current not in seen;seen.add(current)
   obj=objects[current];tree=obj.read_typetree();components=[];parent=0
   for _,p in tree['m_Component']:
    assert p['m_FileID']==0
    component=objects[p['m_PathID']];kind=component_info(component)
    components.append({'pathId':component.path_id,'class':kind})
    if component.type.name in ['Transform','RectTransform']:
     father=component.read_typetree()['m_Father'];assert father['m_FileID']==0
     if father['m_PathID']:
      parent_go=objects[father['m_PathID']].read_typetree()['m_GameObject'];assert parent_go['m_FileID']==0;parent=parent_go['m_PathID']
   chain.append({'gameObjectPathId':current,'name':tree['m_Name'],'components':components});current=parent
  traces.append({'localizer':binding,'chainFromLabel':chain})
  slots=next(x for x in chain if x['name']=='Slots');transform=next(x['pathId'] for x in slots['components'] if x['class']=='RectTransform');children=[]
  for ref in objects[transform].read_typetree()['m_Children']:
   assert ref['m_FileID']==0
   child_go=objects[ref['m_PathID']].read_typetree()['m_GameObject'];assert child_go['m_FileID']==0
   children.append({'gameObjectPathId':child_go['m_PathID'],'name':objects[child_go['m_PathID']].read_typetree()['m_Name']})
  siblings.append({'slots':slots['gameObjectPathId'],'root':chain[-1]['name'],'children':children})
 assert len(traces)==3
 OUT.write_text(json.dumps({'inputs':{str(D/n):hashes[n] for n in ['resources.assets','globalgamemanagers.assets']},'traces':traces,'acceptance':'Exact original native hierarchy/component linkage only; translation author chooses reviewed wording.'},ensure_ascii=False,indent=2)+'\n')
 siblings_output.write_text(json.dumps(siblings,indent=2)+'\n')
 for trace in traces:print(' / '.join(x['name'] for x in reversed(trace['chainFromLabel'])), [c['class'] for x in trace['chainFromLabel'] for c in x['components'] if c['class'] not in ['RectTransform','CanvasRenderer','TextMeshProUGUI','UITextLocalizer']])
if __name__=='__main__':main()
