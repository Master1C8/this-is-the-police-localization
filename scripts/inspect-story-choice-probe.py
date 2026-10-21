#!/usr/bin/env python3
"""Pin native S05 renderer/choice bindings without reading multilingual tables."""
from pathlib import Path
import hashlib,json,struct
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
ROOT=Path(__file__).resolve().parents[1]
DATA=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 out=ROOT/'localization/review/story-choice-probe.json'
 assert not out.exists(),'Preserve prior evidence; reconcile before replacement'
 assert sha(DATA/'resources.assets')=='79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c'
 scripts={o.path_id:o.read().m_ClassName for o in UnityPy.load(str(DATA/'globalgamemanagers.assets')).objects if o.type.name=='MonoScript'}
 env=UnityPy.load(str(DATA/'resources.assets'));gen=TypeTreeGenerator('5.4.5f1');gen.load_local_dll_folder(str(DATA/'Managed'));env.typetree_generator=gen
 objects={o.path_id:o for o in env.objects};trees={};classes={}
 for pid,o in objects.items():
  if o.type.name!='MonoBehaviour':continue
  fid,sid=struct.unpack_from('<iq',o.get_raw_data(),16)
  if 0<fid<=len(o.assets_file.externals) and Path(o.assets_file.externals[fid-1].path).name=='globalgamemanagers.assets':classes[pid]=scripts.get(sid,'')
 def tree(pid):
  if pid not in trees:trees[pid]=objects[pid].read_typetree(check_read=True)
  return trees[pid]
 scenes=[(pid,tree(pid)) for pid,c in classes.items() if c=='StoryScene' and tree(pid).get('SceneId')=='S05'];assert len(scenes)==1
 sceneid,scene=scenes[0];frames=[{'pathId':p['m_PathID'],'hasChoice':bool(tree(p['m_PathID'])['hasChoice'])} for p in scene['Frames']];assert sum(f['hasChoice'] for f in frames)==1
 ui=json.loads((ROOT/'localization/review/ui-consumers.json').read_text())['rows'];labels=[]
 for row in ui:
  if not row['path'].startswith('S05/') or not any(c['class']=='StoryFrame' for g in row['hierarchy'] for c in g['components']):continue
  refs=[r for r in row['references'] if r['controller']=='UITextLocalizer'];assert len(refs)==1
  localizer=tree(refs[0]['controllerPathId']);buttons=[]
  for g in row['hierarchy']:
   for c in g['components']:
    if c['class']=='Button':buttons.append({'pathId':c['pathId'],'calls':tree(c['pathId'])['m_OnClick']['m_PersistentCalls']['m_Calls']})
  labels.append({'path':row['path'],'textPathId':row['pathId'],'textId':localizer['TextId'],'buttons':buttons})
 assert len(labels)==2
 fields=[{'pathId':p['m_PathID'],'isNarrating':bool(tree(p['m_PathID'])['IsNarrating'])} for p in scene['TextFields']]
 timeline=[r for r in json.loads((ROOT/'localization/assets/context/StorySceneDatabase.json').read_text())['data']['Items'] if r['SceneId']=='S05']
 keys={r['Id']+'_TEXT' for r in timeline if not r['IsNewFrame']}|{r['textId'] for r in labels}
 source=[r for r in map(json.loads,(ROOT/'localization/assets/text/source.en.jsonl').read_text().splitlines()) if r['id'] in keys];assert {r['id'] for r in source}==keys
 result={'scene':'S05','scenePathId':sceneid,'frames':frames,'textFields':fields,'choiceLabels':labels,'timeline':timeline,'source':source,'originalResourcesSha256':sha(DATA/'resources.assets'),'scriptSha256':sha(Path(__file__)),'limits':'Static bindings only; native callback progression and synthetic Cyrillic rendering still require runtime evidence. No existing Russian wording read.'}
 out.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n');print(json.dumps({'frames':frames,'textFields':fields,'choiceLabels':labels,'sourceRows':len(source)},ensure_ascii=False,indent=2))
if __name__=='__main__':main()
