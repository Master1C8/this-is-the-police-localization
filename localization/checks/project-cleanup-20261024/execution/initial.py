import os,json,hashlib,stat,shutil,subprocess,time
from pathlib import Path
ROOT=Path('/Users/antonkrutov/Desktop/This is police').resolve()
REPORT=ROOT/'localization/checks/project-cleanup-20261024'
REPORT.mkdir(exist_ok=True)
FINAL=[Path('dist/1.0.2/windows'),Path('dist/1.0.1/macos-single-language')]
SOURCE_EXT={'.py','.cs','.swift','.c','.cpp','.h','.hpp','.m','.mm','.ps1','.sh','.bat','.cmd','.js','.ts','.tsx','.jsx','.rpy','.lua','.ink','.json','.jsonl','.tsv','.csv','.po','.pot','.md','.txt','.yaml','.yml','.toml','.ini','.cfg','.strings','.resx','.lock','.log'}
MEDIA_EXT={'.png','.jpg','.jpeg','.webp'}
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
 return h.hexdigest()
def entries(p):
 out=[]
 def row(f):
  s=f.lstat();return [str(f.relative_to(p)) if f!=p else '.',s.st_mode,s.st_ino,s.st_size,s.st_mtime_ns,os.readlink(f) if f.is_symlink() else None]
 out.append(row(p))
 if p.is_dir() and not p.is_symlink():
  for base,ds,fs in os.walk(p,followlinks=False):
   for n in ds+fs:out.append(row(Path(base)/n))
 return sorted(out,key=lambda r:r[0])
def snapshot(p):
 rows=entries(p)
 return {'statInventorySha256':hashlib.sha256(json.dumps(rows,separators=(',',':')).encode()).hexdigest(),'entries':len(rows),'logicalFileBytes':sum(r[3] for r in rows if stat.S_ISREG(r[1]))}
def selected_paths():
 selected=[]
 for parent in ['localization/candidates','localization/probes']:
  for base,ds,fs in os.walk(ROOT/parent):
   for d in list(ds):
    if not d.endswith('.app'):continue
    p=Path(base)/d;ds.remove(d)
    if (p/'Contents/Resources/Data/resources.assets').is_file() and (p/'Contents/Resources/Data/Managed/Assembly-CSharp.dll').is_file():role='Unity test game copy'
    elif (p/'Contents/Resources/ModPayload/catalog.json').is_file() and (p/'Contents/MacOS/Police Translation Installer').is_file():role='Extracted installer test copy'
    else:raise RuntimeError('Unverified app '+str(p))
    selected.append((p,role))
 for p in (ROOT/'.tooling').iterdir():selected.append((p,'Disposable task tooling, build or fixture; source/metadata retained separately'))
 p=ROOT/'localization/candidates/windows-installer-20261023-01/build'
 assert (p/'he/resources.assets').is_file() and (p/'he/Assembly-CSharp.dll').is_file()
 selected.append((p,'Generated Windows/Mac binary conversion intermediates; source/metadata retained separately'))
 # Keep every translation asset export and its manifests, as well as both final packages.
 for p in (ROOT/'dist').iterdir():
  if p.name in ['1.0.0'] or p.suffix=='.app' or (p.suffix=='.zip' and ('Installer' in p.name or p.name=='This Is the Police Languages.zip')) or p.name=='This Is the Police Languages.sha256':selected.append((p,'Obsolete installer build'))
 for p in (ROOT/'dist/1.0.1').iterdir():
  if p.name!='macos-single-language':selected.append((p,'Superseded installer build'))
 return selected

def protected_inventory(selected):
 result={}
 prefixes=[str(p.relative_to(ROOT)) for p,_ in selected]
 for base,ds,fs in os.walk(ROOT,followlinks=False):
  rel=Path(base).relative_to(ROOT)
  ds[:]=[d for d in ds if str(rel/d) not in prefixes and str(rel/d) not in ('.git','localization/checks/project-cleanup-20261024')]
  for n in fs:
   f=Path(base)/n;r=str(f.relative_to(ROOT))
   if r in prefixes:continue
   s=f.lstat();result[r]=[s.st_mode,s.st_ino,s.st_size,s.st_mtime_ns,os.readlink(f) if f.is_symlink() else None]
 return result

