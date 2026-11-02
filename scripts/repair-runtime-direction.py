#!/usr/bin/env python3
"""Recompile RTL layout helpers with exact frozen resources; preserve other payload bytes."""
import argparse,hashlib,json,shutil,subprocess,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n')
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--source',type=Path,required=True);p.add_argument('--output',type=Path,required=True);p.add_argument('--reuse-helpers',type=Path,help='Verified output of this recipe; reuse only exact source and embedded resources');a=p.parse_args();src=a.source.resolve();out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists()
 catalog=json.loads((src/'catalog.json').read_text())
 for n,h in catalog['files'].items():assert sha(src/n)==h,n
 out.mkdir();payload=out/'ModPayload';shutil.copytree(src,payload);work=out/'build';work.mkdir();records=[]
 subprocess.run(['dotnet','build',str(ROOT/'scripts/runtime-resources/RuntimeResources.csproj'),'--nologo','-v:q'],check=True)
 for locale in ['ar','fa','he']:
  lang=next(l for l in catalog['languages'] if l['siteLocale']==locale);manifest=json.loads((src/lang['manifest']).read_text());entry=next(e for e in manifest['entries'] if e['path'].endswith('/VnrFontRuntime.dll'))
  folder=work/locale;folder.mkdir();old=folder/'old.dll';blob=src/entry['payload']
  if entry.get('compressed'):
   with zipfile.ZipFile(blob) as z:assert z.namelist()==['file'];old.write_bytes(z.read('file'))
  else:shutil.copyfile(blob,old)
  assert sha(old)==entry['outputSha256']
  resources=folder/'resources';subprocess.run(['dotnet',str(ROOT/'scripts/runtime-resources/bin/Debug/net8.0/RuntimeResources.dll'),str(old),str(resources)],check=True)
  frozen=ROOT/'localization/candidates/multilingual-editorial-ready-20261023-01/build'/('runtime-'+locale);evidence=json.loads((frozen/'font-runtime-evidence.json').read_text())
  resource_map=json.loads((resources/'resources.json').read_text())
  expected_names={arg.split(',',1)[1] for arg in evidence['compilerArgs'] if arg.startswith('-resource:')}
  assert set(resource_map)==expected_names,'Frozen embedded resource inventory differs'
  for name,digest in resource_map.items():
   basename='shaping-map.tsv' if name=='VNRevival.ShapingMap' else name[len('VNRevival.Fonts.'):];assert digest==evidence['frozenFiles'][basename],basename
  value=json.loads((ROOT/'localization/runtime-locales.json').read_text())['locales'][locale]['runtimeValue']
  (folder/'LocaleFontRuntime.cs').write_text((ROOT/'scripts/visual-qa/LocaleFontRuntime.cs').read_text().replace('LOCALE_ID',str(value)));shutil.copyfile(ROOT/'scripts/visual-qa/LocaleTextShaper.cs',folder/'LocaleTextShaper.cs')
  args=[arg for arg in evidence['compilerArgs'] if not arg.startswith(('-out:','-resource:')) and not arg.endswith('.cs')]
  target=folder/'VnrFontRuntime.dll';args+=['-out:'+str(target)]+['-resource:'+str(resources/('shaping-map.tsv' if n=='VNRevival.ShapingMap' else n[len('VNRevival.Fonts.'):]))+','+n for n in resource_map]+[str(folder/'LocaleFontRuntime.cs'),str(folder/'LocaleTextShaper.cs')]
  if a.reuse_helpers:
   reuse=a.reuse_helpers.resolve();reuse.relative_to(ROOT/'localization/candidates');prior=json.loads((reuse/'payload-receipt.json').read_text());record=next(r for r in prior['changedHelpers'] if r['locale']==locale);lane=reuse/'build'/locale
   assert record['embeddedResources']==resource_map
   for name in ['LocaleFontRuntime.cs','LocaleTextShaper.cs']:assert (lane/name).read_bytes()==(folder/name).read_bytes()
   assert sha(lane/'VnrFontRuntime.dll')==record['newHelperSha256'];shutil.copyfile(lane/'VnrFontRuntime.dll',target)
   args=['verified-helper-reuse',str(lane/'VnrFontRuntime.dll')]
  else:subprocess.run(args,check=True)
  newhash=sha(target);oldname=entry['payload'];newname='blobs/'+newhash+('.vnrzip' if entry.get('compressed') else '.dll');output=payload/newname
  if entry.get('compressed'):
   with zipfile.ZipFile(output,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:z.writestr('file',target.read_bytes())
   with zipfile.ZipFile(output) as z:assert z.read('file')==target.read_bytes()
   entry['payloadSha256']=sha(output)
  else:shutil.copyfile(target,output)
  entry.update(payload=newname,outputSha256=newhash,outputBytes=target.stat().st_size);write(payload/lang['manifest'],manifest)
  records.append(dict(locale=locale,oldHelperSha256=sha(old),newHelperSha256=newhash,embeddedResources=resource_map,compilerArgs=args))
 # Remove only the three superseded blobs from this new derived payload.
 required=set()
 for lang in catalog['languages']:
  for e in json.loads((payload/lang['manifest']).read_text())['entries']:
   required.add(e['payload'])
   if e.get('basePatch'):required.add(e['basePatch'])
   if e.get('base'):required.add(e['base']['payload'])
 for f in (payload/'blobs').iterdir():
  if str(f.relative_to(payload)) not in required:f.unlink()
 catalog['files']={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file() and f.name!='catalog.json'};write(payload/'catalog.json',catalog)
 write(out/'payload-receipt.json',dict(status='rtl-layout-repair-awaiting-runtime-verification',parentCatalogSha256=sha(src/'catalog.json'),catalogSha256=sha(payload/'catalog.json'),payloadBytes=sum(f.stat().st_size for f in payload.rglob('*') if f.is_file()),changedHelpers=records,unchangedTranslationsAndGamePatches=True,builderSha256=sha(Path(__file__))))
 print(json.dumps(dict(output=str(payload),catalogSha256=sha(payload/'catalog.json'))))
if __name__=='__main__':main()
