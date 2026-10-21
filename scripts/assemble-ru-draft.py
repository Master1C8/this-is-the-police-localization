#!/usr/bin/env python3
"""Assemble directly authored RU batches; never fill untranslated text with English."""
import hashlib,importlib.util,json
from pathlib import Path
from localization_inventory import source_rows,preserved_sources,source_inputs
ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write_json(p,x):p.write_text(json.dumps(x,ensure_ascii=False,indent=2)+'\n')
def jsonl(p,rows):p.write_text(''.join(json.dumps(x,ensure_ascii=False)+'\n' for x in rows))
def editorial_evidence(candidate):
 audit=ROOT/'localization/review/ru-semantic-audit-01'
 coverage=audit/'full-read-coverage-01.json'
 if not coverage.exists():return None
 evidence=json.loads(coverage.read_text());manifest_path=audit/'manifest.json'
 assert sha(manifest_path)==evidence['manifestSha256'],'Semantic baseline manifest changed'
 manifest=json.loads(manifest_path.read_text())
 for item in manifest['files']:
  if item['path'].startswith(('source/','localization/assets/')):
   assert sha(ROOT/item['path'])==item['sha256'],'Semantic source dependency changed: '+item['path']
 result={'baselineCoverageFile':str(coverage.relative_to(ROOT)),'baselineCoverageSha256':sha(coverage),'baselineCandidateSha256':evidence['candidateSha256'],'baselineReviewedOccurrences':evidence['reviewedOccurrences'],'baselineStatus':'complete author read with findings; not independent acceptance','currentCandidateSha256':sha(candidate),'currentStatus':'not covered by a clean independent dependency audit'}
 chain=evidence['candidateSha256'];operations=0;receipts=[];matched=None
 for applied in sorted((ROOT/'localization/review').glob('ru-correction-cycle-*/application-receipt.json')):
  receipt=json.loads(applied.read_text());cycle=json.loads(applied.with_name('manifest.json').read_text())
  assert cycle['candidateBeforeSha256']==chain,'Correction receipt chain is discontinuous: '+str(applied)
  chain=receipt['derivedDraftSha256'];operations+=receipt['changedOccurrences']
  receipts.append({'path':str(applied.relative_to(ROOT)),'sha256':sha(applied),'candidateAfterSha256':chain})
  if chain==sha(candidate):matched=(applied,operations,list(receipts))
 if matched:
  applied,operations,receipts=matched
  result.update(correctionReceiptFile=str(applied.relative_to(ROOT)),correctionReceiptSha256=sha(applied),correctionReceiptChain=receipts,appliedCorrections=operations,currentStatus=str(operations)+' adjudicated correction operations reconciled; independent dependency review and final runtime pending')
 elif receipts:
  result.update(historicalCorrectionReceipts=receipts,currentStatus='Current draft differs from completed correction receipts; new delta reconciliation pending. No clean-current-audit claim.')
 return result
