#!/usr/bin/env python3
"""Prepare a unique disposable app and run the shared seven-screen protocol."""
import argparse
import datetime
import json
from pathlib import Path
import subprocess
import os
import hashlib
import shutil

ROOT=Path(__file__).resolve().parents[2]
DOTNET=Path('/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/dotnet')

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--locale',default='ru')
    p.add_argument('--output',type=Path)
    p.add_argument('--source-run',type=Path)
    p.add_argument('--list',action='store_true')
    p.add_argument('--rtl-layout-contracts',action='store_true')
    args=p.parse_args()
    if args.list:
        subprocess.run(['/usr/bin/python3',str(Path(__file__).with_name('run-capture-protocol.py')),'--list'],check=True);return
    if not args.output:p.error('--output is required')
    runtime_manifest=Path(os.environ.get('POLICE_CAPTURE_RUNTIME_MANIFEST',str(ROOT/'localization/runtime-locales.json'))).resolve()
    runtime_manifest.relative_to(ROOT)
    catalog=json.loads(runtime_manifest.read_text())['locales']
    if args.locale not in catalog:p.error('No installed/verified runtime adapter for '+args.locale+'; text draft alone is insufficient')
    config=catalog[args.locale]
    if not config.get('qaSourceRun') or not config.get('candidatePath'):p.error('Locale identity is registered but its game package is not prepared: '+args.locale)
    source=(args.source_run or ROOT/config['qaSourceRun']).resolve();source.relative_to(ROOT/'localization/candidates')
    output=args.output.resolve();output.relative_to(ROOT)
    if output.exists():p.error('Output exists; preserve the evidence and use a new directory')
    # No UI or prepared-profile mutation before current-user console and game inventory checks.
    subprocess.run(['/usr/bin/python3',str(Path(__file__).with_name('session-guard.py'))],check=True)
    commands=subprocess.check_output(['ps','-axo','comm='],text=True).splitlines()
    if any(x.strip().endswith('/Contents/MacOS/Police') for x in commands):p.error('A game session already runs; do not attach or replace it')
    evidence=json.loads((source/'evidence.json').read_text())
    if evidence['runtimeLocale']!=config['runtimeLocale'] or evidence['adapter']['disposableQABridge']:p.error('Expected a matching unhooked locale package')
    stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
    controller=ROOT/'localization/probes'/('seven-screen-controller-'+stamp);controller.mkdir()
    helpers=[ROOT/'scripts'/name for name in ['send-probe-command.py','launch-ru-candidate-qa.py','finish-ru-candidate-qa.py']]
    helpers += [Path(__file__).with_name(name) for name in ['run-capture-protocol.py','session-guard.py','seven-screens.json']]
    helpers += [Path(__file__)]
    for path in helpers:shutil.copyfile(path,controller/path.name)
    shutil.copyfile(runtime_manifest,controller/'runtime-locales.json')
    snapshot={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in controller.iterdir() if p.is_file()}
    (controller/'snapshot.json').write_text(json.dumps(snapshot,indent=2)+'\n')
    bridge=ROOT/'localization/probes'/('seven-screen-bridge-'+stamp)
    hook=ROOT/'localization/probes'/('seven-screen-hook-'+stamp)
    run=ROOT/'localization/candidates'/('seven-screen-'+args.locale+'-'+stamp)
    env=dict(os.environ,DOTNET_ROOT=str(DOTNET.parent))
    subprocess.run([str(DOTNET),'build',str(ROOT/'scripts/qa-hook-adapter/QaHookAdapter.csproj'),'--no-restore','--nologo','-v:q'],env=env,check=True)
    subprocess.run([str(ROOT/'.venv-localization/bin/python'),str(ROOT/'scripts/build-extension-contract-bridge.py'),'--fixtures',str(ROOT/'localization/probes/qa-bridge-vizor-errors-20261022-04/fixtures.json'),'--output',str(bridge)],env=env,check=True)
    shutil.copyfile(Path(__file__).with_name('ProcessActivity.m'),bridge/'ProcessActivity.m')
    activity=bridge/'ProcessActivity.dylib'
    subprocess.run(['/usr/bin/clang','-arch','x86_64','-dynamiclib','-fobjc-arc','-framework','Foundation',str(bridge/'ProcessActivity.m'),'-o',str(activity)],check=True)
    assembly=Path(evidence['app'])/'Contents/Resources/Data/Managed/Assembly-CSharp.dll'
    assembly_record=next(x for x in evidence['adapter']['files'] if x['path']=='Assembly-CSharp.dll')
    expected=assembly_record['outputSha256']
    if hashlib.sha256(assembly.read_bytes()).hexdigest()!=expected:raise ValueError('Prepared release assembly differs from its verified manifest')
    subprocess.run([str(DOTNET),str(ROOT/'scripts/qa-hook-adapter/bin/Debug/net8.0/QaHookAdapter.dll'),str(assembly),str(bridge/'PoliceProbeBridge.dll'),str(hook),'--expected-assembly-sha256',expected],env=env,check=True)
    subprocess.run([str(ROOT/'.venv-localization/bin/python'),str(ROOT/'scripts/stage-current-qa-hook.py'),'--source-run',str(source),'--hook',str(hook),'--output',str(run),'--locale',args.locale,'--offline-storefront','--profile-name','PoliceRUProbeSevenScreens'+stamp],env=env,check=True)
    capture_env=dict(env,POLICE_PROJECT_ROOT=str(ROOT),POLICE_CAPTURE_HELPERS=str(controller),POLICE_CAPTURE_RUNTIME_MANIFEST=str(controller/'runtime-locales.json'),POLICE_QA_ACTIVITY_DYLIB=str(activity),POLICE_QA_ACTIVITY_SHA256=hashlib.sha256(activity.read_bytes()).hexdigest())
    capture_args=['/usr/bin/python3',str(controller/'run-capture-protocol.py'),'--locale',args.locale,'--run',str(run),'--output',str(output)]
    if args.rtl_layout_contracts:capture_args.append('--rtl-layout-contracts')
    subprocess.run(capture_args,env=capture_env,check=True)

if __name__=='__main__':main()
