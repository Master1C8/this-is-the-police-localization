import argparse, hashlib, json, os, shutil, stat, subprocess
from pathlib import Path
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
 return h.hexdigest()
def restore(ident,out):
 m=json.loads((HERE/'manifest.json').read_text());r=next(x for x in m['apps'] if x['id']==ident)
 base=ROOT/m['base'];out=Path(out).absolute()
 assert not out.exists(),'Refusing to overwrite an existing destination'
 assert not out.is_relative_to(base),'Destination must be outside the retained base'
 for f in m['baseFiles']:
  p=base/f['rel']
  if 'sha' in f:assert sha(p)==f['sha'],str(p)
  else:assert p.is_symlink() and os.readlink(p)==f['link']
 subprocess.run(['/bin/cp','-cR',str(base),str(out)],check=True)
 nodes=r['nodes']
 for here,ds,ns in os.walk(out,topdown=False,followlinks=False):
  for name in ns+ds:
   p=Path(here)/name;rel=str(p.relative_to(out))
   if rel not in nodes:
    if p.is_dir() and not p.is_symlink():p.rmdir()
    else:p.unlink()
 for rel,v in sorted(nodes.items(),key=lambda x:(x[0].count('/'),x[0])):
  p=out/rel
  if v['kind']=='dir':p.mkdir(exist_ok=True)
  elif v['kind']=='link':
   if p.is_symlink():p.unlink()
   elif p.exists():raise RuntimeError('Unexpected destination type '+str(p))
   p.symlink_to(v['target'])
  elif 'blob' in v:
   src=HERE/'blobs'/v['blob'];assert sha(src)==v['sha'];shutil.copy2(src,p)
  if v['kind']!='link':os.chmod(p,v['mode'])
 actual=set()
 for here,ds,ns in os.walk(out,followlinks=False):
  for name in ds+ns:actual.add(str((Path(here)/name).relative_to(out)))
 assert actual==set(nodes),'Restored path inventory differs'
 for rel,v in nodes.items():
  p=out/rel;s=p.lstat()
  assert stat.S_IMODE(s.st_mode)==v['mode'],str(p)
  if v['kind']=='file':assert p.is_file() and s.st_size==v['size'] and sha(p)==v['sha'],str(p)
  elif v['kind']=='link':assert p.is_symlink() and os.readlink(p)==v['target']
  else:assert p.is_dir() and not p.is_symlink()
 return {'id':ident,'verifiedNodes':len(nodes),'allFileHashesExact':True,'destination':str(out)}
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('id');p.add_argument('output');a=p.parse_args();print(json.dumps(restore(a.id,a.output)))
