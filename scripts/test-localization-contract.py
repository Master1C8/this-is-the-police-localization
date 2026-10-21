#!/usr/bin/env python3
"""Actual-corpus positive/negative controls for the structural target contract."""
import copy,importlib.util,json
from pathlib import Path
R=Path(__file__).resolve().parents[1]
s=importlib.util.spec_from_file_location('validator',R/'scripts/validate-localization-assets.py');m=importlib.util.module_from_spec(s);s.loader.exec_module(m)
rows=m.source_rows(R/'localization/assets');base=[dict(r,target=r['source']) for r in rows]
preserve=m.preserved_sources(R/'localization/assets')
m.validate_candidate(rows,base,preserve);results=[{'case':'complete-combined-source-positive-control','status':'passed','occurrences':len(rows),'boundary':'all active source tables structural validation only; English identity is not translated content'}]
def negative(name,index,change,reason):
 candidate=copy.deepcopy(base);change(candidate[index])
 try:m.validate_candidate(rows,candidate,preserve)
 except ValueError as e:
  assert reason in str(e),(name,str(e));results.append({'case':name,'status':'passed','rejection':str(e),'boundary':'target table structural validator'})
 else:raise AssertionError('Accepted invalid candidate: '+name)
negative('altered-lookup-key',0,lambda r:r.update(id=r['id']+'-changed'),'Candidate changed id')
i=next(i for i,r in enumerate(rows) if '<RandomSurname>' in r['source'])
negative('altered-runtime-name-token',i,lambda r:r.update(target=r['source'].replace('<RandomSurname>','<RenamedToken>')),'Protected token mismatch')
i=next(i for i,r in enumerate(rows) if r['id'].startswith('SCENE') and ':' in r['source'] and not r['protectedTokens'])
negative('lost-speaker-separator',i,lambda r:r.update(target=r['source'].replace(':','')),'Lost story speaker separator')
seen={};i=None
for n,r in enumerate(rows):
 if r['id'] in seen and not r['protectedTokens']:i=n;break
 seen[r['id']]=n
assert i is not None
negative('inconsistent-last-wins-duplicate',i,lambda r:r.update(target=r['source']+' changed'),'Conflicting translations')
i=next(i for i,r in enumerate(rows) if r['source'])
negative('empty-target-fallback',i,lambda r:r.update(target=''),'Empty target triggers English fallback')
i=next(i for i,r in enumerate(rows) if r.get('binding',{}).get('kind')=='serialized-logical-text')
negative('changed-extra-ui-binding',i,lambda r:r['binding'].update(pathId=r['binding']['pathId']+1),'Candidate changed binding')
i=next(i for i,r in enumerate(rows) if r.get('binding',{}).get('kind')=='prefix-concat-display' and '{0}' in r['source'])
negative('lost-code-runtime-value',i,lambda r:r.update(target=r['source'].replace('{0}','')),'Protected token mismatch')
i=next(i for i,r in enumerate(rows) if r['uid'] in preserve)
negative('changed-owner-excluded-opening-credit',i,lambda r:r.update(target=r['source']+' changed'),'Owner-excluded source changed')
p=R/'localization/checks/contract-tests.json';p.write_text(json.dumps(results,indent=2)+'\n');print(json.dumps({'passed':len(results),'semanticReview':'not-run','runtime':'not-run'}))
