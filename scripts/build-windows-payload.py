#!/usr/bin/env python3
"""Adapt the frozen macOS delivery to pinned native Windows files; never author text."""
import argparse,hashlib,importlib.util,json,shutil,struct,subprocess,sys,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'scripts'))
import UnityPy
import unity_legacy_metadata

def module(name,path):
 s=importlib.util.spec_from_file_location(name,path);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
asset=module('win_assets',ROOT/'scripts/windows-asset-adapter.py')
patcher=module('win_spans',ROOT/'scripts/build-ru-binary-payload.py')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,ensure_ascii=False,indent=2)+'\n')
def patch(src,target,out,serialized=False,split=False):
 old,new=src.read_bytes(),target.read_bytes()
 spans,_=patcher.serialized_spans(src,target,old,new,split) if serialized else ([('literal',0,len(new))],{})
 control=bytearray();literals=bytearray()
 for kind,offset,length in spans:
  control.extend(struct.pack('<Bqq',0 if kind=='copy' else 1,offset,length))
  if kind=='literal':literals.extend(new[offset:offset+length])
 with zipfile.ZipFile(out,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:z.writestr('control',control);z.writestr('literal',literals)
 with zipfile.ZipFile(out) as z:
  c=z.read('control');e=z.read('literal');pos=0;rb=bytearray()
  for kind,off,size in struct.iter_unpack('<Bqq',c):
   if kind==0:rb.extend(old[off:off+size])
   else:rb.extend(e[pos:pos+size]);pos+=size
  assert pos==len(e) and rb==new,'Independent patch replay differs'
 return dict(payload='blobs/'+out.name,patchSha256=sha(out),sourceSha256=sha(src),outputSha256=sha(target),outputBytes=len(new),operation='patch')
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--source',type=Path,required=True);p.add_argument('--mac-payload',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
 source=a.source.resolve();mac=a.mac_payload.resolve();out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists();out.mkdir(parents=True)
 payload=out/'ModPayload';(payload/'blobs').mkdir(parents=True);work=out/'build';work.mkdir()
 catalog=json.loads((mac/'catalog.json').read_text());assert len(catalog['languages'])==24
 for name,digest in catalog['files'].items():assert sha(mac/name)==digest
 pin=json.loads((source/'receipt.json').read_text(encoding='utf-8-sig'))
 for f in pin['files']:assert sha(source/f['path'].replace('\\','/'))==f['sha256']
 shutil.copytree(mac/'LICENSES',payload/'LICENSES')
 macroot=Path('/Applications/This Is the Police.app/Contents/Resources/Data');winroot=source/'Police_Data'
 baseline=None;cache={};languages=[];records=[]
 dotnet='/opt/homebrew/opt/dotnet@8/bin/dotnet';adapter=ROOT/'scripts/windows-runtime-adapter/bin/Debug/net8.0/WindowsRuntimeAdapter.dll'
 for index,language in enumerate(catalog['languages'],1):
  loc=language['siteLocale'];lane=work/loc;lane.mkdir();manifest=json.loads((mac/language['manifest']).read_text());entries=[];evidence=[]
  for entry in manifest['entries']:
   name=entry['path'].removeprefix('Contents/Resources/Data/');src=winroot/name;original=macroot/name;restored=lane/('mac-'+Path(name).name);native=lane/Path(name).name
   if entry['operation']=='new-file':shutil.copyfile(mac/entry['payload'],native)
   else:
    base=original
    if entry.get('basePatch'):
     base=lane/(Path(name).name+'.base');subprocess.run(['/usr/bin/bspatch',str(original),str(base),str(mac/entry['basePatch'])],check=True);assert sha(base)==entry['baseOutputSha256']
    subprocess.run(['/usr/bin/bspatch',str(base),str(restored),str(mac/entry['payload'])],check=True);assert sha(restored)==entry['outputSha256']
    if name.endswith('.dll'):
     subprocess.run([dotnet,str(adapter),str(original),str(restored),str(src),str(native),sha(src)],check=True)
    else:asset.adapt(original,restored,src,native)
   if native.with_suffix(native.suffix+'.json').exists():evidence.append(json.loads(native.with_suffix(native.suffix+'.json').read_text()))
   digest=sha(native);key=(sha(src) if src.exists() else None,digest);base_entry=None
   if name=='resources.assets' and baseline:
    base_entry=baseline[1];patchsrc=baseline[0];key=(sha(patchsrc),digest)
   else:patchsrc=src
   if key not in cache:
    blob=payload/'blobs'/(digest+('.zip' if src.exists() else '.dll'))
    if src.exists():value=patch(patchsrc,native,blob,not name.endswith('.dll'),name=='resources.assets' and bool(baseline))
    else:shutil.copyfile(native,blob);value=dict(payload='blobs/'+blob.name,operation='new-file',outputSha256=digest,outputBytes=native.stat().st_size)
    cache[key]=value
   value=dict(cache[key]);value['path']='Police_Data/'+name
   if base_entry:value['base']=base_entry;value['sourceSha256']=sha(src)
   entries.append(value)
   if name=='resources.assets' and not baseline:
    baseline=(native,dict(value));baseline[1].pop('path');baseline[1]['path']='Police_Data/resources.assets'
  manifest.update(version='GOG Windows',entries=entries,sourceAppIdentity=dict(executableSha256=sha(source/'Police.exe'),globalGameManagersSha256=sha(winroot/'globalgamemanagers')))
  write(payload/language['manifest'],manifest);languages.append(language);records.append(dict(locale=loc,adapters=evidence))
  write(out/'progress.json',dict(completed=index,total=24));print(f'{index}/24 {loc}: Windows patches verified',flush=True)
 files={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file()}
 write(payload/'catalog.json',dict(schemaVersion=1,languages=languages,files=files))
 write(out/'payload-receipt.json',dict(catalogSha256=sha(payload/'catalog.json'),macCatalogSha256=sha(mac/'catalog.json'),windowsSource=pin,locales=records,payloadBytes=sum(f.stat().st_size for f in payload.rglob('*') if f.is_file()),status='static-verified-runtime-pending'))
if __name__=='__main__':main()
