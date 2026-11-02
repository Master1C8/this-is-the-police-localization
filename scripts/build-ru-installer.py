#!/usr/bin/env python3
"""Package the native installer with a language picker; only the selected language is installed."""
import argparse
import hashlib
import json
import plistlib
import shutil
import subprocess
import zipfile
from site_archive_manifest import add_manifest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--payload',type=Path,required=True)
    parser.add_argument('--build',type=Path,required=True)
    parser.add_argument('--output',type=Path,required=True)
    parser.add_argument('--reuse-build',type=Path,help='Reuse an unchanged binary only after pinned source/archive/SDK verification')
    parser.add_argument('--version',default='0.2.0',help='Bundle version for this packaged delivery')
    parser.add_argument('--build-number',default='2',help='Monotonic bundle build number')
    args=parser.parse_args()
    payload,build,app=args.payload.resolve(),args.build.resolve(),args.output.resolve()
    payload.relative_to(ROOT/'localization/candidates')
    build.relative_to(ROOT/'.tooling')
    app.relative_to(ROOT/'dist')
    assert not build.exists() and not app.exists()
    manifest=json.loads((payload/'catalog.json').read_text())
    assert manifest['schemaVersion']==1 and len(manifest['languages'])==24
    for name,digest in manifest['files'].items():
        path=(payload/name).resolve();path.relative_to(payload)
        assert sha(path)==digest
    inputs={str(p.relative_to(ROOT)):sha(p) for p in sorted((ROOT/'installer/Sources').glob('*.swift'))}
    sdk=subprocess.check_output(['/usr/bin/xcrun','--sdk','macosx','--show-sdk-path'],text=True).strip()
    build.mkdir(parents=True)
    commands=[]; reuse=None; reused_binary=None
    if args.reuse_build:
        previous=args.reuse_build.resolve(); previous.relative_to(ROOT/'.tooling')
        pin=previous/'build-receipt.json'; old=json.loads(pin.read_text())
        assert old['sourceHashes']==inputs and old['sdk']==sdk and old['minimumMacOS']=='14.0'
        old_app=Path(old['app']); old_app.relative_to(ROOT/'dist')
        old_archive=Path(old['archive']); old_archive.relative_to(ROOT/'dist')
        assert sha(old_archive)==old['archiveSha256']
        old_binary=old_app/'Contents/MacOS/Police Translation Installer'
        with zipfile.ZipFile(old_archive) as archive:
            assert archive.read(old_app.name+'/Contents/MacOS/Police Translation Installer')==old_binary.read_bytes()
        reused_binary=old_binary
        reuse={'buildReceiptSha256':sha(pin),'archiveSha256':old['archiveSha256'],
               'binarySha256BeforeResigning':sha(old_binary),'boundary':'Only identical source+SDK binary reused; changed payload packaged and signature verified again.'}
    else:
        for arch in ['arm64','x86_64']:
            command=['/usr/bin/swiftc','-O','-whole-module-optimization','-j1','-sdk',sdk,'-target',arch+'-apple-macosx14.0',
                     '-module-cache-path','/private/tmp/police-installer-swift-cache']
            command += [str(ROOT/p) for p in inputs]
            command += ['-o',str(build/arch)]
            commands.append(command)
            subprocess.run(command,check=True)
    for name,digest in inputs.items(): assert sha(ROOT/name)==digest,'Source changed during universal build'
    (app/'Contents/MacOS').mkdir(parents=True)
    (app/'Contents/Resources').mkdir()
    binary=app/'Contents/MacOS/Police Translation Installer'
    if reused_binary: shutil.copy2(reused_binary,binary)
    else: subprocess.run(['/usr/bin/lipo','-create',str(build/'arm64'),str(build/'x86_64'),'-output',str(binary)],check=True)
    packaged=app/'Contents/Resources/ModPayload'
    packaged.mkdir()
    shutil.copyfile(payload/'catalog.json',packaged/'catalog.json')
    for name in ['blobs','manifests','LICENSES']:
        shutil.copytree(payload/name,packaged/name)
    shutil.copyfile(ROOT/'installer/Assets/App.icns',app/'Contents/Resources/App.icns')
    info={'CFBundleIdentifier':'fun.vnrevival.police.installer','CFBundleName':'This Is the Police Translation Installer',
          'CFBundleExecutable':binary.name,'CFBundleIconFile':'App.icns','CFBundlePackageType':'APPL',
          'CFBundleShortVersionString':args.version,'CFBundleVersion':args.build_number,'LSMinimumSystemVersion':'14.0',
          'NSHighResolutionCapable':True}
    with (app/'Contents/Info.plist').open('wb') as stream: plistlib.dump(info,stream)
    subprocess.run(['/usr/bin/codesign','--force','--deep','--sign','-',str(app)],check=True)
    subprocess.run(['/usr/bin/codesign','--verify','--deep','--strict',str(app)],check=True)
    architectures=subprocess.check_output(['/usr/bin/lipo','-archs',str(binary)],text=True).strip()
    assert set(architectures.split())=={'arm64','x86_64'}
    size=sum(p.stat().st_size for p in app.rglob('*') if p.is_file())
    assert size <= 100_000_000
    archive=app.with_suffix('.zip')
    assert not archive.exists()
    subprocess.run(['/usr/bin/ditto','-c','-k','--sequesterRsrc','--keepParent',str(app),str(archive)],check=True)
    site_metadata=add_manifest(archive,'macos')
    receipt={'siteLocaleManifest':site_metadata,'status':'candidate-built-not-release','app':str(app),'archive':str(archive),
        'locales':[row['siteLocale'] for row in manifest['languages']],'payloadManifestSha256':sha(payload/'catalog.json'),
        'sourceHashes':inputs,'baseProvenanceSha256':sha(ROOT/'installer/base-provenance.json'),
        'builderSha256':sha(Path(__file__)),'verifiedBinaryReuse':reuse,'executableSha256':sha(binary),
        'architectures':architectures,'minimumMacOS':'14.0','sdk':sdk,'commands':commands,
        'appBytes':size,'archiveBytes':archive.stat().st_size,'archiveSha256':sha(archive),
        'codeSignature':'ad-hoc; strict verification passed; not notarized',
        'runtime':'Installer UI not opened. Core tests and actual installed-game launch are separate checks.',
        'installationMode':'in-place; only selected language; original overwritten files backed up',
        'originalInstallationModifiedByBuild':False,'ownerSavesModified':False,
        'pending':['Per-locale editorial/runtime release acceptance is separate from installer verification','Full game playthrough and notarization not performed']}
    (build/'build-receipt.json').write_text(json.dumps(receipt,indent=2)+'\n')
    print(json.dumps({k:receipt[k] for k in ['app','appBytes','archiveBytes','archiveSha256']}))

if __name__=='__main__': main()
