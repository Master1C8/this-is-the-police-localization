#!/usr/bin/env python3
"""Reconcile remaining native puzzle families with pinned actual semantic-read receipts."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def textsha(t):return hashlib.sha256(t.encode()).hexdigest()
def read(p):return json.loads(p.read_text())
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--output',type=Path,required=True);a=p.parse_args();out=a.output.resolve();out.relative_to(ROOT/'localization/review');assert not out.exists()
registry_path=ROOT/'localization/review/special-scenes.json';registry=read(registry_path)
policies_path=ROOT/'localization/ru/special-contract-policies.json';policies=read(policies_path)
audit=ROOT/'localization/review/ru-semantic-audit-01';coverage=read(audit/'full-read-coverage-01.json')
baseline_path=audit/'inputs/localization/ru/text.ru.draft.jsonl';assert sha(baseline_path)==coverage['candidateSha256']
baseline={r['uid']:r for r in map(json.loads,baseline_path.read_text().splitlines())}
draft=ROOT/'localization/ru/text.ru.draft.jsonl';rows={r['uid']:r for r in map(json.loads,draft.read_text().splitlines())}
read_by_uid={};receipt_hashes={}
for relative,digest in coverage['receiptSha256'].items():
 file=audit/relative;assert sha(file)==digest
 receipt_hashes[str(file.relative_to(ROOT))]=digest
 for uid in read(file)['reviewedUids']:read_by_uid.setdefault(uid,[]).append(str(file.relative_to(ROOT)))
accepted={r['uid']:r for r in read(ROOT/'localization/review/ru-correction-cycle-01/selected-corrections-02.json')}
for r in read(ROOT/'localization/review/ru-correction-cycle-02/adjudication.json')['changes']:accepted[r['uid']]=r
categories={'investigation','interrogation','psycho-test','serial-killer'}
cases=[c for c in registry['cases'] if c['category'] in categories];assert len(cases)==len({c['caseId'] for c in cases})==129
context_names={'investigation':'InvestigationDatabase','interrogation':'GangInterrogationDatabase','psycho-test':'PsychoTestDatabase','serial-killer':'SerialKillerDatabase'}
contexts={};context_paths={}
for cat,name in context_names.items():
 path=ROOT/('localization/assets/context/'+name+'.json');items=read(path)['data']['Items'];assert len(items)==len({r['Id'] for r in items})
 contexts[cat]={r['Id']:r for r in items};context_paths[str(path.relative_to(ROOT))]=sha(path)
 assert {c['caseId'].split('/',1)[1] for c in cases if c['category']==cat}==set(contexts[cat])
groups={}
for d in contexts['interrogation'].values():groups.setdefault((d['GangId'],d['PackIndex']),[]).append(d)
assert len(groups)==17 and all(any(d['IsRight'] for d in g) and any(not d['IsRight'] for d in g) for g in groups.values())
for gang in {d['GangId'] for d in contexts['interrogation'].values()}:
 indices=[d['PackIndex'] for d in contexts['interrogation'].values() if d['GangId']==gang];assert indices==sorted(indices)
mapping=read(ROOT/'localization/review/investigation-resource-map.json');assert mapping['contextSha256']==context_paths['localization/assets/context/InvestigationDatabase.json']
output=[];units_seen=set();modified=set();placeholder_ids=[]
for case in cases:
 cat=case['category'];key=case['caseId'].split('/',1)[1];data=contexts[cat][key];units=[]
 for unit in case['sourceOccurrences']:
  row=rows[unit['uid']];old=baseline[unit['uid']];assert row['id']==unit['id'] and row['source']==old['source'] and textsha(row['source'])==unit['sourceSha256']
  assert not row['source'] or row['uid'] in read_by_uid
  if row['target']!=old['target']:
   assert row['uid'] in accepted and row['target']==accepted[row['uid']]['after'];modified.add(row['uid'])
  units_seen.add(row['uid']);units.append(dict(row,priorReadReceipts=read_by_uid.get(row['uid'],[]),targetSha256=textsha(row['target'])))
 solution={};limits=[]
 if cat=='interrogation':
  solution={'gangId':data['GangId'],'packIndex':data['PackIndex'],'isRight':bool(data['IsRight']),'samePackQuestionIds':[d['Id'] for d in groups[(data['GangId'],data['PackIndex'])]]}
 elif cat=='psycho-test':solution={'pictureId':key,'orderedSuffixes':['GOOD1','GOOD2','BAD'],'scoreIncrementByIndex':[1,1,0],'nextPictureOnAllChoices':True}
 elif cat=='serial-killer':
  assert 1<=data['RightFrameIndex']<=3 and 1<=data['RightLocationIndex']<=len(data['EvidenceLocationIds'])
  solution={'rightFrameIndex':data['RightFrameIndex'],'sequenceOrder':data['FrameOrder'],'rightLocationIndex':data['RightLocationIndex'],'rightLocationId':data['EvidenceLocationIds'][data['RightLocationIndex']-1],'allEvidenceLocationIds':data['EvidenceLocationIds']}
  limits.append('Original postcard recognition and letter-bearing artwork are not changed or visually accepted by this metadata reconciliation.')
 else:
  if not data['CorrectOrder']:
   assert data['NumFrames']==0 and not data['Arrests'] and not data['LocationId'];placeholder_ids.append(key)
   solution={'sourceProfile':'zero-frame-empty-source-metadata','fixedSequenceTestApplicable':False,'correctOrder':[]};limits.append(policies[cat]['emptySourceProfileContract'])
  else:
   assert len(set(data['CorrectOrder']))==len(data['CorrectOrder']) and all(1<=n<=data['NumFrames'] for n in data['CorrectOrder'])
   assert key in mapping['investigations']
   solution={'correctOrder':data['CorrectOrder'],'numFrames':data['NumFrames'],'sameLengthNegativeControl':list(reversed(data['CorrectOrder'])),'arrests':data['Arrests'],'imageResourceMapping':'localization/review/investigation-resource-map.json#'+key}
   assert solution['sameLengthNegativeControl']!=solution['correctOrder']
 output.append({'caseId':case['caseId'],'category':cat,'policy':policies[cat],'sourceMetadata':data,'sourceDesignatedSolution':solution,'sourceTargetRows':units,'limits':limits,'editorial':'Prior complete actual read retained; changed fields match author-adjudicated replacements. No new semantic reading credited by this script.','runtimeVisual':'not-run for this case; representative actual outcome/layout checks remain separate','independentReview':'unavailable'})
assert len(placeholder_ids)==3 and set(placeholder_ids)=={'INVEST0061','INVEST0062','INVEST0063'}
proofs=ROOT/'localization/review/ru-special-contracts-02';proof_hashes={str(f.relative_to(ROOT)):sha(f) for f in proofs.glob('*.json')}
inputs={'localization/ru/special-contract-policies.json':sha(policies_path),'localization/review/special-scenes.json':sha(registry_path),'localization/review/ru-semantic-audit-01/full-read-coverage-01.json':sha(audit/'full-read-coverage-01.json'),'localization/review/investigation-resource-map.json':sha(ROOT/'localization/review/investigation-resource-map.json'),'scripts/reconcile-ru-registry-contracts.py':sha(Path(__file__))};inputs.update(context_paths)
result={'kind':'remaining-registry-author-contract-preparation','candidateSha256':sha(draft),'cases':output,'counts':{'preparedCaseGroups':len(output),'categories':{c:sum(x['category']==c for x in output) for c in sorted(categories)},'distinctSourceOccurrences':len(units_seen),'nonemptySourceOccurrences':sum(bool(rows[u]['source']) for u in units_seen),'appliedChangedOccurrencesInGroups':len(modified),'sourceZeroFrameProfiles':len(placeholder_ids),'interrogationPacks':len(groups),'newSemanticReadsCredited':0},'inputs':inputs,'nativeProofs':proof_hashes,'existingReadReceiptHashes':receipt_hashes,'readiness':'Author adaptation contracts prepared; no independent acceptance or per-case native runtime pass inferred. Zero-frame source profiles explicitly classified instead of inventing solutions.'}
out.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n');print(json.dumps(result['counts']))
