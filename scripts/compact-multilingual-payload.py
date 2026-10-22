#!/usr/bin/env python3
"""Reuse the byte-identical shared resource base once across all installer locales."""
import argparse
import importlib.util
import json
from pathlib import Path
import shutil
import subprocess
import sys

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'scripts'))
import UnityPy
import unity_legacy_metadata as legacy
spec=importlib.util.spec_from_file_location('payload_builder',ROOT/'scripts/build-multilingual-payload.py')
b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
patcher=b.module('binary_patches',ROOT/'scripts/build-ru-binary-payload.py')

def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--run',required=True,type=Path);p.add_argument('--output',required=True,type=Path);a=p.parse_args()
    run=a.run.resolve();out=a.output.resolve()
    run.relative_to(ROOT/'localization/candidates');out.relative_to(ROOT/'localization/candidates')
    receipt=json.loads((run/'payload-receipt.json').read_text())
    source=run/'ModPayload';catalog=json.loads((source/'catalog.json').read_text())
    assert b.sha(source/'catalog.json')==receipt['catalogSha256'] and len(catalog['languages'])==24
    for name,digest in catalog['files'].items():assert b.sha(source/name)==digest
    assert not out.exists();out.mkdir();work=out/'build';work.mkdir();payload=out/'ModPayload';payload.mkdir()
    for folder in ['blobs','manifests','LICENSES']:(payload/folder).mkdir()
    for f in (source/'LICENSES').iterdir():shutil.copyfile(f,payload/'LICENSES'/f.name)
    baseline_config=json.loads((run/'build/runtime-locales.snapshot.json').read_text())['locales']['ru']
    baseline_evidence=json.loads((ROOT/baseline_config['qaSourceRun']/'evidence.json').read_text())
    baseline=Path(baseline_evidence['app'])/b.DATA/'resources.assets'
    assert b.sha(baseline)==baseline_evidence['patchedSha256']
    original=b.SOURCE/b.DATA/'resources.assets';base_blob=payload/'blobs'/(b.sha(baseline)+'.bsdiff')
    base_result=patcher.make_patch(original,baseline,base_blob,True)
    baseline_objects=UnityPy.load(str(baseline)).objects
    records=[]
    for i,language in enumerate(catalog['languages'],1):
        manifest=json.loads((source/language['manifest']).read_text())
        for entry in manifest['entries']:
            if entry['path']!=str(b.DATA/'resources.assets'):
                f=payload/entry['payload']
                if not f.exists():shutil.copyfile(source/entry['payload'],f)
                continue
            target=work/(language['siteLocale']+'-resources.assets')
            subprocess.run(['/usr/bin/bspatch',str(original),str(target),str(source/entry['payload'])],check=True)
            assert b.sha(target)==entry['outputSha256']
            identities=legacy.verify_script_identities(baseline_objects,UnityPy.load(str(target)).objects)
            diff=payload/'blobs'/(entry['outputSha256']+'-from-base.bsdiff')
            result=patcher.make_patch(baseline,target,diff,True,split_text_database=True)
            assert result['outputSha256']==entry['outputSha256']
            entry.update(payload=str(diff.relative_to(payload)),patchSha256=result['patchSha256'],patchBytes=result['patchBytes'],
                         basePatch=str(base_blob.relative_to(payload)),basePatchSha256=base_result['patchSha256'],baseOutputSha256=base_result['outputSha256'])
            records.append({'locale':language['siteLocale'],'originalOutputSha256':entry['outputSha256'],'compactOutputSha256':result['outputSha256'],'scriptIdentities':identities,'newPatchBytes':result['patchBytes']})
            target.unlink()
        b.write(payload/language['manifest'],manifest)
        print(f'{i}/24 ({i/24:.0%}) {language["siteLocale"]}: shared base readback exact',flush=True)
    files={str(f.relative_to(payload)):b.sha(f) for f in payload.rglob('*') if f.is_file()}
    b.write(payload/'catalog.json',{'schemaVersion':1,'languages':catalog['languages'],'files':files})
    b.write(out/'payload-receipt.json',{'status':'compact-installer-development-payload','catalogSha256':b.sha(payload/'catalog.json'),
        'parentReceipt':str(run/'payload-receipt.json'),'parentReceiptSha256':b.sha(run/'payload-receipt.json'),
        'payloadBytesBefore':receipt['payloadBytes'],'payloadBytes':sum(f.stat().st_size for f in payload.rglob('*') if f.is_file()),
        'base':base_result,'locales':records,'builderSha256':b.sha(Path(__file__)),
        'boundary':'Every two-step output byte-identical to its verified direct patch. No translation or font changes; source and original bundle preserved.'})
    print(json.dumps({'bytes':sum(f.stat().st_size for f in payload.rglob('*') if f.is_file()),'catalogSha256':b.sha(payload/'catalog.json')}),flush=True)

if __name__=='__main__':main()
