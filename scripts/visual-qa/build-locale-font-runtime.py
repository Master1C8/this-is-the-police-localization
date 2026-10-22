#!/usr/bin/env python3
"""Compile frozen QA font/shaping code and exact locale resources."""
import argparse
import hashlib
import json
import shutil
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[2]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--fonts',type=Path,required=True);p.add_argument('--locale-value',type=int);p.add_argument('--output',type=Path,required=True);a=p.parse_args();out=a.output.absolute();out.relative_to(ROOT/'localization/candidates');assert not out.exists();fonts=a.fonts.absolute();report=json.loads((fonts/'font-evidence.json').read_text())
 value=json.loads((ROOT/'localization/runtime-locales.json').read_text())['locales'][report['locale']]['runtimeValue'];assert value>1000 and a.locale_value in [None,value],'Use the exact registered locale identity';a.locale_value=value
 assert sha(fonts/'locale.json')==report['recordSha256'] and sha(fonts/'locale.png')==report['atlasSha256'] and sha(fonts/'shaping-map.tsv')==report['shapingMapSha256']
 old=ROOT/'localization/candidates/font-runtime-ru-48c635e69d22-02/font-runtime-evidence.json';assert sha(old)=='21ba77b79b0ac13157d79ead2fb87ac762460fa2c53e4f51f5655c83ed687ffe';old_report=json.loads(old.read_text());resources=[]
 out.mkdir(parents=True)
 for arg in old_report['compilerArgs']:
  if not arg.startswith('-resource:'):continue
  source=Path(arg[len('-resource:'):].split(',')[0]);assert sha(source)==old_report['embeddedFiles'][source.name];target=out/source.name;shutil.copyfile(source,target);resources.append('-resource:'+str(target)+',VNRevival.Fonts.'+source.name)
 for name in ['locale.json','locale.png']:
  target=out/name;shutil.copyfile(fonts/name,target);resources.append('-resource:'+str(target)+',VNRevival.Fonts.'+name)
 shutil.copyfile(fonts/'shaping-map.tsv',out/'shaping-map.tsv');resources.append('-resource:'+str(out/'shaping-map.tsv')+',VNRevival.ShapingMap')
 source=Path(__file__).with_name('LocaleFontRuntime.cs').read_text();assert source.count('LOCALE_ID')==1;(out/'LocaleFontRuntime.cs').write_text(source.replace('LOCALE_ID',str(a.locale_value)));shutil.copyfile(Path(__file__).with_name('LocaleTextShaper.cs'),out/'LocaleTextShaper.cs')
 managed=Path('/Applications/This Is the Police.app/Contents/Resources/Data/Managed');references=[managed/n for n in ['mscorlib.dll','System.dll','System.Core.dll','UnityEngine.dll','UnityEngine.UI.dll','Assembly-CSharp.dll']]
 command=['/opt/homebrew/bin/dotnet','/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/sdk/8.0.131/Roslyn/bincore/csc.dll','-noconfig','-nostdlib','-target:library','-out:'+str(out/'VnrFontRuntime.dll')]+['-r:'+str(r) for r in references]+resources+[str(out/'LocaleFontRuntime.cs'),str(out/'LocaleTextShaper.cs')]
 subprocess.run(command,check=True)
 evidence={'locale':report['locale'],'runtimeValue':a.locale_value,'candidateSha256':report['candidateSha256'],'fontEvidenceSha256':sha(fonts/'font-evidence.json'),'fontRuntimeSha256':sha(out/'VnrFontRuntime.dll'),'frozenFiles':{f.name:sha(f) for f in out.iterdir() if f.is_file()},'compilerArgs':command,'runtime':'pending','scope':'QA-only additive glyphs and central geometry-input shaping; logical game text and source glyphs unchanged'};(out/'font-runtime-evidence.json').write_text(json.dumps(evidence,indent=2)+'\n');print(json.dumps({'locale':report['locale'],'runtime':str(out/'VnrFontRuntime.dll')}))

if __name__=='__main__':main()
