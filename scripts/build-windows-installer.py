#!/usr/bin/env python3
"""Package the native Windows installer adapted from the pinned Stardew base."""
import argparse,hashlib,json,shutil,subprocess,zipfile
from pathlib import Path
from site_archive_manifest import add_manifest
ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--version',default='1.0.1');p.add_argument('--payload',required=True,type=Path);p.add_argument('--output',required=True,type=Path);p.add_argument('--build',required=True,type=Path);a=p.parse_args()
 payload=a.payload.resolve();out=a.output.resolve();build=a.build.resolve();out.relative_to(ROOT/'dist');build.relative_to(ROOT/'.tooling');assert not out.exists() and not build.exists();build.mkdir(parents=True)
 version=a.version.split('.');assert len(version)==3 and all(x.isdigit() for x in version)
 catalog=json.loads((payload/'catalog.json').read_text());assert len(catalog['languages'])==24
 for name,digest in catalog['files'].items():assert sha(payload/name)==digest
 languages=catalog['languages'];(build/'languages.h').write_text('#define LANGUAGE_COUNT 24\nstatic const WCHAR *languageCodes[] = {'+','.join('L"'+x['siteLocale']+'"' for x in languages)+'};\nstatic const WCHAR *languageNames[] = {'+','.join('L"'+x['displayName']+'"' for x in languages)+'};\n')
 for name in ['Installer.manifest','Installer.rc']:shutil.copyfile(ROOT/'installer/Windows'/name,build/name)
 subprocess.run(['/usr/bin/sips','-s','format','png',str(ROOT/'installer/Assets/App.icns'),'--out',str(build/'icon.png')],check=True,stdout=subprocess.DEVNULL)
 subprocess.run(['/opt/homebrew/bin/magick',str(build/'icon.png'),'-define','icon:auto-resize=256,128,64,48,32,16',str(build/'App.ico')],check=True)
 subprocess.run(['/opt/homebrew/bin/x86_64-w64-mingw32-windres','-DVERSION_MAJOR='+version[0],'-DVERSION_MINOR='+version[1],'-DVERSION_PATCH='+version[2],'-DVERSION_TEXT=\\"'+a.version+'\\"','Installer.rc','-O','coff','-o','resources.o'],cwd=build,check=True)
 out.mkdir(parents=True);exe=out/'Police Translation Installer.exe'
 subprocess.run(['/opt/homebrew/bin/x86_64-w64-mingw32-gcc','-std=c11','-O2','-Wall','-Wextra','-Werror','-municode','-mwindows','-I',str(build),str(ROOT/'installer/Windows/PoliceTranslationInstaller.c'),str(build/'resources.o'),'-o',str(exe),'-lcomctl32','-lshell32','-lole32','-luuid'],check=True)
 resources=out/'Resources';resources.mkdir()
 for name in ['install.ps1','Patch.cs']:shutil.copyfile(ROOT/'installer/Windows'/name,resources/name)
 shutil.copytree(payload,resources/'ModPayload')
 (out/'README.txt').write_text('This Is the Police — VN Revival Languages\n\nExtract the whole folder, then open Police Translation Installer.exe.\nThe installer applies only the selected language directly to your installed GOG Windows game.\nChoose a language and click Install language, then Launch game. The last successful selection is remembered.\nClose the game before changing languages or updating.\nOriginal overwritten files are backed up once inside the game folder: .vnrevival-police/originals.\nBackups are verified and reused for language changes. Saves and unrelated mods are preserved.\nAdministrator permission is requested for games installed in protected folders.\nKeep the Resources folder beside the EXE. No developer tools or downloads are required.\n')
 size=sum(f.stat().st_size for f in out.rglob('*') if f.is_file());assert size<=100_000_000,('Package over size limit',size)
 archive=out.with_suffix('.zip');assert not archive.exists()
 with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
  for f in out.rglob('*'):
   if f.is_file():z.write(f,str(Path(out.name)/f.relative_to(out)))
 site_metadata=add_manifest(archive,"windows")
 with zipfile.ZipFile(archive) as z:assert z.testzip() is None
 receipt=dict(siteLocaleManifest=site_metadata,version=a.version,executableSha256=sha(exe),archiveSha256=sha(archive),archiveBytes=archive.stat().st_size,packageBytes=size,catalogSha256=sha(payload/'catalog.json'),sourceHashes={str(f.relative_to(ROOT)):sha(f) for f in (ROOT/'installer/Windows').glob('*') if f.is_file()},status='built-runtime-pending')
 (build/'build-receipt.json').write_text(json.dumps(receipt,indent=2)+'\n');print(json.dumps(receipt))
if __name__=='__main__':main()
