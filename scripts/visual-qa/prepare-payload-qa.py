#!/usr/bin/env python3
"""Project a verified macOS release payload into a disposable unhooked QA app.

Reuses installed original-file backups after cleanup removed the historical
prepared apps. The shared capture controller adds and removes its own hook.
"""
import argparse,hashlib,importlib.util,json,plistlib,shutil,subprocess,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'scripts'))
import UnityPy
import unity_legacy_metadata
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n')
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--payload',type=Path,required=True);p.add_argument('--locale',required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
    src=Path('/Applications/This Is the Police.app');payload=a.payload.resolve();out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists()
    subprocess.run([sys.executable,str(Path(__file__).with_name('session-guard.py'))],check=True)
    assert not any(x.strip().endswith('/Contents/MacOS/Police') for x in subprocess.check_output(['ps','-axo','comm='],text=True).splitlines()),'A game session runs'
    cfg=json.loads((ROOT/'localization/runtime-locales.json').read_text())['locales'][a.locale];cat=json.loads((payload/'catalog.json').read_text())
    for n,h in cat['files'].items():assert sha(payload/n)==h
    lang=next(l for l in cat['languages'] if l['siteLocale']==a.locale);m=json.loads((payload/lang['manifest']).read_text())
    assert m['runtimeLocale']==cfg['runtimeLocale'] and m['candidateSha256']==sha(ROOT/cfg['candidatePath'])
    out.mkdir();app=out/'Police Payload QA.app';subprocess.run(['/bin/cp','-cR',str(src),str(app)],check=True)
    files=[]
    for e in m['entries']:
        target=app/e['path'];blob=payload/e['payload']
        if e['operation']=='new-file':target.write_bytes(blob.read_bytes())
        else:
            original=src/'.vnrevival-police/originals'/e['path'];assert sha(original)==e['sourceSha256']
            if e.get('basePatch'):
                base=out/'base.assets';subprocess.run(['/usr/bin/bspatch',str(original),str(base),str(payload/e['basePatch'])],check=True);assert sha(base)==e['baseOutputSha256'];original=base
            subprocess.run(['/usr/bin/bspatch',str(original),str(target),str(blob)],check=True)
            if (out/'base.assets').exists():(out/'base.assets').unlink()
        assert sha(target)==e['outputSha256']
        if target.suffix=='.dll':files.append(dict(path=target.name,outputSha256=sha(target)))
    # Verify the native original language columns against the original backup.
    spec=importlib.util.spec_from_file_location('assets',ROOT/'scripts/prepare-localization-assets.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
    def doc(path,slots):
        env=UnityPy.load(str(path));return module.parse_text(next(o for o in env.objects if o.path_id==39290).get_raw_data(),expected_slots=slots)
    data=app/'Contents/Resources/Data';original=doc(src/'.vnrevival-police/originals/Contents/Resources/Data/resources.assets',8);translated=doc(data/'resources.assets',9)
    assert len(original['rows'])==10235 and len(translated['rows'])==10297
    assert all(x['id']==y['id'] and x['values']==y['values'][:8] for x,y in zip(original['rows'],translated['rows']))
    assert translated['languages'][:8]==original['languages'] and translated['languages'][8]==cfg['runtimeValue']
    profile_name='PoliceRUProbePayload'+a.locale+out.name.rsplit('-',1)[-1];profile=Path.home()/'Library/Application Support/VNRevivalQA'/profile_name;assert not profile.exists()
    global_path=data/'globalgamemanagers';env=UnityPy.load(str(global_path));obj=next(o for o in env.objects if o.type.name=='PlayerSettings');v=obj.read_typetree();assert v['companyName']=='Weappy';v.update(companyName='VNRevivalQA',productName=profile_name,runInBackground=1);obj.save_typetree(v);global_path.write_bytes(obj.assets_file.save())
    plist_path=app/'Contents/Info.plist';v=plistlib.loads(plist_path.read_bytes());v.update(CFBundleIdentifier='fun.vnrevival.police.payloadqa.'+a.locale,CFBundleName='Police Payload QA');plist_path.write_bytes(plistlib.dumps(v))
    settings=ROOT/'localization/candidates/locale-qa-sr-20261023-01/Settings.xml';text=settings.read_text(encoding='utf-16');assert text.count('SerbianVNRevival')==1;(out/'Settings.xml').write_text(text.replace('SerbianVNRevival',cfg['runtimeLocale']),encoding='utf-16')
    evidence=dict(app=str(app),profile=str(profile),profilePrepared=False,processStoppedVerified=False,runtimeLocale=cfg['runtimeLocale'],candidateSha256=m['candidateSha256'],patchedSha256=sha(data/'resources.assets'),qaGlobalGameManagersSha256=sha(global_path),allEightOriginalLanguageSlotsExact=True,adapter=dict(disposableQABridge=False,files=files),payloadCatalogSha256=sha(payload/'catalog.json'),status='verified-payload-projection-unhooked-runtime-pending',originalInstallationModified=False)
    write(out/'evidence.json',evidence);write(out/'payload-projection.json',dict(catalogSha256=sha(payload/'catalog.json'),manifestSha256=sha(payload/lang['manifest']),exactOutputs={e['path']:e['outputSha256'] for e in m['entries']},allEightOriginalLanguageSlotsExact=True,recipeSha256=sha(Path(__file__))))
    print(json.dumps(dict(output=str(out),app=str(app))))
if __name__=='__main__':main()
