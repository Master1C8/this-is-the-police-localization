#!/usr/bin/env python3
"""Retain unreviewed prior dependencies and add bounded current consumer components."""
import argparse
import hashlib
import json
import re
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--cycle',type=Path,required=True)
a=parser.parse_args();cycle=a.cycle.resolve();cycle.relative_to(ROOT/'localization/review');out=cycle/'closure-01';assert not out.exists()
decision=json.loads((cycle/'adjudication.json').read_text());plan=json.loads((cycle/'manifest.json').read_text());previous=ROOT/decision['previousClosure'];prior=json.loads((previous/'manifest.json').read_text())
rows=[json.loads(x) for x in (cycle/'selected-draft.jsonl').read_text().splitlines()];by_uid={r['uid']:r for r in rows}
assert sha(cycle/'selected-draft.jsonl')==plan['candidateAfterSha256']
names=['changed','owning-context','repetitions','concepts-referents','runtime-bindings','mandatory-regressions'];components={name:{} for name in names+['prior-corrections']}
previous_names=names+[name for name in ['unreviewed-prior-corrections','prior-corrections'] if (previous/(name+'.json')).exists()]
for name in previous_names:
 p=previous/(name+'.json');assert sha(p)==prior['artifacts'][name+'.json']['sha256']
 destination='prior-corrections' if name in ['changed','unreviewed-prior-corrections','prior-corrections'] else name
 for item in json.loads(p.read_text()):components[destination][item['uid']]=item['reasons']
for c in decision['changes']:components['changed'][c['uid']]=['current author-adjudicated correction']
selectors=decision['closureSelectors'];sources={by_uid[c['uid']]['source'] for c in decision['changes']}
for row in rows:
 uid=row['uid']
 if row['id'].startswith(tuple(selectors['prefixes'])):
  components['owning-context'][uid]=['complete current owning family']
  components['concepts-referents'][uid]=[decision.get('conceptReason','same variable employee and gender-specific message family')]
 if any(re.search(pattern,row['id']) for pattern in selectors['regex']):components['runtime-bindings'][uid]=[decision.get('bindingReason','all siblings of the same common-warning consumer')]
 if selectors['exactSourceRepetitions'] and row['source'] in sources:components['repetitions'][uid]=['exact current changed-source repetition']
current=set().union(*(set(v) for v in components.values()));expected=set((cycle/'closure-ids.txt').read_text().splitlines());assert current==expected
old=set((previous/'closure-ids.txt').read_text().splitlines());assert old<=current
out.mkdir();artifacts={}
def put(name,payload):
 p=out/name;p.write_bytes(payload);artifacts[name]={'sha256':sha(p),'bytes':len(payload)}
for name,values in components.items():
 data=[{'uid':r['uid'],'id':r['id'],'reasons':values[r['uid']]} for r in rows if r['uid'] in values]
 put(name+'.json',(json.dumps(data,ensure_ascii=False,indent=2)+'\n').encode())
for name,ids in [('closure-ids.txt',current),('changed-ids.txt',set(components['changed'])),('added-ids.txt',current-old),('removed-ids.txt',old-current)]:put(name,''.join(r['uid']+'\n' for r in rows if r['uid'] in ids).encode())
put('review-rows.jsonl',''.join(json.dumps(dict(r,components=[k for k,v in components.items() if r['uid'] in v]),ensure_ascii=False)+'\n' for r in rows if r['uid'] in current).encode())
receipt={'kind':'bounded-delta-closure-with-prior-dependencies-retained','candidateSha256':sha(cycle/'selected-draft.jsonl'),'previousDirectory':str(previous.relative_to(ROOT)),'previousManifestSha256':sha(previous/'manifest.json'),'changedOccurrences':len(components['changed']),'closureOccurrences':len(current),'nonemptyClosureOccurrences':sum(bool(by_uid[u]['source']) for u in current),'componentCounts':{k:len(v) for k,v in components.items()},'addedOccurrences':len(current-old),'removedOccurrences':len(old-current),'artifacts':artifacts,'newline':'UTF-8 LF; nonempty lists end in LF','independentReview':decision.get('independentReviewStatus','pending; previous independent coverage must be reconciled explicitly'),'authorDeltaReview':str((cycle/'author-delta-review.json').relative_to(ROOT)),'contextComponents':plan['inputSha256'],'recipeSha256':sha(Path(__file__)),'semantics':'Generation adds no semantic-read credit. All carried component families retained, including prior corrections.','nextReview':decision.get('nextReview','Review current delta under the universal protocol; no new whole-closure read implied.')}
(out/'manifest.json').write_text(json.dumps(receipt,indent=2)+'\n');print(json.dumps({k:receipt[k] for k in ['changedOccurrences','closureOccurrences','nonemptyClosureOccurrences','addedOccurrences']}))
