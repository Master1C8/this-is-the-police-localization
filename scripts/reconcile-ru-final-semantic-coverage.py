#!/usr/bin/env python3
"""Bind the completed author read and accepted independent deltas to final wording."""
import hashlib
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def rows(path):return [json.loads(line) for line in path.read_text().splitlines()]
audit=ROOT/'localization/review/ru-semantic-audit-01'
coverage=json.loads((audit/'full-read-coverage-01.json').read_text())
old_path=audit/'inputs/localization/ru/text.ru.draft.jsonl'
current_path=ROOT/'localization/ru/text.ru.draft.jsonl'
assert sha(old_path)==coverage['candidateSha256']
old=rows(old_path);current=rows(current_path)
assert len(old)==len(current)==10297
reviewed=[]
for relative,digest in coverage['receiptSha256'].items():
 p=audit/relative;assert sha(p)==digest
 receipt=json.loads(p.read_text())
 assert receipt['kind']=='actual-source-target-semantic-read-receipt'
 reviewed.extend(receipt['reviewedUids'])
assert len(reviewed)==len(set(reviewed))==coverage['reviewedOccurrences']==8235
reviewed=set(reviewed)
changed=set()
credits={'IntroPublisherTitle','IntroDeveloperTitle','PublisherName1','PublisherName2','DeveloperName'}
exempt_empty=[];exempt_credit=[]
for original,final in zip(old,current):
 for key in ['uid','ordinal','id','source','protectedTokens']:assert original[key]==final[key],(key,original['uid'])
 if original['target']!=final['target']:changed.add(final['uid'])
 if final['uid'] not in reviewed:
  if not final['source'] and not final['target']:exempt_empty.append(final['uid'])
  elif final['id'] in credits and final['source']==final['target']:exempt_credit.append(final['uid'])
  else:raise AssertionError('Unreviewed nonexempt source occurrence: '+final['uid'])
assert len(exempt_empty)==2057 and len(exempt_credit)==5
closure=ROOT/'localization/review/ru-correction-cycle-03/closure-01/closure-ids.txt'
independent=set(closure.read_text().splitlines())
review_path=ROOT/'localization/review/ru-independent-diff-02/review.json'
review=json.loads(review_path.read_text())
assert review['candidateSha256']==sha(current_path) and review['status']=='clean-independent-delta'
assert len(changed)==211 and changed<=independent and len(independent)==1736
package_check=ROOT/'localization/checks/ru-current-package-final-04.json'
package=json.loads(package_check.read_text())
assert package['status']=='passed' and package['candidateSha256']==sha(current_path)
assert package['currentIndependentClosureRows']==1736
result={'kind':'retained-full-author-read-plus-current-independent-delta-reconciliation','status':'pass-current-wording-covered','candidateSha256':sha(current_path),'fullAuthorReadOccurrences':8235,'fullAuthorReadDistinctTextIds':8231,'currentChangedOccurrenceTargetsSinceFullRead':211,'allChangedTargetsInAcceptedIndependentClosure':True,'currentIndependentClosureOccurrences':1736,'independentCoverageBoundary':'1688 retained prior independent rows plus48 new independent delta reads; not a second full-corpus read.','unchangedAutoEmptyExemptions':2057,'exactExcludedOpeningCredits':5,'unexplainedOccurrences':0,'newSemanticReadsCredited':0,'historicalPendingStatuses':'The original full-read and correction manifests record their historical pending states. The current clean independent review, package check, source closure and native acceptance supersede those pending states only within their documented scopes.','evidenceSha256':{str(p.relative_to(ROOT)):sha(p) for p in [audit/'full-read-coverage-01.json',old_path,review_path,closure,package_check]},'recipeSha256':sha(Path(__file__))}
out=ROOT/'localization/review/ru-final-semantic-coverage-04.json';assert not out.exists();out.write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps({k:result[k] for k in ['status','fullAuthorReadOccurrences','currentChangedOccurrenceTargetsSinceFullRead','unexplainedOccurrences']}))
