#!/usr/bin/env python3
"""Exercise the actual producer/consumer boundary between the two source writes."""
import json,shutil,subprocess,sys,tempfile
from pathlib import Path
from localization_inventory import validate_source_extensions,source_rows

ROOT=Path(__file__).resolve().parents[1]
results=[]
with tempfile.TemporaryDirectory(prefix='police-source-commit-') as temp:
    directory=Path(temp)/'interrupted'
    run=subprocess.run([sys.executable,str(ROOT/'scripts/prepare-extra-text-sources.py'),'--output',str(directory),'--fail-after-ui'],capture_output=True,text=True)
    assert run.returncode!=0 and 'Injected failure after UI source write' in run.stderr
    assert (directory/'ui-source.en.jsonl').is_file()
    assert not (directory/'code-source.en.jsonl').exists() and not (directory/'source-manifest.json').exists()
    try:validate_source_extensions(directory)
    except ValueError as error:
        assert str(error)=='Source extension commit manifest is missing'
        results.append({'case':'interruption-between-source-writes','status':'passed','rejection':str(error),'boundary':'real producer writes UI source, fails before code/manifest; consumer rejects the partial directory'})
    else:raise AssertionError('Partial source set accepted')
    complete=ROOT/'localization/assets/text/extensions'
    assert len(validate_source_extensions(complete))==2
    results.append({'case':'committed-source-positive-control','status':'passed','boundary':'actual completed two-file source export accepted'})
    damaged=Path(temp)/'damaged';shutil.copytree(complete,damaged)
    file=damaged/'code-source.en.jsonl';file.write_bytes(file.read_bytes()+b'\n')
    try:validate_source_extensions(damaged)
    except ValueError as error:
        assert str(error)=='Source extension file hash mismatch: code-source.en.jsonl'
        results.append({'case':'changed-file-after-manifest','status':'passed','rejection':str(error),'boundary':'manifest exists and UI file passes; changed code file is rejected'})
    else:raise AssertionError('Changed committed source accepted')
    rows=source_rows(ROOT/'localization/assets')
    assert len(rows)==10297 and len({r['uid'] for r in rows})==len(rows)
    results.append({'case':'combined-inventory-positive-control','status':'passed','occurrences':len(rows),'boundary':'main table plus both committed source extensions, no UID collision'})
(ROOT/'localization/checks/source-extension-commit-tests.json').write_text(json.dumps(results,indent=2)+'\n')
print(json.dumps({'passed':len(results),'translationOrRuntimeAcceptance':False}))
