#!/usr/bin/env python3
"""Launch one verified disposable candidate with an exclusive QA profile."""
import argparse
import hashlib
import json
import os
import re
import subprocess
import uuid
from pathlib import Path

ROOT = Path(os.environ.get('POLICE_PROJECT_ROOT',str(Path(__file__).resolve().parents[1])))

def sha(path):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda:stream.read(1024*1024),b''):
            digest.update(block)
    return digest.hexdigest()

def snapshot(folder):
    return {str(path.relative_to(folder)):('symlink:'+os.readlink(path) if path.is_symlink() else sha(path))
            for path in sorted(folder.rglob('*')) if path.is_file() or path.is_symlink()} if folder.exists() else {}

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--run',type=Path,required=True)
parser.add_argument('--locale',default='ru')
parser.add_argument('--source-baseline', action='store_true')
parser.add_argument('--extended-english-control', action='store_true')
args = parser.parse_args()
run = args.run.resolve()
run.relative_to(ROOT/'localization/candidates')
evidence_path = run/'evidence.json'
evidence = json.loads(evidence_path.read_text())
if (run/'extensions-intent.json').exists():
    assert (run/'extensions-evidence.json').is_file(), 'Incomplete extension staging cannot be launched'
if (run/'font-runtime-intent.json').exists():
    assert (run/'font-runtime-staging.json').is_file(), 'Incomplete font runtime staging cannot be launched'
catalog=json.loads(Path(os.environ.get('POLICE_CAPTURE_RUNTIME_MANIFEST',str(ROOT/'localization/runtime-locales.json'))).read_text())['locales']
assert args.locale in catalog, 'Locale runtime adapter is not prepared'
locale=catalog[args.locale]
candidate=locale.get('candidatePath','localization/ru/text.ru.draft.jsonl' if args.locale=='ru' else None)
assert candidate, 'Runtime locale must declare its canonical candidatePath'
candidate_path=(ROOT/candidate).resolve();candidate_path.relative_to(ROOT)
assert evidence['candidateSha256']==sha(candidate_path)
assert not (args.source_baseline and args.extended_english_control)
if args.source_baseline:
    assert evidence['runtimeLocale']=='English'
    assert evidence['controlKind']=='unmodified-source-english-with-single-disposable-hook'
    assert evidence['patchedSha256']=='79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c'
elif args.extended_english_control:
    assert evidence['runtimeLocale']=='English'
    assert evidence['controlKind']=='localized-assets-english-with-single-disposable-hook'
else:
    assert evidence['runtimeLocale']==locale['runtimeLocale']
assert evidence['allEightOriginalLanguageSlotsExact']
app = Path(evidence['app'])
app.relative_to(run)
data = app/'Contents/Resources/Data'
if evidence.get('qaGlobalGameManagersSha256'):
    assert sha(data/'globalgamemanagers')==evidence['qaGlobalGameManagersSha256'], 'QA isolation/engine settings changed'
assert sha(data/'resources.assets')==evidence['patchedSha256']
for record in evidence['adapter']['files']:
    assert sha(data/'Managed'/record['path'])==record['outputSha256']
if evidence['adapter'].get('disposableQABridge'):
    assert sha(data/'Managed/PoliceProbeBridge.dll')==evidence['adapter']['qaBridgeSha256']
else:
    assert not (data/'Managed/PoliceProbeBridge.dll').exists()
    assert evidence['adapter'].get('qaBridgeSha256') is None