def main():
 assets=ROOT/'localization/assets';out=ROOT/'localization/ru';rows=source_rows(assets);preserve=preserved_sources(assets)
 spec=importlib.util.spec_from_file_location('validator',ROOT/'scripts/validate-localization-assets.py');v=importlib.util.module_from_spec(spec);spec.loader.exec_module(v)
 targets={};batches=[];known={r['id'] for r in rows};protected_ids={r['id'] for r in rows if r['uid'] in preserve}
 for file in sorted((out/'batches').glob('*.targets.json')):
  def unique(pairs):
   d={}
   for k,value in pairs:
    if k in d:raise ValueError('Duplicate authored key: '+k)
    d[k]=value
   return d
  t=json.loads(file.read_text(),object_pairs_hook=unique)
  assert not (set(t)-known),'Unknown IDs';assert not (set(t)&set(targets)),'Overlapping batches';assert not (set(t)&protected_ids),'Excluded credits must not be authored'
  src=[r for r in rows if r['id'] in t];dst=[dict(r,target=t[r['id']]) for r in src];v.validate_candidate(src,dst,preserve)
  assert all(r['target']=='' for r in dst if r['source']==''),'Empty source must remain empty'
  path=file.with_name(file.name.replace('.targets.json','.jsonl'));jsonl(path,dst);targets.update(t);batches.append({'authoredFile':str(file.relative_to(ROOT)),'authoredSha256':sha(file),'boundFile':str(path.relative_to(ROOT)),'boundSha256':sha(path),'occurrences':len(dst),'keys':len(t)})
 empty={r['uid']:'' for r in rows if r['source']==''}
 draft=[dict(r,target=preserve.get(r['uid'],targets.get(r['id'],empty.get(r['uid'])))) for r in rows]
 for s,t in zip(rows,draft):assert {k:x for k,x in s.items() if k!='target'}=={k:x for k,x in t.items() if k!='target'}
 path=out/'text.ru.draft.jsonl';jsonl(path,draft)
 translated_path=out/'text.ru.translated.jsonl'
 jsonl(translated_path,[r for r in draft if r['id'] in targets])
 missing=sum(r['target'] is None for r in draft)
 receipt={'status':('partial-authored-draft-not-release' if missing else 'authored-draft-complete-not-release'),'locale':'ru','sourceInputs':source_inputs(assets),'glossaryFile':'source/glossary-ru.json','glossarySha256':sha(ROOT/'source/glossary-ru.json'),'sourceOccurrences':len(rows),'authoredOccurrences':sum(r['id'] in targets for r in rows),'authoredDistinctKeys':len(targets),'excludedCreditOccurrencesPreserved':len(preserve),'untranslatedOccurrences':missing,'draftFile':str(path.relative_to(ROOT)),'draftSha256':sha(path),'batches':batches,'validation':('All authored rows pass exact source-field, placeholder/tag, duplicate and story-colon contracts. Untranslated rows remain null; complete-corpus validation requires every row.' if missing else 'All source occurrences have targets or exact preservation values. Authored rows pass exact source-field, placeholder/tag, duplicate and story-colon contracts. Complete-corpus validation is recorded separately; semantic and runtime acceptance remain pending.'),'semanticReview':'Draft authored directly from English; final complete semantic audit pending.','independentReview':'not available; no external reviewer or model dispatched','runtime':'Assembly does not establish runtime acceptance. Consult hash-bound candidate receipts and localization/checkpoint.json; changed text needs explicit runtime applicability review.','sourceIndependence':'No shipped Russian wording consulted.','creditsAndArtwork':'Excluded; only ordinary Credits menu label translated.','authoringPriority':'Owner directed immediate asset translation on 2026-10-21; prior incomplete source/editorial gates remain explicitly pending, not silently accepted.'}
 receipt['translatedOnlyFile']=str(translated_path.relative_to(ROOT));receipt['translatedOnlySha256']=sha(translated_path)
 receipt['nonemptyAuthoredOccurrences']=sum(r['id'] in targets and r['source']!='' for r in rows)
 receipt['emptySourceOccurrencesPreserved']=len(empty)
 receipt['emptySourceOccurrencesAutomaticallyPreserved']=sum(r['uid'] in empty and r['id'] not in targets for r in rows)
 receipt['emptySourcePolicy']='Exact empty sources stay empty; they are not linguistic translations or omissions. Only nonempty unassigned rows remain null.'
 evidence=editorial_evidence(path)
 if evidence:
  receipt['editorialEvidence']=evidence
  receipt['semanticReview']='Complete authored source-target read recorded on pinned baseline; current correction and acceptance status are in editorialEvidence.'
 write_json(out/'progress.json',receipt);print(json.dumps({k:receipt[k] for k in ['status','authoredOccurrences','untranslatedOccurrences','excludedCreditOccurrencesPreserved']},indent=2))
if __name__=='__main__':main()
