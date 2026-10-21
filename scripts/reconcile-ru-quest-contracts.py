#!/usr/bin/env python3
"""Bind the existing full text read to native quest solutions; never invent review coverage."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--output',type=Path,required=True)
args=parser.parse_args();OUT=args.output.resolve();OUT.relative_to(ROOT/'localization/review')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def textsha(value):return hashlib.sha256(value.encode()).hexdigest()
def read(name):return json.loads((ROOT/name).read_text())
assert not OUT.exists()
coverage=read('localization/review/ru-semantic-audit-01/quest-case-coverage-01.json')
registry=read('localization/review/special-scenes.json')
assert sha(ROOT/coverage['registryPath'])==coverage['registrySha256']
baseline_path=ROOT/'localization/review/ru-semantic-audit-01/inputs/localization/ru/text.ru.draft.jsonl'
assert sha(baseline_path)==coverage['candidateSha256']
baseline={r['uid']:r for r in map(json.loads,baseline_path.read_text().splitlines())}
draft=ROOT/'localization/ru/text.ru.draft.jsonl'
rows={r['uid']:r for r in map(json.loads,draft.read_text().splitlines())}
by_id={r['id']:r for r in rows.values()}
selected=read('localization/review/ru-correction-cycle-01/selected-corrections-02.json')
accepted={r['id']:r for r in selected}
adjudication=read('localization/review/ru-correction-cycle-01/adjudication/002-proposals-030-156.json')
rejected=next(r for r in adjudication['items'] if r['id']=='CRIME5140_DESC')
assert rejected['textDecision']=='reject proposal; retain authored target'
context=read('localization/assets/context/TextQuestDatabase.json')['data']['Items']
assert len(context)==len({r['Id'] for r in context})==307
context={r['Id']:r for r in context}
registered={r['caseId']:r for r in registry['cases'] if r['category']=='text-quest'}
assert len(coverage['cases'])==len(registered)==307
assert {r['caseId'] for r in coverage['cases']}==set(registered)
read_receipts={};output=[];finding_ids=set();changed=set()
for case in coverage['cases']:
    assert case['caseId'] in registered
    key=case['caseId'].split('/',1)[1];data=context[key];units=[]
    assert {r['uid'] for r in case['occurrences']}=={r['uid'] for r in registered[case['caseId']]['sourceOccurrences']}
    for item in case['occurrences']:
        current=rows[item['uid']];old=baseline[item['uid']]
        assert current['id']==item['id'] and current['source']==old['source']
        assert textsha(current['source'])==item['sourceSha256']
        receipts=[]
        for receipt in item['readReceipts']:
            name=receipt['receipt'];actual=read_receipts.setdefault(name,sha(ROOT/name))
            assert actual==receipt['receiptSha256'],name
            receipts.append(name)
        assert not current['source'] or item['coverage']=='actually-read' and receipts
        status='prior-full-semantic-read-retained'
        if current['target']!=old['target']:
            assert current['id'] in accepted and current['target']==accepted[current['id']]['after']
            changed.add(current['uid']);status='author-adjudicated-correction-applied; independent-diff-pending'
        for finding in item['queuedFindings']:
            finding_ids.add(finding['id'])
            if finding['id'] not in accepted:
                assert finding['id']==rejected['id'] and current['target']==old['target']
                assert textsha(current['target'])==rejected['selectedTargetSha256']
        units.append({'uid':current['uid'],'id':current['id'],'source':current['source'],'target':current['target'],'sourceSha256':textsha(current['source']),'targetSha256':textsha(current['target']),'priorReadReceipts':receipts,'evidenceStatus':status})
    choices=[]
    for suffix,value,effect in [('RIGHT',0,'Increase maximum success-range bound by native configured amount'),('NEUTRAL',1,'Leave the success-range bounds unchanged'),('WRONG',2,'Decrease minimum success-range bound by native configured amount')]:
        row=by_id[key+'_'+suffix]
        choices.append({'id':row['id'],'target':row['target'],'nativeEnum':value,'originalEffect':effect})
    output.append({'caseId':case['caseId'],'callId':data['CallId'],'decision':'Keep all three authored choices on their source-designated enum values; preserve source clues and distractor meaning. Native display order is randomized, so no fixed left/middle/right solution. No localized wording is parsed as a dispatch key.','choices':choices,'sourceTargetRows':units,'adaptation':'Display text only; original quest/call IDs, enum mapping, randomization, callback and outcome code retained. Original artwork retained under owner exclusion.','editorial':'Prior actual full read and author correction adjudications reconciled; no new semantic read or independent acceptance credited.','runtimeVisual':'not-run for this quest; all three native outcomes and actual layout still require representative QA.'})
assert len(output)==307 and len(finding_ids)==48 and finding_ids-set(accepted)=={'CRIME5140_DESC'}
unique_units={r['uid']:r for c in output for r in c['sourceTargetRows']}
assert sum(bool(r['source']) for r in unique_units.values())==coverage['counts']['distinctNonemptyCaseOccurrences']
assert sum(not r['source'] for r in unique_units.values())==coverage['counts']['distinctEmptySourceOccurrences']
inputs=['localization/review/ru-semantic-audit-01/quest-case-coverage-01.json','localization/review/ru-correction-cycle-01/selected-corrections-02.json','localization/review/ru-correction-cycle-01/application-receipt.json','localization/review/ru-correction-cycle-02/application-receipt.json','localization/review/ru-correction-cycle-01/adjudication/002-proposals-030-156.json','localization/assets/context/TextQuestDatabase.json','localization/assets/code/TextQuest.cs','localization/assets/code/TextQuestAnswers.cs','localization/review/ru-special-contracts-01/text-quest-window-il.json','localization/review/ru-special-contracts-01/text-quest-button-bindings.json','source/glossary-ru.json','scripts/reconcile-ru-quest-contracts.py']
result={'kind':'author-special-scene-contracts-reconciled-with-existing-full-read','candidateSha256':sha(draft),'cases':output,'counts':{'contractsPrepared':307,'reusedNonemptyReadOccurrences':coverage['counts']['distinctNonemptyCaseOccurrences'],'reviewedCaseFindingIds':len(finding_ids),'acceptedFindingIds':47,'rejectedFindingIds':1,'newSemanticReadsCredited':0},'nativeConsumerDecision':'RandomizeAnswers permutes enum1,0,2 without replacement. OptionTexts[i] uses GetAnswerText(answers[i]); serialized buttons pass exactly i=0,1,2. OnClose returns answers[selectedIndex]. TextQuest.ModifySRM uses the enum, not localized strings. The native title may omit location when the combined title exceeds30characters; this existing behavior is retained.','independentReview':'unavailable; not substituted by this reconciliation','acceptance':'contracts prepared; independent diff and representative native choice/layout acceptance pending','inputs':{name:sha(ROOT/name) for name in inputs},'priorReadReceipts':read_receipts}
OUT.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n')
print(json.dumps(result['counts']))
