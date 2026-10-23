import importlib.util,json,os,stat,shutil,subprocess
from pathlib import Path
spec=importlib.util.spec_from_file_location('cleanup','/tmp/police-project-cleanup.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
d=json.loads((m.REPORT/'plan.json').read_text());selected=[(m.ROOT/r['path'],r['role']) for r in d['selection']]
assert m.protected_inventory(selected)==d['protectedFileStatInventory']
for name,h in d['finalFileSha256'].items():assert m.sha(m.ROOT/name)==h
for saved in d['preserved']:assert m.sha(m.ROOT/saved['retainedAt'])==saved['sha256']
blocked=[m.ROOT/'.tooling/windows-probe/source',m.ROOT/'.tooling/windows-probe/source-v2']
remaining=[]
for row in d['selection']:
 p=m.ROOT/row['path']
 if not p.exists():continue
 if row['path']=='.tooling/windows-probe':
  for child in p.iterdir():
   if child not in blocked:remaining.append({'path':str(child.relative_to(m.ROOT)),**m.snapshot(child)})
 else:
  assert m.snapshot(p)=={k:row[k] for k in ('statInventorySha256','entries','logicalFileBytes')},row['path']
  remaining.append({'path':row['path'],**m.snapshot(p)})
proc=subprocess.run(['lsof','-nP','-Fpn'],text=True,capture_output=True)
for line in proc.stdout.splitlines():
 if line.startswith('n'):
  path=line[1:]
  assert not any(path==str(m.ROOT/r['path']) or path.startswith(str(m.ROOT/r['path'])+'/') for r in remaining),'Live access: '+path
(m.REPORT/'resume-plan.json').write_text(json.dumps({'selection':remaining,'blocked':[str(p.relative_to(m.ROOT)) for p in blocked],'reason':'Initial cleanup removed 166 complete roots, then met root-owned Windows fixture directories. sudo requires a password; the VM is stopped. No lifecycle changes performed.'},indent=2)+'\n')
for index,row in enumerate(remaining,1):
 p=m.ROOT/row['path'];assert not p.is_symlink() and p.resolve().is_relative_to(m.ROOT)
 assert m.snapshot(p)=={k:row[k] for k in ('statInventorySha256','entries','logicalFileBytes')},row['path']
 if p.is_dir():
  for base,ds,fs in os.walk(p,followlinks=False):
   folder=Path(base);s=folder.lstat()
   if not s.st_mode & stat.S_IWUSR:
    assert s.st_uid==os.getuid(),str(folder)
    folder.chmod(s.st_mode | stat.S_IWUSR | stat.S_IXUSR)
  shutil.rmtree(p)
 else:p.unlink()
 if index%20==0:print('Removed',index,'of',len(remaining),'remaining selected paths',flush=True)
for name,h in d['finalFileSha256'].items():assert m.sha(m.ROOT/name)==h,name
assert m.protected_inventory(selected)==d['protectedFileStatInventory'],'Protected file changed'
assert all(p.exists() and p.stat().st_uid==0 for p in blocked)
after=int(subprocess.check_output(['du','-sk',str(m.ROOT)],text=True).split()[0]);left=[]
for p in blocked:left.append({'path':str(p.relative_to(m.ROOT)),'ownerUid':p.stat().st_uid,'duKiB':int(subprocess.check_output(['du','-sk',str(p)],text=True).split()[0])})
result={'status':'partial: two root-owned Windows fixtures require administrator deletion','beforeDuKiB':d['beforeDuKiB'],'afterDuKiB':after,'projectSizeReductionGiB':(d['beforeDuKiB']-after)/1024**2,'completedOriginalRoots':sum(not (m.ROOT/r['path']).exists() for r in d['selection']),'protectedFilesUnchanged':len(d['protectedFileStatInventory']),'finalFilesSha256Unchanged':len(d['finalFileSha256']),'preservedSourceMetadataFiles':len(d['preserved']),'remainingBlocked':left,'scope':'Sources, translations, translation exports, review/runtime evidence and both final installer packages retained. No VM lifecycle change.','note':'du allocation accounting; APFS shared blocks/snapshots can affect actual free space.'}
(m.REPORT/'result.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
