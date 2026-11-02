#!/usr/bin/env python3
"""Exercise real installer transactions with small synthetic two-language game files."""
from pathlib import Path
import argparse
import bz2
import hashlib
import json
import subprocess

ROOT = Path(__file__).resolve().parents[1]
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p, x): p.parent.mkdir(parents=True, exist_ok=True); p.write_text(json.dumps(x, indent=2)+'\n')
def literal_patch(path, data):
    ctrl=bz2.compress((0).to_bytes(8,'little')+len(data).to_bytes(8,'little')+(0).to_bytes(8,'little'));diff=bz2.compress(b'')
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_bytes(b'BSDIFF40'+len(ctrl).to_bytes(8,'little')+len(diff).to_bytes(8,'little')+len(data).to_bytes(8,'little')+ctrl+diff+bz2.compress(data))
def main():
    ap=argparse.ArgumentParser();ap.add_argument('--output',required=True,type=Path);a=ap.parse_args()
    root=a.output.resolve();root.relative_to(ROOT/'.tooling');assert not root.exists();root.mkdir()
    payload=root/'payload';payload.mkdir();source=root/'source.app'
    names=['resources.assets','level5','level12','level13','level18','level20','Managed/UnityEngine.dll','Managed/Assembly-CSharp.dll']
    for name in names+['globalgamemanagers']:
        p=source/'Contents/Resources/Data'/name;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(('original '+name).encode())
    (source/'owner-save.sav').write_text('preserve my save')
    exe=source/'Contents/MacOS/Police';exe.parent.mkdir(parents=True);exe.write_bytes(b'fixture-not-executable')
    license=payload/'LICENSES/OFL.txt';license.parent.mkdir();license.write_text('Synthetic test license\n')
    identity={'executableSha256':sha(exe),'globalGameManagersSha256':sha(source/'Contents/Resources/Data/globalgamemanagers')}
    langs=[]
    base=payload/'blobs/shared-base';base_data=b'common resource base';literal_patch(base,base_data)
    for loc,runtime in [('ru','RussianVNRevival'),('tr','TurkishVNRevival')]:
        entries=[]
        for n,name in enumerate(names+['Managed/VnrFontRuntime.dll']):
            src=source/'Contents/Resources/Data'/name;data=(loc+' fixture '+name).encode();blob=payload/'blobs'/(loc+'-'+str(n));blob.parent.mkdir(exist_ok=True)
            if src.exists():
                # Valid BSDIFF40 literal-only patch, checked by the real system bspatch in Swift.
                literal_patch(blob,data)
            else:blob.write_bytes(data)
            entries.append({'path':'Contents/Resources/Data/'+name,'operation':'bspatch' if src.exists() else 'new-file','payload':str(blob.relative_to(payload)),'sourceSha256':sha(src) if src.exists() else None,'outputSha256':hashlib.sha256(data).hexdigest(),'patchSha256':sha(blob) if src.exists() else None})
            if n==0:entries[-1].update(basePatch=str(base.relative_to(payload)),basePatchSha256=sha(base),baseOutputSha256=hashlib.sha256(base_data).hexdigest())
        manifest='manifests/'+loc+'.json'
        write(payload/manifest,{'schemaVersion':2,'game':'This Is the Police','version':'fixture','siteLocale':loc,'runtimeLocale':runtime,'candidateSha256':hashlib.sha256(loc.encode()).hexdigest(),'entries':entries,'licenseFiles':{'OFL.txt':sha(license)},'sourceAppIdentity':identity})
        langs.append({'siteLocale':loc,'runtimeLocale':runtime,'displayName':loc,'manifest':manifest})
    write(payload/'catalog.json',{'schemaVersion':1,'languages':langs,'files':{str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file()}})
    binary=root/'checks'
    subprocess.run(['/usr/bin/swiftc','-O','-whole-module-optimization','-j1','-target','arm64-apple-macosx14.0',str(ROOT/'installer/Sources/InstallerCore.swift'),str(ROOT/'installer/Sources/LanguageCatalog.swift'),str(ROOT/'installer/Tests/LanguageChecks.swift'),'-o',str(binary)],check=True)
    subprocess.run([str(binary),str(root)],check=True)
    process_binary=root/'process-checks'
    subprocess.run(['/usr/bin/swiftc','-O','-whole-module-optimization','-j1','-target','arm64-apple-macosx14.0',str(ROOT/'installer/Sources/InstallerCore.swift'),str(ROOT/'installer/Sources/LanguageCatalog.swift'),str(ROOT/'installer/Tests/CoreChecks.swift'),'-o',str(process_binary)],check=True)
    subprocess.run([str(process_binary),str(root)],check=True)
if __name__=='__main__':main()
