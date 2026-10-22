#!/usr/bin/env python3
"""Verify repaired checkpoints and transfer the six-lane queue without restarting workers.

Default: read-only verification. --apply hands off only the exact coordinator,
preserves native requests and releases fresh locales after both repair proofs.
"""
import argparse
import datetime
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import signal
import subprocess
import time

ROOT = Path(__file__).resolve().parents[1]
RUN = ROOT / 'localization/multilingual'
CONTEXT = ROOT / 'localization/review/invest0031-invest0034-source-context.json'
CONTEXT_SHA = '82ba30ed2fc22ebd8b6a5e7f10a5e4f10f8bc84d3c803c530d9db832e86c48ea'

def read(path):
    return json.loads(path.read_text())

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def write(path, value):
    temporary = path.with_suffix('.resolution.tmp')
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')
    temporary.replace(path)

def processes():
    raw = subprocess.check_output(['ps', '-axo', 'pid=,command='], text=True)
    return {int(p[0]): p[1] for line in raw.splitlines()
            if len(p := line.strip().split(None, 1)) == 2}

def proof(state, capacity_recovery=False):
    assert not any(t['status'] == 'needs-attention' and not (capacity_recovery and loc == 'ro')
                   for loc, t in state['tasks'].items()), 'An existing locale still has a blocker'
    if capacity_recovery:
        task = state['tasks']['ro']
        assert task['status'] == 'needs-attention' and not task.get('workerPid'), 'Romanian request is active/not terminal; never duplicate it'
        assert not task.get('launchOverrides'), 'Scoped compaction recovery was already attempted; reconcile instead of repeating'
        events = Path(task['activeAttempt']) / 'events.jsonl'
        with events.open('rb') as stream:
            stream.seek(max(0, events.stat().st_size - 8192))
            terminal = json.loads(stream.read().decode().splitlines()[-1])
        assert terminal['type'] == 'turn.failed'
        assert terminal['error']['message'] == 'Error running remote compact task: Selected model is at capacity. Please try a different model.'
        capacity = read(RUN / 'ro-compaction-recovery-20261022.json')
        assert capacity['failedAttempt'] == task['activeAttempt'] and capacity['eventsSha256'] == sha(events)
        assert capacity['sessionId'] == task['sessionId']
        assert capacity['requestedThreshold'] == 90000 < capacity['reportedModelContextWindow']
    version = state['executionVersion']
    revision = RUN / 'revisions' / version
    manifest = read(revision / 'revision.json')
    assert manifest['concurrency'] == 6
    for path, fingerprint in manifest['files'].items():
        assert sha(Path(path)) == fingerprint, 'Frozen dependency changed: ' + path
    assert sha(CONTEXT) == CONTEXT_SHA, 'Source adjudication changed'
    clarification = read(CONTEXT)
    assert sha(RUN / 'source.en.jsonl') == clarification['sourceSha256']
    assert sha(Path(clarification['mapPath'])) == clarification['mapSha256']
    for case in clarification['cases'].values():
        for image in case['inspectedImages']:
            assert sha(Path(image['path'])) == image['sha256']
    spec = importlib.util.spec_from_file_location('verified_context', revision / 'localization_context.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    result = {}
    for locale, minimum in [('ro', 7536), ('fil', 2551)]:
        task = state['tasks'][locale]
        allowed = ['running', 'queued', 'draft-finished-awaiting-editorial']
        if capacity_recovery and locale == 'ro':
            allowed.append('needs-attention')
        assert task['status'] in allowed, locale + ': repair not running/complete'
        progress, _ = module.committed_targets(RUN, locale)
        assert progress['translatedDistinctKeys'] > minimum, locale + ': no new committed translations after repair'
        packet = module.packet(RUN, locale)
        assert packet['phase'] == 'ordinary-translation', locale + ': special-scene gate remains closed'
        gate = RUN / 'locales' / locale / 'special-scene-gate.json'
        assert not read(gate).get('blockers'), locale + ': explicit gate blockers remain'
        result[locale] = dict(sessionId=task['sessionId'], activeAttempt=task['activeAttempt'],
                              translatedKeys=progress['translatedDistinctKeys'], gateSha256=sha(gate),
                              progressSha256=sha(RUN / 'locales' / locale / 'progress.json'))
    return revision, result

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--capacity-recovery', action='store_true', help='One evidence-bound Romanian compaction recovery through immutable v19')
    args = parser.parse_args()
    state = read(RUN / 'execution.json')
    assert state['status'] == 'running'
    revision, proofs = proof(state, args.capacity_recovery)
    target_revision = RUN / 'revisions/context-reuse-v19' if args.capacity_recovery else revision
    if args.capacity_recovery:
        manifest = read(target_revision / 'revision.json')
        assert manifest['concurrency'] == 6 and manifest['model'] == 'gpt-6.1-sol'
        for path, fingerprint in manifest['files'].items():
            assert sha(Path(path)) == fingerprint, 'Replacement snapshot dependency changed: ' + path
    if not args.apply:
        print(json.dumps(dict(status='compaction-recovery-ready' if args.capacity_recovery else 'both-repairs-verified', proofs=proofs)))
        return
    if not args.capacity_recovery:
        assert all(not state['tasks'][locale].get('repairResolution') for locale in ['ro', 'fil']), 'This incident was already handed off; reconcile its receipt instead of restarting again'
    old_pid = state['pid']
    live = processes()
    command = live.get(old_pid, '')
    assert str(revision / 'localization-cli.py') + ' resume' in command, 'Coordinator identity mismatch'
    stamp = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
    receipt = RUN / ('blocker-resolution-' + stamp + '.json')
    original_control = read(RUN / 'control.json')
    evidence = dict(recordedAt=stamp, status='handoff-intent', originalControl=original_control,
                    oldCoordinatorPid=old_pid, oldCoordinatorCommand=command,
                    proofs=proofs, sourceContext=str(CONTEXT), sourceContextSha256=CONTEXT_SHA,
                    capacityRecovery=args.capacity_recovery, targetRevision=str(target_revision),
                    scope='Clear verified repair holds; retain sessions and all original work.')
    write(receipt, evidence)
    (RUN / ('execution.before-resolution-' + stamp + '.json')).write_bytes((RUN / 'execution.json').read_bytes())
    write(RUN / 'control.json', dict(dispatchEnabled=False, allowNewLocales=False,
          reason='Verified repair checkpoint handoff; preserve all current model requests.', updatedAt=stamp))
    # This signal targets only the verified local coordinator, never a worker or server.
    assert processes().get(old_pid) == command
    os.kill(old_pid, signal.SIGTERM)
    for _ in range(100):
        current = processes().get(old_pid)
        if current is None or '<defunct>' in current:
            break
        assert current == command, 'Coordinator PID reused'
        time.sleep(.1)
    else:
        raise RuntimeError('Coordinator still live; dispatch remains held, no duplicate launch')
    state = read(RUN / 'execution.json')
    assert state['pid'] == old_pid
    # A native worker may be between artifact writes and the progress commit.
    # Wait for a verifiable checkpoint; never dispatch against a partial commit.
    for retry in range(20):
        try:
            revision, proofs = proof(state, args.capacity_recovery)
            break
        except (AssertionError, ValueError, FileNotFoundError):
            if retry == 19:
                raise
            time.sleep(.5)
    live = processes()
    workers = {}
    for locale, task in state['tasks'].items():
        if not task.get('workerPid'):
            continue
        attempt = Path(task['activeAttempt'])
        launch = read(attempt / 'launch.json')
        worker_command = live.get(task['workerPid'])
        if worker_command:
            assert launch['command'][0] in worker_command and str(attempt / 'result.txt') in worker_command
            assert not launch.get('sessionId') or launch['sessionId'] in worker_command
        else:
            # Reconcile its terminal events through the normal coordinator adoption path.
            worker_command = ' '.join(launch['command'])
        workers[locale] = dict(pid=task['workerPid'], command=worker_command,
                              attempt=str(attempt), sessionId=task.get('sessionId'))
    evidence.update(status='handoff-prepared', proofs=proofs, workers=workers)
    write(receipt, evidence)
    old_handoff = RUN / 'coordinator-handoff.json'
    if old_handoff.exists():
        backup = RUN / ('coordinator-handoff.before-' + stamp + '.json')
        backup.write_bytes(old_handoff.read_bytes())
    write(old_handoff, evidence)
    for locale in ['ro', 'fil']:
        state['tasks'][locale]['repairPending'] = False
        state['tasks'][locale]['repairResolution'] = str(receipt)
        state['tasks'][locale].pop('repairReason', None)
    if args.capacity_recovery:
        state['tasks']['ro'].update(status='queued', repairPending=True,
            launchOverrides={'autoCompactTokenLimit': 90000},
            repairReason='The prior turn ended specifically in remote automatic compaction capacity failure, not a language/source defect. This immutable launcher raises only this locale session auto-compaction trigger from60000 to90000 within its reported475000 context window, to finish the remaining388 keys. Same model/session/reasoning, no fresh initialization, no manual/glossary rereads, no source or accepted wording reset. Reconcile any uncommitted authored intent first and finish bounded packets with genuine review. This is one changed-configuration recovery, not permission for repeated unchanged retries or a model switch.')
    for locale, task in state['tasks'].items():
        if task['status'] in ['queued', 'dispatch-held'] and not task.get('sessionId'):
            task['repairReason'] = (
                'Shared original-source clarification for INVEST0031/INVEST0034: ' + str(CONTEXT)
                + ' SHA256 ' + CONTEXT_SHA + '. Read the two bounded cases once when relevant and retain the decisions. '
                'Preserve original white-jeep/cross text and shank-as-blade text, original images and native orders/arrests. '
                'Do not change target facts to match one image. Known original color/unpictured-action limitations are documented; '
                'they do not require a new localized solution or claim final runtime acceptance. Author/review your own locale decisions. '
                'Do not reread unchanged instructions or glossaries between packets.')
    state['status'] = 'handoff-ready'
    write(RUN / 'execution.json', state)
    write(RUN / 'control.json', dict(dispatchEnabled=True, allowNewLocales=not args.capacity_recovery,
          reason='Scoped Romanian compaction repair; fresh locales held until its completion.' if args.capacity_recovery else 'Both original blockers verified closed through new committed ordinary translations; six lanes authorized.', updatedAt=stamp))
    log = (RUN / ('coordinator-repaired-' + stamp + '.log')).open('ab')
    child = subprocess.Popen(['/usr/bin/python3', str(target_revision / 'localization-cli.py'), 'resume'],
                             stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT,
                             start_new_session=True, cwd=ROOT)
    evidence.update(status='replacement-coordinator-submitted', newCoordinatorPid=child.pid)
    write(receipt, evidence)
    print(json.dumps(dict(coordinatorPid=child.pid, preservedWorkers=list(workers), receipt=str(receipt))))

if __name__ == '__main__':
    main()
