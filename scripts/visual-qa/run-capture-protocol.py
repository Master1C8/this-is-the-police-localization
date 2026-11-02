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
    parser.add_argument('--rtl-layout-contracts',action='store_true')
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
    if evidence.get('offlineStorefront'):report['offlineStorefront']=evidence['offlineStorefront']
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
        if os.environ.get('POLICE_QA_ACTIVITY_DYLIB'):
            activity_marker=run/'qa-process-activity.txt';activity_deadline=time.monotonic()+180
            while time.monotonic()<activity_deadline and not activity_marker.exists():
                try:os.kill(read(run/'evidence.json')['pid'],0)
                except ProcessLookupError:raise RuntimeError('Owned game exited during native helper initialization')
                time.sleep(.2)
            if not activity_marker.exists():raise RuntimeError('Native process activity helper did not initialize; constructorEntered='+str((run/'qa-process-activity-entered.txt').exists()))
            activity=dict(line.split('=',1) for line in activity_marker.read_text().splitlines() if '=' in line)
            if activity.get('activityActive')!='True' or activity.get('pid')!=str(read(run/'evidence.json')['pid']):raise RuntimeError('Process activity token identity mismatch')
            report['processActivity']=activity;(review/'qa-process-activity.txt').write_bytes(activity_marker.read_bytes())
        # Cold Unity/Rosetta startup can exceed75s while translation/font work
        # continues. Bound startup separately from scene navigation and stop
        # immediately if the exact owned process exits.
        startup=time.monotonic();deadline=startup+180
        expected='Loaded Settings from file. Language: '+locale['runtimeLocale']
        while time.monotonic()<deadline:
            marker=run/'qa-runtime-ready.txt'
            if marker.exists():
                boot=dict(line.split('=',1) for line in marker.read_text().splitlines() if '=' in line)
                if boot.get('scene')=='MainMenu' and (boot.get('locale')!=locale['runtimeLocale'] or boot.get('runtimeValue')!=str(locale['runtimeValue'])):
                    report['rejectedBootstrap']=boot
                    (review/'qa-runtime-ready.txt').write_bytes(marker.read_bytes())
                    raise RuntimeError('Native settings rejected the locale and reached MainMenu in another language; inspect Player.log, do not wait or capture')
                if boot.get('locale')==locale['runtimeLocale'] and boot.get('runtimeValue')==str(locale['runtimeValue']):
                    if boot.get('culture')!=locale['culture']:raise RuntimeError('Native culture differs from configured locale')
                    report['bootstrap']=dict(boot,source='Fresh game-thread marker; independent of buffered Unity log',logLocaleAlreadyFlushed=(run/'Player.log').exists() and expected in (run/'Player.log').read_text(errors='replace'))
                    (review/'qa-runtime-ready.txt').write_bytes(marker.read_bytes());break
            try:os.kill(read(run/'evidence.json')['pid'],0)
            except ProcessLookupError:raise RuntimeError('Owned game exited before loading its exact locale')
            time.sleep(.4)
        else:raise TimeoutError('Exact locale load not observed within180s; inspect the native startup boundary')
        report['startupLocaleLoadSeconds']=round(time.monotonic()-startup,3)
        deadline=time.monotonic()+75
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
            if screen['stage']=='shift':
                command('protocol:test-pause-guard')
                wait('shift')
                check=read(run/'qa-pause-guard-test.json')
                check['positiveControl']='same populated shift ready after native menu fully disappeared'
                write(review/'pause-guard-test.json',check)
                report['pauseGuardTestSha256']=sha(review/'pause-guard-test.json')
            filename=f"{args.locale}-{screen['order']:02}-{screen['slug']}.png"
            before,raw=state();(review/(filename+'.before.txt')).write_text(raw)
            capture=command('protocol:capture:'+filename)
            after,raw=state();(review/(filename+'.after.txt')).write_text(raw)
            glyphs=run/(filename+'.glyphs.tsv')
            if glyphs.exists():shutil.copyfile(glyphs,review/glyphs.name)
            if before['stage']!=after['stage'] or after['ready']!='True':raise RuntimeError('Screen changed during capture')
            artifact=capture['capture'];path=Path(artifact['path'])
            if sha(path)!=artifact['sha256']:raise RuntimeError('Captured PNG changed')
            pixels=native_png_stats(path,recipe['fixture']['resolution'])
            shutil.copyfile(path,upload/filename)
            report['screens'].append(dict(order=screen['order'],slug=screen['slug'],file=filename,sha256=artifact['sha256'],width=artifact['width'],height=artifact['height'],pixelCheck=pixels,state=after,seconds=round(time.monotonic()-started,3),sourceIds=screen.get('sourceIds',[]),automatedResult='pass',visualReview='pending'))
            write(review/'evidence.json',report)
            completed=len(report['screens']);total=len(recipe['screens'])
            print(f'[{completed}/{total} | {completed/total:.0%}] Captured '+filename,flush=True)
            if args.rtl_layout_contracts and screen['stage']=='menu':
                command('direction:layout-contracts')
                check=read(run/'qa-layout-contracts.json')
                if check['status']!='pass' or check['nativeLanguages']!=8:raise RuntimeError('Native layout contracts failed')
                for name in ['qa-layout-contracts.json','qa-layout-contracts.tsv']:shutil.copyfile(run/name,review/name)
                report['nativeLayoutContracts']=check
        report['automatedResult']='pass';report['result']='capture-pass-review-pending'
    except BaseException as error:
        report.update(automatedResult='fail',result='automated-fail',failure=type(error).__name__+': '+str(error))
        if launched and 'unresolved outcome' not in str(error):
            try:
                failure_capture=command('capture:native:'+args.locale+'-99-protocol-failure.png')['capture']
                shutil.copyfile(failure_capture['path'],review/(args.locale+'-99-protocol-failure.png'));report['failureFrame']=failure_capture
            except Exception as capture_error:report['failureCaptureError']=str(capture_error)
        raise
    finally:
        for name in ['opening-observation.tsv','qa-opening-fixture.txt','qa-unmapped-script-spans.txt']:
            if (run/name).exists():shutil.copyfile(run/name,review/name)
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
                offline=read(run/'evidence.json').get('offlineStorefront')
                if offline:
                    for record in offline['movedFiles']:
                        held=Path(record['heldPath']);held.relative_to(run/'offline-storefront');target=app/record['appRelativePath'];target.relative_to(app)
                        if target.exists() or sha(held)!=record['sha256']:raise RuntimeError('Offline SDK restoration identity mismatch; preserved')
                        held.rename(target)
                    report['offlineStorefrontRestored']=True
        report['finishedAt']=now();report['elapsedSeconds']=round((datetime.datetime.fromisoformat(report['finishedAt'])-datetime.datetime.fromisoformat(report['startedAt'])).total_seconds(),3)
        write(review/'evidence.json',report)
    if not report.get('cleanupPassed'):raise RuntimeError('Capture cleanup verification failed')
    print('Seven native frames captured; visual review pending: '+str(output),flush=True)

if __name__=='__main__':main()
