from pathlib import Path
import json,re,collections,hashlib
R=Path('/Users/antonkrutov/Desktop/This is police')
scopes=['localization/multilingual/locales/','localization/multilingual/finalization/locales/']
allfiles={str(p.relative_to(R)):p for b in scopes for p in (R/b).rglob('*') if p.is_file()}
finals=json.loads((R/'localization/checks/translation-history-cleanup-20261024/final-translations.json').read_text());state=json.loads((R/'localization/multilingual/finalization/state.json').read_text())
seeds=set();reasons={};keep=set();queue=[];scheduled=set()
def add(p,reason):
 try:n=str(p.resolve().relative_to(R))
 except ValueError:return
 if not p.is_file() or n in scheduled:return
 keep.add(n);scheduled.add(n);queue.append(p);reasons[n]=reason
for loc,v in finals.items():
 p=R/v['path'];assert hashlib.sha256(p.read_bytes()).hexdigest()==v['sha256'];add(p,'accepted final translation')
for loc,t in state['tasks'].items():
 add(Path(t['editorialReview']),'current final independent review')
 add(R/'localization/multilingual/finalization/locales'/loc/'independent-input.json','current review handoff required by builder')
 for filename in ['semantic-report.json','semantic-coverage.json','independent-review.json','adjudication.json','regression-report.json','closure-spec.json','closure-ids.txt']:
  add(R/'localization/multilingual/finalization/locales'/loc/filename,'supporting final editorial report')
for n,p in allfiles.items():
 if p.suffix in {'.py','.cs','.swift','.c','.h','.ps1','.sh','.md','.svg','.ttf','.otf'} or re.search(r'(source|glossary|decisions|polic|recipe|schema|manifest)',p.name,re.I):
  # Source and instructions stay intact; obsolete helpers are not replayed.
  keep.add(n);reasons[n]='preserved authored source, glossary, policy or instructions'
# References from maintained packaging recipes and delivery guide are roots.
for p in [R/'README.md',R/'localization/runtime-locales.json',*list((R/'scripts').glob('build*.py'))]:add(p,'maintained delivery input')
missing=set()
def path_candidate(s,parent,reason):
 if not isinstance(s,str) or len(s)>2000 or '\n' in s:return
 ss=s.strip().rstrip('.,;:')
 if ss.startswith(str(R)+'/'):ps=[Path(ss)]
 elif ss.startswith(('localization/','source/','scripts/','installer/')):ps=[R/ss]
 elif not ss.startswith('/') and re.search(r'\.(jsonl?|txt|py|md|png|jpg|tsv|csv)$',ss):ps=[parent/ss]
 else:return
 for p in ps:
  if p.is_file():add(p,reason)
  elif not p.exists() and str(p).startswith(str(R)+'/'):missing.add(str(p.relative_to(R)))
def walk(obj,parent,reason):
 if isinstance(obj,dict):
  for k,v in obj.items():path_candidate(k,parent,reason);walk(v,parent,reason)
 elif isinstance(obj,list):
  for v in obj:walk(v,parent,reason)
 elif isinstance(obj,str):
  path_candidate(obj,parent,reason)
  for s in re.findall(r'localization/[A-Za-z0-9_./-]+',obj):path_candidate(s,parent,reason)
while queue:
 p=queue.pop();n=str(p.resolve().relative_to(R))
 if p.suffix not in {'.json','.md','.txt','.py'}:continue
 try:text=p.read_text()
 except UnicodeError:continue
 if p.suffix=='.json':
  try:walk(json.loads(text),p.parent,'dependency of '+n)
  except json.JSONDecodeError:pass
 else:
  for s in re.findall(r'localization/[A-Za-z0-9_./-]+',text):path_candidate(s,p.parent,'dependency of '+n)
  if p.suffix=='.py':
   for s in re.findall(r"['\"]([^'\"\n]{1,500})['\"]",text):path_candidate(s,p.parent,'dependency of '+n)
selected={n:p for n,p in allfiles.items() if n not in keep and p.suffix in {'.json','.jsonl','.txt','.png','.jpg','.jpeg','.tsv','.csv','.log'}}
report=collections.defaultdict(lambda:{'files':0,'bytes':0})
for n,p in selected.items():k='/'.join(n.split('/')[:3]);report[k]['files']+=1;report[k]['bytes']+=p.stat().st_size
out={'roots':scopes,'selected':list(selected),'keptReasons':reasons,'existingLinkedFiles':sorted(keep),'preexistingMissingReferences':sorted(missing),'summary':dict(report)}
Path('/tmp/police-editorial-selection.json').write_text(json.dumps(out,indent=2))
print(json.dumps(report,indent=2));print('kept in scope',len(set(allfiles)&keep),'MiB',sum(p.stat().st_size for n,p in allfiles.items() if n in keep)/1048576);print('selected MiB',sum(p.stat().st_size for p in selected.values())/1048576);print('preexisting missing refs',len(missing))
print('selected largest',sorted([(p.stat().st_size,n) for n,p in selected.items()],reverse=True)[:5])
