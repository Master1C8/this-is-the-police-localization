#!/usr/bin/env python3
"""Guarded seven-screen capture from a prepared isolated locale app.

No model calls, text generation, owner-save loads, publication or deployment.
"""
import argparse
import datetime
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import time

ROOT = Path(os.environ.get('POLICE_PROJECT_ROOT',str(Path(__file__).resolve().parents[2])))
SCRIPTS = Path(os.environ.get('POLICE_CAPTURE_HELPERS',str(ROOT/'scripts')))

def read(path):return json.loads(Path(path).read_text())
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def now():return datetime.datetime.now(datetime.timezone.utc).isoformat()
def write(path, value):Path(path).write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n')

def native_png_stats(path,resolution):
    decoded=subprocess.check_output([str(ROOT/'.venv-localization/bin/python'),'-c',
        'import json,sys;from PIL import Image;im=Image.open(sys.argv[1]);im.load();print(json.dumps({"rgbExtrema":im.convert("RGB").getextrema(),"size":im.size}))',str(path)],text=True)
    pixels=json.loads(decoded)
    if pixels['size']!=resolution:raise RuntimeError('Native capture resolution differs from recipe')
    if max(hi-lo for lo,hi in pixels['rgbExtrema'])<16:raise RuntimeError('Native capture is blank or nearly uniform; preserve raw frame and stop')
    return pixels

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--list',action='store_true')
    parser.add_argument('--locale',default='ru')
    parser.add_argument('--run',type=Path)
    parser.add_argument('--output',type=Path)
    args=parser.parse_args()
    recipe=read(Path(__file__).with_name('seven-screens.json'))
    if args.list:
        for screen in recipe['screens']:print(str(screen['order'])+' '+screen['slug'])
        return
    if not args.run or not args.output:parser.error('--run and --output are required')
    runtime_path=Path(os.environ.get('POLICE_CAPTURE_RUNTIME_MANIFEST',str(ROOT/'localization/runtime-locales.json')))
    runtime=read(runtime_path)['locales']
    if args.locale not in runtime:parser.error('Locale has no verified runtime adapter yet: '+args.locale)
    locale=runtime[args.locale];run=args.run.resolve();run.relative_to(ROOT/'localization/candidates')
    output=args.output.resolve();output.relative_to(ROOT)
    if output.exists():raise ValueError('Preserve existing capture/review outputs; use a new run directory')
    evidence=read(run/'evidence.json')
    if evidence['runtimeLocale']!=locale['runtimeLocale'] or not evidence['adapter']['disposableQABridge']:
        raise ValueError('Prepared app/runtime locale does not match the explicit catalog mapping')
    output.mkdir(parents=True);review=output/'review';review.mkdir();upload=output/'upload';upload.mkdir()
    report=dict(protocol=recipe['protocol'],startedAt=now(),runtimeLocale=locale['runtimeLocale'],runtimeValue=locale['runtimeValue'],publishingLocale=args.locale,mappingSource=str(runtime_path),mappingSha256=sha(runtime_path),controllerSnapshot=str(SCRIPTS),candidateSha256=evidence['candidateSha256'],preparedRun=str(run),sourceRecipeSha256=sha(Path(__file__).with_name('seven-screens.json')),captureMethod='Native Unity framebuffer via nonce-bound project-owned bridge; deterministic game-thread state/locale checks, no OS input, crop, annotation or resize.',adapterReason='Existing project-owned Unity bridge exposes exact source/state IDs and native capture; more deterministic than image-coordinate input for this game.',automatedResult='running',visualReview={'status':'pending','findings':[]},screens=[])
    write(review/'evidence.json',report)
    env=dict(os.environ,POLICE_CAPTURE_RUNTIME_VALUE=str(locale['runtimeValue']),POLICE_CAPTURE_PUBLISHING_LOCALE=args.locale)
    launched=False
    def command(value):
        result=subprocess.run(['/usr/bin/python3',str(SCRIPTS/'send-probe-command.py'),'--run',str(run),'--command',value],capture_output=True,text=True)
        with (review/'controller.log').open('a') as stream:stream.write(value+'\n'+result.stdout+result.stderr+'\n')
        if result.returncode:raise RuntimeError('Guarded command failed or has an unresolved outcome: '+value+'; '+result.stdout[-800:]+result.stderr[-500:])
        return json.loads(result.stdout)
    def state():
        command('protocol:state');text=(run/'qa-capture-state.txt').read_text();values={}
        for line in text.splitlines():
            if '=' in line:
                key,value=line.split('=',1)
                if key!='text':values[key]=value
        if int(values['runtimeValue'])!=locale['runtimeValue'] or values['locale']!=locale['runtimeLocale']:
            raise RuntimeError('Fresh active locale does not match requested mapping')
        return values,text
    def wait(stage,timeout=60):
        deadline=time.monotonic()+timeout;stable=0
        while time.monotonic()<deadline:
            values,text=state()
            if values['stage']==stage and values['ready']=='True':stable+=1
            else:stable=0
            if stable>=2:return values,text
            time.sleep(.4)
        raise TimeoutError('Expected native state did not become ready: '+stage)
    try:
        subprocess.run(['/usr/bin/python3',str(Path(__file__).with_name('session-guard.py'))],check=True,capture_output=True)
        result=subprocess.run(['/usr/bin/python3',str(SCRIPTS/'launch-ru-candidate-qa.py'),'--run',str(run),'--locale',args.locale],env=env,capture_output=True,text=True)
        (review/'launch.log').write_text(result.stdout+result.stderr)
        launched=bool(read(run/'evidence.json').get('pid'))
        if result.returncode:raise RuntimeError('Isolated launch rejected; inspect launch.log')
        deadline=time.monotonic()+75
        expected='Loaded Settings from file. Language: '+locale['runtimeLocale']
        while time.monotonic()<deadline:
            if (run/'Player.log').exists() and expected in (run/'Player.log').read_text(errors='replace'):break
            time.sleep(.4)
        else:raise TimeoutError('Exact locale load not observed')
        while time.monotonic()<deadline:
            command('snapshot');snapshot=(run/'qa-state.txt').read_text()
            values,text=state()
            if 'introPlaying=True' in snapshot and values.get('introSeekReady')=='True':break
            time.sleep(.4)
        else:raise TimeoutError('Initial native intro video not seek-ready')
        for screen in recipe['screens']:
            started=time.monotonic()
            actions=screen.get('commands',[[screen.get('command'),screen['stage']]])
            for action,stage in actions:command(action);wait(stage)
            filename=f"{args.locale}-{screen['order']:02}-{screen['slug']}.png"
            before,raw=state();(review/(filename+'.before.txt')).write_text(raw)
            capture=command('protocol:capture:'+filename)
            after,raw=state();(review/(filename+'.after.txt')).write_text(raw)
            if before['stage']!=after['stage'] or after['ready']!='True':raise RuntimeError('Screen changed during capture')
            artifact=capture['capture'];path=Path(artifact['path'])
            if sha(path)!=artifact['sha256']:raise RuntimeError('Captured PNG changed')
            pixels=native_png_stats(path,recipe['fixture']['resolution'])
            shutil.copyfile(path,upload/filename)
            report['screens'].append(dict(order=screen['order'],slug=screen['slug'],file=filename,sha256=artifact['sha256'],width=artifact['width'],height=artifact['height'],pixelCheck=pixels,state=after,seconds=round(time.monotonic()-started,3),sourceIds=screen.get('sourceIds',[]),automatedResult='pass',visualReview='pending'))
            write(review/'evidence.json',report)
            completed=len(report['screens']);total=len(recipe['screens'])
            print(f'[{completed}/{total} | {completed/total:.0%}] Captured '+filename,flush=True)
        report['automatedResult']='pass';report['result']='capture-pass-review-pending'
    except BaseException as error:
        report.update(automatedResult='fail',result='automated-fail',failure=type(error).__name__+': '+str(error))
        if launched:
            try:command('capture:native:ru-99-protocol-failure.png')
            except Exception as capture_error:report['failureCaptureError']=str(capture_error)
        raise
    finally:
        if launched:
            cleanup=subprocess.run(['/usr/bin/python3',str(SCRIPTS/'finish-ru-candidate-qa.py'),'--run',str(run)],capture_output=True,text=True)
            (review/'cleanup.log').write_text(cleanup.stdout+cleanup.stderr)
            report['cleanupPassed']=cleanup.returncode==0
            if cleanup.returncode==0:
                cleanup_evidence=read(run/'cleanup-receipt.json')
                report['cleanup']={k:cleanup_evidence[k] for k in ['allExactPathProcessesStopped','allOwnerProfilesExact','campaignSaveCreated']}
                # Remove the temporary hook only from the stopped isolated copy.
                app=Path(read(run/'evidence.json')['app']);managed=app/'Contents/Resources/Data/Managed'
                staging=read(run/'qa-staging.json');hook=staging['hook'];source=Path(staging['sourceRun']).resolve();source.relative_to(ROOT/'localization/candidates')
                release=Path(read(source/'evidence.json')['app'])/'Contents/Resources/Data/Managed/Assembly-CSharp.dll'
                if sha(managed/'Assembly-CSharp.dll')!=hook['outputAssemblySha256'] or sha(managed/'PoliceProbeBridge.dll')!=hook['bridgeSha256'] or sha(release)!=hook['releaseAssemblySha256']:
                    report['cleanupPassed']=False;report['temporaryHookRemoval']='identity mismatch; preserved'
                else:
                    shutil.copyfile(release,managed/'Assembly-CSharp.dll');(managed/'PoliceProbeBridge.dll').unlink();report['temporaryHookRemoval']='Removed from stopped disposable app; release payload and owner installation unchanged.'
        report['finishedAt']=now();report['elapsedSeconds']=round((datetime.datetime.fromisoformat(report['finishedAt'])-datetime.datetime.fromisoformat(report['startedAt'])).total_seconds(),3)
        write(review/'evidence.json',report)
    if not report.get('cleanupPassed'):raise RuntimeError('Capture cleanup verification failed')
    print('Seven native frames captured; visual review pending: '+str(output),flush=True)

if __name__=='__main__':main()
