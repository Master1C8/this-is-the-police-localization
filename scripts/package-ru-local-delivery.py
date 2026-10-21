#!/usr/bin/env python3
"""Promote the verified installer bytes under a stable local delivery name."""
import hashlib,json,subprocess,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
build_path=ROOT/'.tooling/installer-build-04/build-receipt.json'
build=json.loads(build_path.read_text());source=Path(build['app'])
check_path=ROOT/'localization/checks/ru-current-package-final-04.json'
check=json.loads(check_path.read_text())
assert check['status']=='passed' and sha(Path(build['archive']))==check['archiveSha256']
app=ROOT/'dist/This Is the Police RU Installer.app';archive=app.with_suffix('.zip')
receipt_path=ROOT/'dist/ru-local-delivery-manifest.json'
assert not app.exists() and not archive.exists() and not receipt_path.exists()
subprocess.run(['/bin/cp','-cR',str(source),str(app)],check=True)
original={str(p.relative_to(source)):sha(p) for p in source.rglob('*') if p.is_file()}
actual={str(p.relative_to(app)):sha(p) for p in app.rglob('*') if p.is_file()}
assert original==actual
assert not any('Probe' in p or 'QAAdapter' in p for p in actual)
subprocess.run(['/usr/bin/codesign','--verify','--deep','--strict',str(app)],check=True)
subprocess.run(['/usr/bin/ditto','-c','-k','--sequesterRsrc','--keepParent',str(app),str(archive)],check=True)
with zipfile.ZipFile(archive) as z:
 assert z.testzip() is None
 for path,digest in actual.items():assert hashlib.sha256(z.read(app.name+'/'+path)).hexdigest()==digest,path
 binary=z.getinfo(app.name+'/Contents/MacOS/Police Translation Installer')
 assert (binary.external_attr>>16)&0o111
receipt={'kind':'verified-local-russian-localization-installer-delivery','status':'local-package-verified-canonical-git-integration-pending','candidateSha256':check['candidateSha256'],'app':str(app),'archive':str(archive),'archiveSha256':sha(archive),'archiveBytes':archive.stat().st_size,'allInstallerFilesByteIdenticalToCandidate04':True,'zipAllFilesExact':True,'zipExecutableModeRetained':True,'strictAdHocSignatureVerified':True,'notarized':False,'supportedGame':'GOG macOS This Is the Police1.1.3.0 / Unity5.4.5f1','minimumMacOS':'14.0','architectures':['arm64','x86_64'],'originalSlotsPreserved':8,'customLocale':{'name':'RussianVNRevival','enum':1000,'label':'Русский (VN Revival)'},'excluded':['credits','raster artwork','SVG artwork'],'sourceBuildReceiptSha256':sha(build_path),'currentPackageCheckSha256':sha(check_path),'installerFileInventory':actual,'recipeSha256':sha(Path(__file__)),'canonicalIntegration':'No repository or configured Git author in canonical project. Owner identity/exception question pending; no identity invented and no repository publication.'}
receipt_path.write_text(json.dumps(receipt,indent=2,ensure_ascii=False)+'\n')
print(json.dumps({k:receipt[k] for k in ['status','app','archive','archiveBytes','archiveSha256']}))
