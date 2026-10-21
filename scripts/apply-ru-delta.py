#!/usr/bin/env python3
"""Prepare/apply an authored bounded correction cycle with immutable dependency evidence."""
import argparse
import hashlib
import importlib.util
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path
from localization_inventory import source_rows,preserved_sources,source_inputs

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def encoded(d):return (json.dumps(d,ensure_ascii=False,indent=2)+'\n').encode()
def put(p,data):
    payload=data if isinstance(data,bytes) else encoded(data)
    if p.exists():assert p.read_bytes()==payload, 'Immutable evidence differs: '+str(p)
    else:p.write_bytes(payload)
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--cycle',type=Path,required=True);parser.add_argument('--apply',action='store_true')
a=parser.parse_args();cycle=a.cycle.resolve();cycle.relative_to(ROOT/'localization/review')
draft=ROOT/'localization/ru/text.ru.draft.jsonl';decision=json.loads((cycle/'adjudication.json').read_text())
manifest_path=cycle/'manifest.json'
if not a.apply:
    assert not manifest_path.exists(), 'Prepared cycle must not be overwritten'
    assert sha(draft)==decision['candidateBeforeSha256']
    baseline=draft.read_bytes();rows=[json.loads(x) for x in baseline.decode().splitlines()]
    selected=[dict(r) for r in rows];by_uid={r['uid']:r for r in selected};changes=decision['changes']
    assert len({c['id'] for c in changes})==len(changes)
    for change in changes:
        row=by_uid[change['uid']];assert row['id']==change['id'] and row['target']==change['before']
        assert sum(r['id']==change['id'] for r in rows)==1, 'Repeated key needs an explicit occurrence contract'
        row['target']=change['after']
    spec=importlib.util.spec_from_file_location('validator',ROOT/'scripts/validate-localization-assets.py');v=importlib.util.module_from_spec(spec);spec.loader.exec_module(v)
    v.validate_candidate(source_rows(ROOT/'localization/assets'),selected,preserved_sources(ROOT/'localization/assets'))
    payload=''.join(json.dumps(r,ensure_ascii=False)+'\n' for r in selected).encode()
    put(cycle/'baseline-draft.jsonl',baseline);put(cycle/'selected-draft.jsonl',payload)
    plan=[];all_authored={}
    for p in sorted((ROOT/'localization/ru/batches').glob('*.targets.json')):all_authored[str(p.relative_to(ROOT))]=sha(p)
    for filename in sorted({c['owningAuthoredFile'] for c in changes}):
        p=ROOT/filename;before=json.loads(p.read_text());after=dict(before)
        for c in changes:
            if c['owningAuthoredFile']==filename:assert after[c['id']]==c['before'];after[c['id']]=c['after']
        snapshot=cycle/('authored-before-'+p.name);put(snapshot,p.read_bytes())
        plan.append({'path':filename,'beforeSha256':sha(p),'afterSha256':hashlib.sha256(encoded(after)).hexdigest(),'afterPayload':after})
    previous=ROOT/decision['previousClosure'];pm=json.loads((previous/'manifest.json').read_text())
    prior=(previous/'closure-ids.txt').read_bytes();assert sha(previous/'closure-ids.txt')==pm['artifacts']['closure-ids.txt']['sha256']
    ids=set(prior.decode().splitlines());selectors=decision['closureSelectors'];changed_sources={by_uid[c['uid']]['source'] for c in changes}
    additions=set()
    for row in selected:
        if row['id'].startswith(tuple(selectors['prefixes'])) or any(re.search(pattern,row['id']) for pattern in selectors['regex']) or selectors['exactSourceRepetitions'] and row['source'] in changed_sources:additions.add(row['uid'])
    closure=ids|additions;assert closure<=set(by_uid)
    put(cycle/'closure-ids.txt',''.join(r['uid']+'\n' for r in rows if r['uid'] in closure).encode())
    put(cycle/'added-ids.txt',''.join(r['uid']+'\n' for r in rows if r['uid'] in closure-ids).encode())
    put(cycle/'changed-ids.txt',''.join(c['uid']+'\n' for c in changes).encode())
    put(cycle/'review-rows.jsonl',''.join(json.dumps(r,ensure_ascii=False)+'\n' for r in selected if r['uid'] in closure).encode())
    dependencies=decision['contextEvidence']+[decision['previousApplication'],str((previous/'manifest.json').relative_to(ROOT)),str((previous/'closure-ids.txt').relative_to(ROOT)),'source/glossary-ru.json','source/glossary.draft.json','localization/review/mandatory-regressions.json','scripts/apply-ru-delta.py']
    inputs={name:sha(ROOT/name) for name in dependencies}
    inputs.update({name:sha(ROOT/name) for name in ['localization/assets/text/source.en.jsonl','localization/assets/text/extensions/ui-source.en.jsonl','localization/assets/text/extensions/code-source.en.jsonl']})
    m={'kind':'bounded-author-adjudicated-correction-cycle','candidateBeforeSha256':sha(draft),'candidateAfterSha256':hashlib.sha256(payload).hexdigest(),'adjudicationSha256':sha(cycle/'adjudication.json'),'changedOccurrences':len(changes),'closureOccurrences':len(closure),'addedClosureOccurrences':len(closure-ids),'removedClosureOccurrences':0,'previousClosureRetained':True,'plan':plan,'allAuthoredBefore':all_authored,'inputSha256':inputs,'artifacts':{n:sha(cycle/n) for n in ['baseline-draft.jsonl','selected-draft.jsonl','closure-ids.txt','added-ids.txt','changed-ids.txt','review-rows.jsonl']},'preflight':decision.get('preflightDescription','All canonical source occurrences validated; source/protected fields exact. Warning has no format arguments or gender-dependent runtime branch.'),'independentReview':decision.get('independentReviewStatus','unavailable; complete carried closure remains unreviewed independently'),'transactionBoundary':'One atomic authored file replacement per plan; derived multi-output assembler is not a transaction. Exact after-state supports continuation.'}
    put(manifest_path,m);print(json.dumps({k:m[k] for k in ['candidateAfterSha256','changedOccurrences','closureOccurrences','addedClosureOccurrences']}));raise SystemExit(0)
