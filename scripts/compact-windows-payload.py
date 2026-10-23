#!/usr/bin/env python3
"""Compress native font helpers losslessly, preserving every installed output hash."""
import argparse,hashlib,json,shutil,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--run',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args();src=a.run.resolve();out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists();out.mkdir(parents=True);payload=out/'ModPayload';payload.mkdir()
 catalog=json.loads((src/'ModPayload/catalog.json').read_text());source=src/'ModPayload'
 for name,digest in catalog['files'].items():assert sha(source/name)==digest
 shutil.copytree(source/'LICENSES',payload/'LICENSES');cache={};required=set()
 for language in catalog['languages']:
  manifest=json.loads((source/language['manifest']).read_text())
  for entry in manifest['entries']:
   if entry['operation']=='new-file':
    raw=source/entry['payload'];assert sha(raw)==entry['outputSha256']
    name='blobs/'+entry['outputSha256']+'.vnrzip'
    if name not in cache:
     target=payload/name;target.parent.mkdir(parents=True,exist_ok=True)
     with zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:z.writestr('file',raw.read_bytes())
     with zipfile.ZipFile(target) as z:assert z.namelist()==['file'] and z.read('file')==raw.read_bytes()
     cache[name]=sha(target)
    entry.update(payload=name,compressed=True,payloadSha256=cache[name])
   else:required.add(entry['payload'])
   if entry.get('base'):required.add(entry['base']['payload'])
  target=payload/language['manifest'];target.parent.mkdir(parents=True,exist_ok=True);target.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
 for name in required:
  target=payload/name;target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source/name,target)
 catalog['files']={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file()};(payload/'catalog.json').write_text(json.dumps(catalog,ensure_ascii=False,indent=2)+'\n')
 size=sum(f.stat().st_size for f in payload.rglob('*') if f.is_file());assert size<99_000_000
 (out/'payload-receipt.json').write_text(json.dumps(dict(parentReceipt=str(src/'payload-receipt.json'),parentReceiptSha256=sha(src/'payload-receipt.json'),catalogSha256=sha(payload/'catalog.json'),payloadBytes=size,compressedHelpers=len(cache),allInstalledOutputHashesUnchanged=True,compressedHelpersReadback='byte-exact'),indent=2)+'\n');print(size)
if __name__=='__main__':main()