profile = Path(evidence['profile'])
assert profile.parent==Path.home()/'Library/Application Support/VNRevivalQA'
assert re.fullmatch(r'PoliceRUProbe[A-Za-z0-9_-]+',profile.name)
assert profile.parent.is_dir() and not profile.parent.is_symlink()
resume = evidence.get('resumeProfile')
if resume:
    previous = Path(resume['previousRun'])
    previous.relative_to(ROOT/'localization/candidates')
    previous_evidence = json.loads((previous/'evidence.json').read_text())
    cleanup_path = previous/previous_evidence['cleanupReceipt']
    assert sha(cleanup_path)==resume['cleanupSha256']
    cleanup = json.loads(cleanup_path.read_text())
    assert cleanup['allExactPathProcessesStopped'] and cleanup['allOwnerProfilesExact']
    assert Path(previous_evidence['profile'])==profile and not profile.is_symlink()
    assert snapshot(profile)==resume['expectedFiles']==cleanup['qaProfileFiles'], 'QA profile changed since verified shutdown'
    assert (profile/'Settings.xml').read_bytes()==(run/'Settings.xml').read_bytes(), 'Persisted settings mismatch'
else:
    assert not profile.exists() and not profile.is_symlink(), 'Reconcile existing QA profile before reuse'
assert not (run/'launch-intent.json').exists(), 'Reconcile prior submission outcome before retrying'
processes = subprocess.check_output(['ps','-axo','comm='],text=True).splitlines()
assert not any(command.strip().endswith('/Contents/MacOS/Police') for command in processes), 'A game session is already running'
owners = [Path.home()/'Library/Application Support'/name for name in
          ['unity.Weappy.This Is The Police','Weappy/This Is The Police']]
owner_before = [{'path':str(folder),'files':snapshot(folder)} for folder in owners]
(run/'owner-profile-before.json').write_text(json.dumps({'schemaVersion':2,'profiles':owner_before,
    'policy':'Protect legacy flat Unity profile and newer nested profile. Empty nested directory does not establish absence of owner saves.'},indent=2)+'\n')
(run/'build-evidence.json').write_bytes(evidence_path.read_bytes())
intent={'id':uuid.uuid4().hex,'app':str(app),'profile':str(profile),'candidateSha256':evidence['candidateSha256'],'ownerProfileManifestSha256':sha(run/'owner-profile-before.json')}
(run/'launch-intent.json').write_text(json.dumps(intent,indent=2)+'\n')
if not resume:
    profile.mkdir()
    with (profile/'Settings.xml').open('xb') as stream:
        stream.write((run/'Settings.xml').read_bytes())
(run/'raw').mkdir()
env=dict(os.environ,POLICE_PROBE_DIR=str(run))
if os.environ.get('POLICE_QA_ACTIVITY_DYLIB'):
    activity=Path(os.environ['POLICE_QA_ACTIVITY_DYLIB']).resolve();activity.relative_to(ROOT/'localization/probes')
    assert sha(activity)==os.environ['POLICE_QA_ACTIVITY_SHA256'] and activity.name=='ProcessActivity.dylib'
    assert not env.get('DYLD_INSERT_LIBRARIES'), 'Do not combine an unknown injected runtime'
    env['DYLD_INSERT_LIBRARIES']=str(activity)
    intent['processActivity']={'path':str(activity),'sha256':sha(activity),'sourceSha256':sha(activity.with_suffix('.m')),'scope':'Only this disposable process; no UI focus or persistent/system sleep preference'}
    (run/'launch-intent.json').write_text(json.dumps(intent,indent=2)+'\n')
command=[str(app/'Contents/MacOS/Police'),'-logFile',str(run/'Player.log'),'-screen-fullscreen','0','-screen-width','1440','-screen-height','900']
with (run/'native-console.log').open('xb') as log:
    process=subprocess.Popen(command,cwd=run,env=env,stdin=subprocess.DEVNULL,stdout=log,stderr=log,start_new_session=True)
actual=subprocess.check_output(['ps','-p',str(process.pid),'-o','command='],text=True).strip()
assert actual.startswith(command[0]+' '),'Unexpected launched process identity'
evidence.update(pid=process.pid,profilePrepared=True,launchIntentId=intent['id'],runtime='launched; state/rendering not verified',processStoppedVerified=False)
evidence_path.write_text(json.dumps(evidence,ensure_ascii=False,indent=2)+'\n')
print(json.dumps({'pid':process.pid,'profile':str(profile),'runtime':'launched; verification pending'}))