m=json.loads(manifest_path.read_text());assert sha(cycle/'adjudication.json')==m['adjudicationSha256']
for name,digest in m['inputSha256'].items():assert sha(ROOT/name)==digest,name
for name,digest in m['artifacts'].items():assert sha(cycle/name)==digest,name
plan={x['path']:x for x in m['plan']}
for name,digest in m['allAuthoredBefore'].items():assert sha(ROOT/name) in ([plan[name]['beforeSha256'],plan[name]['afterSha256']] if name in plan else [digest]),name
for name,item in plan.items():
    p=ROOT/name
    if sha(p)==item['afterSha256']:continue
    temporary=p.with_name(p.name+'.delta.tmp');assert not temporary.exists()
    with temporary.open('xb') as f:f.write(encoded(item['afterPayload']));f.flush();os.fsync(f.fileno())
    os.replace(temporary,p);assert sha(p)==item['afterSha256']
subprocess.run([sys.executable,str(ROOT/'scripts/assemble-ru-draft.py')],check=True)
assert sha(draft)==m['candidateAfterSha256']==sha(cycle/'selected-draft.jsonl')
receipt={'kind':'authored-bounded-delta-applied-derived-draft-exact','changedOccurrences':m['changedOccurrences'],'changedAuthoredFiles':len(plan),'derivedDraftSha256':sha(draft),'candidateSha256':sha(draft),'applicationPlanSha256':sha(manifest_path),'semanticAcceptance':decision.get('applicationAcceptance','Author adjudication complete; independent dependency review unavailable; runtime warning layout pending')}
put(cycle/'application-receipt.json',receipt)
subprocess.run([sys.executable,str(ROOT/'scripts/assemble-ru-draft.py')],check=True)
assert sha(draft)==m['candidateAfterSha256']
print('Bounded authored delta and derived postcondition exact; immutable closure retained; no game files changed.')