def plan():
 assert subprocess.check_output(['git','status','--porcelain'],cwd=ROOT,text=True)==''
 selected=selected_paths(); roots=[p for p,_ in selected]
 for p in roots:
  assert not p.is_symlink() and p.resolve().is_relative_to(ROOT)
  assert not any(p==ROOT/f or p in (ROOT/f).parents or ROOT/f in p.parents for f in FINAL)
  assert not any(p!=q and q in p.parents for q in roots)
 protected=protected_inventory(selected)
 final={str(f.relative_to(ROOT)):sha(f) for parent in FINAL for f in (ROOT/parent).rglob('*') if f.is_file()}
 rows=[];preserved=[]
 for p,role in selected:
  row={'path':str(p.relative_to(ROOT)),'role':role,**snapshot(p)};rows.append(row)
  for base,ds,fs in os.walk(p,followlinks=False) if p.is_dir() else []:
   # Installed dependency source is reproducible third-party tooling, not project source.
   ds[:]=[d for d in ds if d not in ('site-packages','__pycache__')]
   for n in fs:
    f=Path(base)/n
    if f.is_symlink():continue
    if f.suffix.lower() in SOURCE_EXT or (p.is_relative_to(ROOT/'.tooling') and f.suffix.lower() in MEDIA_EXT):
     dest=REPORT/'preserved'/f.relative_to(ROOT);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(f,dest)
     h=sha(f);assert sha(dest)==h;preserved.append({'path':str(f.relative_to(ROOT)),'retainedAt':str(dest.relative_to(ROOT)),'sha256':h,'bytes':f.stat().st_size})
  if p.is_file() and p.suffix.lower() in SOURCE_EXT:
   dest=REPORT/'preserved'/p.relative_to(ROOT);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest);preserved.append({'path':str(p.relative_to(ROOT)),'retainedAt':str(dest.relative_to(ROOT)),'sha256':sha(p),'bytes':p.stat().st_size})
 data={'schemaVersion':1,'root':str(ROOT),'authorizedScope':'Remove temporary builds and test game copies; preserve source, translations and final installers','selection':rows,'preserved':preserved,'finalFileSha256':final,'protectedFileStatInventory':protected,'beforeDuKiB':int(subprocess.check_output(['du','-sk',str(ROOT)],text=True).split()[0])}
 (REPORT/'plan.json').write_text(json.dumps(data,indent=2)+'\n')
 print(json.dumps({'selectedPaths':len(rows),'roles':{r:sum(x['role']==r for x in rows) for r in set(x['role'] for x in rows)},'preservedSourceMetadataFiles':len(preserved),'preservedBytes':sum(x['bytes'] for x in preserved),'protectedFiles':len(protected),'protectedFinalFiles':len(final),'selectedLogicalGiB':sum(x['logicalFileBytes'] for x in rows)/1024**3},indent=2))

def apply():
 data=json.loads((REPORT/'plan.json').read_text()); selected=[(ROOT/r['path'],r['role']) for r in data['selection']]
 # Reconcile live access before deletion. Do not terminate any process.
 proc=subprocess.run(['lsof','-nP','-Fpn'],text=True,capture_output=True)
 active=[];pid=None
 for line in proc.stdout.splitlines():
  if line.startswith('p'):pid=line[1:]
  if line.startswith('n'):
   path=line[1:]
   if any(path==str(p) or path.startswith(str(p)+'/') for p,_ in selected):active.append({'pid':pid,'path':path})
 assert not active, 'Live file access to selected paths: '+json.dumps(active[:10])
 assert protected_inventory(selected)==data['protectedFileStatInventory'],'Protected tree changed after plan'
 for name,h in data['finalFileSha256'].items():assert sha(ROOT/name)==h,name
 for saved in data['preserved']:assert sha(ROOT/saved['retainedAt'])==saved['sha256']
 # Recheck every descendant identity, size and mtime at the exact selected path.
 for row in data['selection']:
  p=ROOT/row['path'];assert not p.is_symlink() and p.resolve().is_relative_to(ROOT)
  assert snapshot(p)=={k:row[k] for k in ('statInventorySha256','entries','logicalFileBytes')},row['path']
 done=[]
 for row in data['selection']:
  p=ROOT/row['path']
  # A final per-root check catches a late writer; never broaden the selection.
  assert snapshot(p)['statInventorySha256']==row['statInventorySha256'],row['path']
  if p.is_dir():shutil.rmtree(p)
  else:p.unlink()
  done.append(row['path'])
  if len(done)%30==0:print('Removed',len(done),'of',len(data['selection']),'verified roots',flush=True)
 for name,h in data['finalFileSha256'].items():assert sha(ROOT/name)==h,name
 assert protected_inventory(selected)==data['protectedFileStatInventory'],'Unexpected protected-file change'
 assert all(not (ROOT/p).exists() for p in done)
 after=int(subprocess.check_output(['du','-sk',str(ROOT)],text=True).split()[0])
 result={'status':'passed','deletedRoots':done,'beforeDuKiB':data['beforeDuKiB'],'afterDuKiB':after,'projectSizeReductionGiB':(data['beforeDuKiB']-after)/1024**2,'protectedFilesUnchanged':len(data['protectedFileStatInventory']),'finalFilesSha256Unchanged':len(data['finalFileSha256']),'preservedSourceMetadataFiles':len(data['preserved']),'note':'du reduction is project allocation accounting; APFS shared blocks/snapshots may affect actual free disk space.'}
 (REPORT/'result.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='deletedRoots'},indent=2))

if __name__=='__main__':
 import sys
 {'plan':plan,'apply':apply}[sys.argv[1]]()
