#!/usr/bin/env python3
"""Finalize a frozen bundle: compact shared resources and refresh changed complex-script maps."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,value):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n')
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--run',type=Path,required=True);p.add_argument('--compacted',type=Path);p.add_argument('--runtime',action='append',default=[]);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
    run=a.run.resolve();out=a.output.resolve();run.relative_to(ROOT/'localization/candidates');out.relative_to(ROOT/'localization/candidates')
    assert not out.exists();out.mkdir();build=out/'build';build.mkdir()
    direct=json.loads((run/'payload-receipt.json').read_text());configs=json.loads((run/'build/runtime-locales.snapshot.json').read_text())['locales']
    assert sha(run/'ModPayload/catalog.json')==direct['catalogSha256']
    compact=a.compacted.resolve() if a.compacted else build/'compact'
    if not a.compacted:subprocess.run([str(ROOT/'.venv-localization/bin/python'),str(ROOT/'scripts/compact-multilingual-payload.py'),'--run',str(run),'--output',str(compact)],check=True)
    compact_receipt=json.loads((compact/'payload-receipt.json').read_text())
    assert compact_receipt['parentReceiptSha256']==sha(run/'payload-receipt.json')
    source=compact/'ModPayload';catalog=json.loads((source/'catalog.json').read_text());assert sha(source/'catalog.json')==compact_receipt['catalogSha256']
    for name,digest in catalog['files'].items():assert sha(source/name)==digest
    overrides=dict(x.split('=',1) for x in a.runtime);replacement={};font_records=[]
    for locale in direct['locales']:
        loc=locale['locale'];qa=json.loads((ROOT/configs[loc]['qaSourceRun']/'evidence.json').read_text())
        if loc not in ['ar','fa','he','hi','th'] or locale['candidateSha256']==qa['candidateSha256']:continue
        if loc in overrides:runtime=Path(overrides[loc]).resolve()
        else:
            fonts=build/('fonts-'+loc);runtime=build/('runtime-'+loc)
            subprocess.run([str(ROOT/'.venv-localization/bin/python'),str(ROOT/'scripts/visual-qa/prepare-fonts.py'),'--locale',loc,'--candidate',str(run/'build'/loc/'candidate.jsonl'),'--output',str(fonts),'--catalog-scale',str(0.8 if loc in ['ar','fa'] else 1)],check=True)
            subprocess.run(['/usr/bin/python3',str(ROOT/'scripts/visual-qa/build-locale-font-runtime.py'),'--fonts',str(fonts),'--output',str(runtime)],check=True)
        evidence=json.loads((runtime/'font-runtime-evidence.json').read_text())
        assert evidence['locale']==loc and evidence['candidateSha256']==locale['candidateSha256'] and sha(runtime/'VnrFontRuntime.dll')==evidence['fontRuntimeSha256']
        replacement[loc]=runtime/'VnrFontRuntime.dll'
        font_records.append({'locale':loc,'runtimeEvidence':str(runtime/'font-runtime-evidence.json'),'runtimeEvidenceSha256':sha(runtime/'font-runtime-evidence.json'),'candidateSha256':locale['candidateSha256']})
    payload=out/'ModPayload';payload.mkdir();required={}
    for language in catalog['languages']:
        loc=language['siteLocale'];manifest=json.loads((source/language['manifest']).read_text())
        if loc in replacement:
            entry=next(x for x in manifest['entries'] if x['path'].endswith('/Managed/VnrFontRuntime.dll'))
            assert entry['operation']=='new-file'
            digest=sha(replacement[loc]);entry.update(payload='blobs/'+digest+'.dll',outputSha256=digest,outputBytes=replacement[loc].stat().st_size)
        for entry in manifest['entries']:
            f=replacement[loc] if loc in replacement and entry['path'].endswith('/Managed/VnrFontRuntime.dll') else source/entry['payload']
            required[entry['payload']]=f
            if entry.get('basePatch'):required[entry['basePatch']]=source/entry['basePatch']
        for name in manifest['licenseFiles']:required['LICENSES/'+name]=source/'LICENSES'/name
        write(payload/language['manifest'],manifest)
    for name,f in required.items():
        target=payload/name;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(f.read_bytes())
    files={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file()}
    write(payload/'catalog.json',{'schemaVersion':1,'languages':catalog['languages'],'files':files})
    size=sum(f.stat().st_size for f in payload.rglob('*') if f.is_file());assert size<95_000_000,'Leave room for the universal installer executable'
    write(out/'payload-receipt.json',{'status':'installer-payload-verified-static-runtime-pending','catalogSha256':sha(payload/'catalog.json'),'payloadBytes':size,'parentReceipt':str(compact/'payload-receipt.json'),'parentReceiptSha256':sha(compact/'payload-receipt.json'),'frozenCandidateRun':str(run),'refreshedFontMaps':font_records,'builderSha256':sha(Path(__file__)),'editorialSnapshot':direct['locales'],'boundary':'Exact compact outputs plus candidate-bound complex-script font refresh; actual installation and native Mono checks are separate.'})
    print(json.dumps({'payload':str(payload),'bytes':size,'languages':len(catalog['languages'])}),flush=True)
if __name__=='__main__':main()
