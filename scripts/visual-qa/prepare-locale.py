#!/usr/bin/env python3
"""Bind an immutable completed draft into a disposable locale-specific QA app.

No translation, font production, model calls, release packaging or publication.
"""
import argparse
import copy
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import plistlib
import subprocess
import sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'scripts'))
import UnityPy
import unity_legacy_metadata
from localization_inventory import source_rows,preserved_sources

# The existing manifest is the sole runtime identity authority.
LOCALES=json.loads((ROOT/'localization/runtime-locales.json').read_text())['locales']
DOTNET=Path('/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/dotnet')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def load_module(name,path):
 s=importlib.util.spec_from_file_location(name,path);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
def write_json(p,value):p.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n')

def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--locale',required=True,choices=sorted(set(LOCALES)-{'ru'}));p.add_argument('--output',type=Path,required=True);p.add_argument('--font-runtime',type=Path);p.add_argument('--replace-source-run');a=p.parse_args()
 out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists(),'Refusing overwrite'
 progress_path=ROOT/'localization/multilingual/locales'/a.locale/'progress.json';progress=json.loads(progress_path.read_text())
 assert progress['translatedDistinctKeys']==progress['totalTranslatableDistinctKeys']==8229,'Only completed drafts may enter screenshot QA'
 candidate=Path(progress['draftFile']).resolve();candidate.relative_to(progress_path.parent.resolve()/'generations')
 assert sha(candidate)==progress['artifactHashes'][str(candidate)]
 rows=[json.loads(line) for line in candidate.read_text().splitlines()]
 validator=load_module('qa_validator',ROOT/'scripts/validate-localization-assets.py');validator.validate_candidate(source_rows(ROOT/'localization/assets'),rows,preserved_sources(ROOT/'localization/assets'))
 source=ROOT/'localization/candidates/ru-metadata-fixed-1b31ca900e66-01';e=json.loads((source/'evidence.json').read_text());app_source=Path(e['app']);app_source.relative_to(source)
 assert not e['adapter']['disposableQABridge'] and not (app_source/'Contents/Resources/Data/Managed/PoliceProbeBridge.dll').exists()
 data=app_source/'Contents/Resources/Data';assert sha(data/'resources.assets')==e['patchedSha256']
 for record in e['adapter']['files']:assert sha(data/'Managed'/record['path'])==record['outputSha256']
 config=LOCALES[a.locale];locale_name,locale_value,culture=[config[k] for k in ['runtimeLocale','runtimeValue','culture']]
 assert config.get('qaSourceRun')==a.replace_source_run,'Specify the exact previous source run when replacing an existing mapping'
 if a.replace_source_run:
  commands=subprocess.check_output(['ps','-axo','comm='],text=True).splitlines();assert not any(x.strip().endswith('/Contents/MacOS/Police') for x in commands),'Do not replace a mapping while a game session runs'
 out.mkdir(parents=True);write_json(out/'prepare-intent.json',{'locale':a.locale,'candidateSha256':sha(candidate),'sourceEvidenceSha256':sha(source/'evidence.json'),'status':'Never launch partial staging'})
 adapter=out/'locale-adapter';env=dict(os.environ,DOTNET_ROOT=str(DOTNET.parent))
 adapter_args=[str(DOTNET),str(ROOT/'scripts/locale-qa-adapter/bin/Debug/net8.0/LocaleQaAdapter.dll'),str(data/'Managed'),str(adapter),locale_name,str(locale_value),culture,a.locale]
 if config.get('cultureDataLocale'):adapter_args.append(config['cultureDataLocale'])
 subprocess.run(adapter_args,env=env,check=True,stdout=subprocess.DEVNULL)
 app=out/'Police Locale QA.app';subprocess.run(['/bin/cp','-cR',str(app_source),str(app)],check=True);target=app/'Contents/Resources/Data'
 exporter=load_module('qa_exporter',ROOT/'scripts/prepare-localization-assets.py');ue=UnityPy.load(str(data/'resources.assets'));objects={o.path_id:o for o in ue.objects};before={pid:o.get_raw_data() for pid,o in objects.items()}
 doc=exporter.parse_text(before[39290],expected_slots=9);old=copy.deepcopy(doc)
 assert doc['languages']==[10,15,30,14,28,34,6,22,1000] and len(doc['rows'])==len(rows)==10297
 main=[r for r in rows if r['uid'].startswith('TextDatabase/')];extras={r['id']:r for r in rows if r['uid'].startswith(('ui:','code:'))};assert len(main)==10235 and len(extras)==62
 for stored,row in zip(doc['rows'][:10235],main):
  assert stored['id']==row['id'] and stored['ordinal']==row['ordinal'] and stored['values'][0]==row['source'];stored['values'][8]=row['target']
 for stored in doc['rows'][10235:]:
  row=extras.pop(stored['id']);assert stored['values'][:8]==[row['source']]*8;stored['values'][8]=row['target']
 assert not extras;doc['languages'][8]=locale_value;objects[39290].set_raw_data(exporter.encode_text(doc));(target/'resources.assets').write_bytes(objects[39290].assets_file.save())
 rebuilt=UnityPy.load(str(target/'resources.assets'));after={o.path_id:o.get_raw_data() for o in rebuilt.objects}
 assert before.keys()==after.keys() and [pid for pid in before if before[pid]!=after[pid]]==[39290]
 check=exporter.parse_text(after[39290],expected_slots=9);assert check==doc
 assert all(x['values'][:8]==y['values'][:8] for x,y in zip(old['rows'],check['rows']))
 assert all(old[k]==check[k] for k in ['headerHex','name','defaultLanguage'])
 receipt=json.loads((adapter/'locale-qa-adapter.json').read_text())
 for record in receipt['files']:(target/'Managed'/record['path']).write_bytes((adapter/record['path']).read_bytes())
 if a.font_runtime:
  runtime=a.font_runtime.absolute();font_report=json.loads((runtime/'font-runtime-evidence.json').read_text());assert font_report['candidateSha256']==sha(candidate) and font_report['locale']==a.locale and font_report['runtimeValue']==locale_value
  assert sha(runtime/'VnrFontRuntime.dll')==font_report['fontRuntimeSha256']
  current=target/'Managed/Assembly-CSharp.dll';patched=out/'font-geometry-adapter'
  subprocess.run([str(DOTNET),str(ROOT/'scripts/font-qa-adapter/bin/Debug/net8.0/FontQaAdapter.dll'),str(current),sha(current),str(runtime/'VnrFontRuntime.dll'),str(patched)],env=env,check=True,stdout=subprocess.DEVNULL)
  current.write_bytes((patched/'Assembly-CSharp.dll').read_bytes());(target/'Managed/VnrFontRuntime.dll').write_bytes((runtime/'VnrFontRuntime.dll').read_bytes())
  for record in receipt['files']:record['outputSha256']=sha(target/'Managed'/record['path'])
  e['localeFontPreparation']={'runtimeEvidence':str(runtime/'font-runtime-evidence.json'),'runtimeEvidenceSha256':sha(runtime/'font-runtime-evidence.json'),'geometryAdapter':json.loads((patched/'font-qa-adapter.json').read_text()),'fontData':'Additive OFL glyphs; original font data unchanged','runtime':'pending'}
 profile_name='PoliceRUProbeLocale'+a.locale.replace('-','')+sha(candidate)[:12];profile=Path.home()/'Library/Application Support/VNRevivalQA'/profile_name;assert not profile.exists()
 global_path=target/'globalgamemanagers';ge=UnityPy.load(str(global_path));player=next(o for o in ge.objects if o.type.name=='PlayerSettings');settings=player.read_typetree();assert settings['companyName']=='VNRevivalQA';settings['productName']=profile_name;player.save_typetree(settings);global_path.write_bytes(player.assets_file.save())
 settings_xml=(source/'Settings.xml').read_bytes();encoding='utf-16' if settings_xml.startswith((b'\xff\xfe',b'\xfe\xff')) else 'utf-8';text=settings_xml.decode(encoding);assert text.count('RussianVNRevival')==1;(out/'Settings.xml').write_bytes(text.replace('RussianVNRevival',locale_name).encode(encoding))
 plist_path=app/'Contents/Info.plist';plist=plistlib.loads(plist_path.read_bytes());plist.update(CFBundleIdentifier='fun.vnrevival.qa.police.'+a.locale.lower(),CFBundleName='Police Locale QA');plist_path.write_bytes(plistlib.dumps(plist))
 for key in ['pid','cleanupReceipt','runtimeObservation','samples','launchIntentId','unhookedBuildReceipt','extensionsReceipt','metadataRepair']:e.pop(key,None)
 e.update(app=str(app),profile=str(profile),profilePrepared=False,processStoppedVerified=False,runtimeLocale=locale_name,candidateSha256=sha(candidate),patchedSha256=sha(target/'resources.assets'),qaGlobalGameManagersSha256=sha(global_path),runtime='not-launched',status='locale-qa-static-pass-runtime-pending',editorialAcceptance='Draft only; independent editorial pending',fontAcceptance='Unchanged source and RU fallback font data; target glyphs and shaping unverified',localeQaAdapter=receipt)
 e['adapter'].update(runtimeLocale=locale_name,runtimeValue=locale_value,publishingLocale=a.locale,files=receipt['files']);e['automaticFonts'].update(runtimeSha256=sha(target/'Managed/VnrFontRuntime.dll'),runtime='Only activation identity changed; all embedded atlases/glyph metrics exact; target coverage pending')
 if a.font_runtime:
  e['fontAcceptance']='Additive locale glyphs and geometry shaping staged; actual target readability pending'
  e['automaticFonts'].update(records=16,runtime='Original15 embedded records unchanged; one additive OFL record. Target rendering pending')
 write_json(out/'evidence.json',e)
 write_json(out/'prepare-complete.json',{'locale':a.locale,'candidateSha256':sha(candidate),'sourceEvidenceSha256':sha(source/'evidence.json'),'allOriginalEightSlotsExact':True,'all10297TargetOccurrencesExact':True,'changedResourceObjectIds':[39290],'enumXmlRoundtrip':True,'embeddedFontResourcesExact':True,'runtime':'pending','builderSha256':sha(Path(__file__))})
 manifest_path=ROOT/'localization/runtime-locales.json';manifest=json.loads(manifest_path.read_text());assert manifest['locales'][a.locale].get('qaSourceRun')==a.replace_source_run,'Mapping changed during preparation; preserve the unregistered output'
 manifest['locales'][a.locale].update(candidatePath=str(candidate.relative_to(ROOT)),qaSourceRun=str(out.relative_to(ROOT)),qaOnly=True,fontCoverage='unverified',editorial='draft',runtimePreparation='static-readback-passed-runtime-pending')
 temp=manifest_path.with_suffix('.json.tmp');assert not temp.exists();write_json(temp,manifest);temp.replace(manifest_path)
 print(json.dumps({'locale':a.locale,'output':str(out),'candidateSha256':sha(candidate),'runtime':'pending','fonts':'additive glyphs staged; target visual review pending' if a.font_runtime else 'data unchanged; target visual review pending'}))

if __name__=='__main__':main()
