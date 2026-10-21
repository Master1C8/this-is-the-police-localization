#!/usr/bin/env python3
"""Build reproducible special-scene dependency groups; never claims semantic review."""
import hashlib,json,re
from localization_inventory import load_ui
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];A=ROOT/'localization/assets';O=ROOT/'localization/review'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=True,indent=2)+'\n')
def main():
 rows=[json.loads(x) for x in (A/'text/source.en.jsonl').read_text().splitlines()];cases=[]
 def add(cid,title,category,selected,deps,behavior,invariant,route,checks,status='needs-review'):
  assert selected,cid
  cases.append({'caseId':cid,'title':title,'category':category,'sourceOccurrences':[{'uid':r['uid'],'id':r['id'],'sourceSha256':hashlib.sha256(r['source'].encode()).hexdigest()} for r in selected], 'dependencies':[{'file':p,'sha256':sha(A/p)} for p in deps], 'observedBehavior':behavior,'invariant':invariant,'adaptationRoute':route,'acceptanceScenarios':checks,'limits':'Static group discovery. Reachability, complete visual dependencies and full semantic reading remain pending.','localeDecisions':{},'statuses':{'sourceAnalysis':status,'editorial':'not-run','adapter':'not-run','structural':'passed','runtimeVisual':'not-run'}})
 families=[('TextQuestDatabase','text-quest','Branch answer labels','Right/Neutral/Wrong labels map to enum values and alter success range; choice words are display text, not dispatch keys.','code/TextQuest.cs'),('InvestigationDatabase','investigation','Clues and frame order','CorrectOrder and arrest/offender arrays are controls; witness/clue/frame wording must agree with images.','code/StaticInvestigation.cs'),('GangInterrogationDatabase','interrogation','Interrogation answer','IsRight and PackIndex group outcomes; do not change truth or question-to-answer correspondence.','code/GangInterrogation.cs'),('PsychoTestDatabase','psycho-test','Image interpretation','GOOD1/GOOD2/BAD map to fixed answer identities, including negative interpretation.','code/PsychoTestQuestion.cs'),('SerialKillerDatabase','serial-killer','Killer clues','RightFrameIndex/FrameOrder/RightLocationIndex and visual evidence jointly define the solution.','code/SerialKillerMurder.cs')]
 for db,cat,title,behavior,consumer in families:
  p='context/'+db+'.json';items=json.loads((A/p).read_text())['data']['Items']
  for item in items:
   prefix=item['Id'];selected=[r for r in rows if r['id']==prefix or r['id'].startswith(prefix+'_')]
   if cat=='serial-killer':selected += [r for r in rows if r['id'].startswith('SerialKiller')]
   if cat=='text-quest':selected += [r for r in rows if r['id'].startswith(item['CallId']+'_')]
   if selected:add(cat+'/'+prefix,title+' '+prefix,cat,selected,[p,consumer],behavior,'Keep protected identities/outcomes and all clues consistent.','Review whole group; display wording only, keep controls exact.',['Positive: source-designated correct choice reaches its original success result.','Negative: each distractor retains its original failure/neutral result; test with unrelated guards satisfied.'])
 cop=[r for r in rows if 'copcake' in r['source'].lower() or r['id'] in ['SCENE0747_TEXT','SCENE0744_TEXT']]
 add('wordplay/copcake','Copcake recurring nickname','wordplay',cop,['code/StoryScene.cs','code/StoryTextField.cs'],'Cop/cupcake pun recurs in letters and dialogue and is explicitly called a pun.','Keep recurring nickname, mocking affection and explicit pun callback.','Editorial group; reuse approved target nickname only after glossary/locale review.',['Positive: every nickname occurrence and callback works together.','Negative: unrelated nickname or removed joke explanation is rejected.'])
 broken=[r for r in rows if r['id'].startswith('INVEST0013_')]
 add('language/forged-note','Deliberately misspelled note','intentional-errors',broken,['context/InvestigationDatabase.json','code/StaticInvestigation.cs'],'INVEST0013_CLUE3 explicitly introduces a note containing numerous errors.','Preserve meaningful deliberate errors and clue relationships.','Review full case before adapting intentional spelling errors.',['Positive: target note reads deliberately error-filled.','Negative: fluent corrected spelling fails the scene contract.'])
 dynamic=[r for r in rows if '<Random' in r['source']]
 add('assembly/random-officers','Runtime officer-name insertion','dynamic-text',dynamic,['code/SideQuest.cs','code/CityHallSideQuest22Assignment.cs'],'Exact RandomSurname/RandomAsianCop tags are replaced by selected officer surnames wrapped in bold markup.','Preserve tag spellings, multiplicities, participant number and neutral agreement where necessary.','Editorial + dynamic-name grammar tests; no translated tag names.',['Positive: one/two officer names substitute without leftover tags.','Negative: altered tag or mismatched participant agreement is rejected.'])
 candidates=[{'uid':r['uid'],'id':r['id'],'sourceSha256':hashlib.sha256(r['source'].encode()).hexdigest()} for r in rows if re.search(r'\b(rhym\w*|poe[mt]\w*|riddles?|passwords?|puns?|jokes?|spell\w*|letters?|anagrams?|acrostics?|backwards|lyrics?|hidden)\b',r['source'],re.I)]
 registry={'schemaVersion':1,'game':'this-is-the-police','buildIdentity':'assets/installation-files.json','sourceInventory':'assets/text/source.en.jsonl','sourceInventorySha256':sha(A/'text/source.en.jsonl'),'discovery':{'status':'needs-review','method':'Database grammar and inspected runtime consumers; known wordplay and spelling scenes; keyword candidates are not semantic coverage.','familiesIndexed':[x[0] for x in families],'familiesPending':['Full 10235-row semantic discovery including newspaper hidden messages and literary references','All raster artwork at legible resolution','Outlined SVG lettering','Videos/audio and code-generated literal display text','Serialized UI values overwritten dynamically or intentionally unlocalized'],'exclusions':['No game launch, translation, texture production or installation in this task']},'cases':cases,'keywordCandidates':candidates,'sourceGate':'needs-review','localePretranslationGate':'needs-review'}
 require=[r['uid'] for r in rows];assert len(require)==len(set(require))
 assert len(cases)==len({c['caseId'] for c in cases})
 write(O/'special-scenes.json',registry)
 (O/'special-scenes-index.md').write_text('# Special-scene index\n\nStatic dependency groups; full semantic and visual discovery remains pending. Registration is not locale adaptation acceptance.\n\n'+''.join('- `'+c['caseId']+'`: '+str(len(c['sourceOccurrences']))+' occurrences; '+c['statuses']['sourceAnalysis']+'\n' for c in cases))
 print(json.dumps({'groups':len(cases),'keywordCandidates':len(candidates),'sourceGate':'needs-review'}))
