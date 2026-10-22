#!/usr/bin/env python3
"""Stop only a verified task-owned game PID and reconcile protected profiles."""
import argparse
import hashlib
import json
import os
import signal
import subprocess
import time
from pathlib import Path

ROOT=Path(os.environ.get('POLICE_PROJECT_ROOT',str(Path(__file__).resolve().parents[1])))
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def snapshot(folder):
    return {str(p.relative_to(folder)):('symlink:'+os.readlink(p) if p.is_symlink() else sha(p))
            for p in sorted(folder.rglob('*')) if p.is_file() or p.is_symlink()} if folder.exists() else {}
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--run',type=Path,required=True)
parser.add_argument('--survivors-after-receipt', action='store_true',
                    help='Reconcile exact-path survivors into a new receipt without overwriting prior cleanup evidence')
args=parser.parse_args()
run=args.run.resolve();run.relative_to(ROOT/'localization/candidates')
receipt_name = 'survivor-cleanup-receipt.json' if args.survivors_after_receipt else 'cleanup-receipt.json'
assert not (run/receipt_name).exists(), 'Existing cleanup receipt must be reconciled'
if args.survivors_after_receipt:
    assert (run/'cleanup-receipt.json').is_file(), 'No earlier cleanup to reconcile'
e=json.loads((run/'evidence.json').read_text());pid=e['pid']
app=Path(e['app']);app.relative_to(run)
profile=Path(e['profile'])
assert profile.parent==Path.home()/'Library/Application Support/VNRevivalQA'
executable = str(app/'Contents/MacOS/Police')
def exact_app_pids():
    rows = subprocess.check_output(['ps','-axo','pid=,comm='],text=True).splitlines()
    return [int(parts[0]) for line in rows if len(parts := line.strip().split(None,1)) == 2 and parts[1] == executable]
query=subprocess.run(['ps','-p',str(pid),'-o','command='],text=True,capture_output=True)
if query.returncode==0:
    assert query.stdout.strip() == executable or query.stdout.strip().startswith(executable+' '), 'PID now belongs to another process'
stopped=[]
for owned_pid in exact_app_pids():
    # A timed-out macOS app attachment can leave a second task-owned process.
    # Match the complete canonical QA executable, never a process name/substr.
    actual=subprocess.check_output(['ps','-p',str(owned_pid),'-o','comm='],text=True).strip()
    assert actual == executable, 'Process identity changed before termination'
    os.kill(owned_pid,signal.SIGTERM);stopped.append(owned_pid)
    for _ in range(50):
        if subprocess.run(['ps','-p',str(owned_pid)],stdout=subprocess.DEVNULL).returncode: break
        time.sleep(.1)
    else: raise SystemExit('Verified task process did not stop; no broad termination attempted')
assert not exact_app_pids(), 'Exact-path task-owned survivor remains'
before=json.loads((run/'owner-profile-before.json').read_text())
checks=[]
for record in before['profiles']:
    current=snapshot(Path(record['path']))
    checks.append({'path':record['path'],'filesBefore':len(record['files']),'filesAfter':len(current),
                   'exact':current==record['files']})
qa=snapshot(profile)
receipt={'pid':pid,'signalSent':bool(stopped),'stoppedPids':stopped,'allExactPathProcessesStopped':True,'processStoppedVerified':True,
         'ownerProfiles':checks,'allOwnerProfilesExact':all(x['exact'] for x in checks),
         'qaProfile':str(profile),'qaProfileFiles':qa,'campaignSaveCreated':'Save.xml' in qa,
         'candidateSha256':e['candidateSha256'],'managedSha256':{p.name:sha(p) for p in (app/'Contents/Resources/Data/Managed').glob('*.dll') if p.name in ['Assembly-CSharp.dll','UnityEngine.dll','PoliceProbeBridge.dll','VnrFontRuntime.dll']}}
(run/receipt_name).write_text(json.dumps(receipt,indent=2)+'\n')
e['processStoppedVerified']=True;e['cleanupReceipt']=receipt_name
(run/'evidence.json').write_text(json.dumps(e,ensure_ascii=False,indent=2)+'\n')
print(json.dumps({k:receipt[k] for k in ['pid','processStoppedVerified','allOwnerProfilesExact','campaignSaveCreated']}))
if not receipt['allOwnerProfilesExact']: raise SystemExit('Owner profile difference recorded; inspect exact change')
