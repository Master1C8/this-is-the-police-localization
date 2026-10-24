from pathlib import Path
import json,hashlib,collections
R=Path('/Users/antonkrutov/Desktop/This is police')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
gs=json.loads((R/'localization/checks/duplicate-cleanup-20261024/duplicate-evidence.json').read_text())
refs=[R/'README.md',R/'localization/checkpoint.json',R/'localization/runtime-locales.json']+[p for b in ['scripts','installer'] for p in (R/b).rglob('*') if p.is_file() and p.suffix in {'.py','.cs','.swift','.ps1','.sh','.c','.json'}]
texts=[p.read_text(errors='replace') for p in refs]
selected={};blocked=[]
for g in gs:
 keepers=[p for p in g['paths'] if not p.startswith('localization/candidates/') and (R/p).is_file()]
 if not keepers:continue
 for name in g['paths']:
  p=R/name
  if not name.startswith('localization/candidates/') or '/ModPayload/' in name or not p.is_file() or p.suffix not in {'.png','.tsv','.dll','.bsdiff','.zip','.vnrzip'}:continue
  lane='/'.join(name.split('/')[:3])
  if any(name in t or lane in t for t in texts):blocked.append(name);continue
  if sha(p)!=g['sha256']:continue
  kept=next((k for k in keepers if sha(R/k)==g['sha256']),None)
  if kept:selected[name]={'kind':'duplicate generated artifact','keeper':kept,'sha256':g['sha256']}
# Old payload build translations: inspect every record against accepted source inventory.
finals=json.loads((R/'localization/checks/translation-history-cleanup-20261024/final-translations.json').read_text());finalrows={}
for loc,r in finals.items():
 assert sha(R/r['path'])==r['sha256']
 finalrows[loc]={v['uid']:v for l in (R/r['path']).read_text().splitlines() if (v:=json.loads(l))}
old=[]
for p in (R/'localization/candidates').glob('*/build/*/candidate.jsonl'):
 loc=p.parent.name
 if loc not in finalrows:continue
 name=str(p.relative_to(R))
 if any(name in t for t in texts):continue
 rows=[json.loads(l) for l in p.read_text().splitlines()]
 if len(rows)!=10297 or len({r['uid'] for r in rows})!=10297:continue
 if not all({k:v for k,v in row.items() if k!='target'}=={k:v for k,v in finalrows[loc].get(row['uid'],{}).items() if k!='target'} for row in rows):continue
 old.append(name);selected[name]={'kind':'obsolete build translation','keeper':finals[loc]['path'],'sha256':sha(p)}
byinode=collections.defaultdict(list);c=collections.defaultdict(lambda:{'files':0,'allocatedBytes':0})
for name,x in selected.items():
 s=(R/name).stat();byinode[(s.st_dev,s.st_ino)].append((s,x['kind']));c[x['kind']]['files']+=1
for ss in byinode.values():
 if len(ss)==ss[0][0].st_nlink:c[ss[0][1]]['allocatedBytes']+=ss[0][0].st_blocks*512
out={'categories':dict(c),'selected':selected,'blockedReferencePaths':blocked,'scope':'Read-only candidates; exact revalidation and open-file checks required before deletion.'}
Path('/tmp/police-extra-safe-audit.json').write_text(json.dumps(out,indent=2))
print(json.dumps(c,indent=2));print('reference-protected candidates',len(blocked));print('old translation paths',old)