def additional_indexes():
 objects=json.loads((A/'objects.json').read_text());ui=load_ui(A);bindings=json.loads((A/'ui-localizers.json').read_text());lookup={}
 for item in bindings:
  target=item['data']['Text']
  if target['m_FileID']==0:lookup.setdefault((item['asset'],target['m_PathID']),[]).append(item['data']['TextId'])
 gaps=[]
 for item in ui:
  value=item['data'].get('m_text','')
  if not value:continue
  ids=lookup.get((item['asset'],item['pathId']),[])
  gaps.append({'asset':item['asset'],'pathId':item['pathId'],'value':value,'localizedBy':ids,'status':'localized-initial-value' if ids else 'needs-runtime-consumer-review'})
 write(O/'ui-source-gaps.json',gaps)
 known={('resources.assets',38):'Ulrich’s List lettering in atlas',('resources.assets',1089):'Motel sign',('resources.assets',2122):'Music Show sign'}
 candidates=[]
 for item in objects:
  if item['type']!='Texture2D' or 'output' not in item:continue
  reason=known.get((item['asset'],item['pathId']))
  if not reason and (item['name'].startswith('VINYL') or 'Logo' in item['name']):reason='Name-based lettering candidate; requires full visual review'
  if reason:candidates.append({'asset':item['asset'],'pathId':item['pathId'],'output':item['output'],'sha256':item['sha256'],'reason':reason,'status':'excluded-by-owner','translationAssignment':False,'adaptation':'Preserve original raster/vector artwork unchanged; technical reference only'})
 write(O/'image-text-candidates.json',candidates)

if __name__=='__main__':
 main()
 additional_indexes()

