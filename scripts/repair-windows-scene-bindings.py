#!/usr/bin/env python3
"""Rebuild only native scene patches after reference mapping changes."""
import argparse,hashlib,importlib.util,json,shutil,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def load(name,p):
 s=importlib.util.spec_from_file_location(name,p);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
b=load('win_payload_builder',ROOT/'scripts/build-windows-payload.py')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser(description=__doc__)
 for n in ['run','mac-payload','source','output']:p.add_argument('--'+n,type=Path,required=True)
 a=p.parse_args();source=a.run.resolve()/'ModPayload';mac=a.mac_payload.resolve();out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists();out.mkdir(parents=True);payload=out/'ModPayload';payload.mkdir();work=out/'build';work.mkdir()
 catalog=json.loads((source/'catalog.json').read_text())
 for name,digest in catalog['files'].items():assert sha(source/name)==digest
 mc=json.loads((mac/'catalog.json').read_text());assert [l['siteLocale'] for l in mc['languages']]==[l['siteLocale'] for l in catalog['languages']]
 repairs={};reports=[];required=set()
 for language in catalog['languages']:
  manifest=json.loads((source/language['manifest']).read_text());mm=json.loads((mac/language['manifest']).read_text())
  for entry in manifest['entries']:
   if entry['path'].split('/')[-1].startswith('level'):
    name=entry['path'].split('/')[-1];me=next(e for e in mm['entries'] if e['path'].endswith('/'+name))
    if name not in repairs:
     original=Path('/Applications/This Is the Police.app/Contents/Resources/Data')/name;restored=work/('mac-'+name);native=work/name
     assert sha(mac/me['payload'])==me['patchSha256'];subprocess.run(['/usr/bin/bspatch',str(original),str(restored),str(mac/me['payload'])],check=True);assert sha(restored)==me['outputSha256']
     win=a.source/'Police_Data'/name;assert sha(win)==entry['sourceSha256'];report=b.asset.adapt(original,restored,win,native);reports.append(report)
     digest=sha(native);blob=payload/'blobs'/(digest+'.zip');blob.parent.mkdir(exist_ok=True);value=b.patch(win,native,blob,True);value['path']=entry['path'];repairs[name]=(me['outputSha256'],value)
    assert me['outputSha256']==repairs[name][0],'Locale-specific scene requires separate adaptation'
    entry.clear();entry.update(repairs[name][1])
   required.add(entry['payload'])
   if entry.get('base'):required.add(entry['base']['payload'])
  target=payload/language['manifest'];target.parent.mkdir(exist_ok=True);target.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
 for name in required:
  dst=payload/name
  if not dst.exists():dst.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source/name,dst)
 shutil.copytree(source/'LICENSES',payload/'LICENSES')
 catalog['files']={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file()};(payload/'catalog.json').write_text(json.dumps(catalog,ensure_ascii=False,indent=2)+'\n')
 (out/'payload-receipt.json').write_text(json.dumps(dict(parentReceiptSha256=sha(a.run/'payload-receipt.json'),catalogSha256=sha(payload/'catalog.json'),sceneRepairs=reports,unchangedResourceAndRuntimeOutputs=True,payloadBytes=sum(f.stat().st_size for f in payload.rglob('*') if f.is_file())),indent=2)+'\n')
 print(json.dumps({'scenes':len(reports),'retargeted':sum(sum(r['macTextComponent']!=r['windowsTextComponent'] for r in report['retargetedTextReferences']) for report in reports)}))
if __name__=='__main__':main()
