#!/usr/bin/env python3
"""Reconcile an interrupted workstation run without duplicating surviving requests.

No model calls are made here. After verified absence and checkpoint validation,
the existing immutable coordinators can resume the exact stored session IDs.
"""
import argparse
import contextlib
import datetime
import fcntl
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path('/Users/antonkrutov/Desktop/This is police')
RUN = ROOT / 'localization/multilingual'
BASE = RUN / 'finalization'


def read(path):
    return json.loads(Path(path).read_text())


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def write(path, value):
    path = Path(path)
    temporary = path.with_name(path.name + '.recovery.tmp')
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')
    temporary.replace(path)


def module(name, path):
    sys.path.insert(0, str(path.parent))
    spec = importlib.util.spec_from_file_location(name, path)
    result = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(result)
    return result


def inventory():
    result = subprocess.run(['ps', '-axo', 'pid=,ppid=,command='], capture_output=True, text=True, check=True)
    return {int(parts[0]): (int(parts[1]), parts[2]) for line in result.stdout.splitlines()
            if len(parts := line.strip().split(None, 2)) == 3}


def require_absent(processes, run=RUN):
    """Process identity, not an old numeric PID or observer state, owns the work."""
    for pid, (_, command) in processes.items():
        coordinator = str(run) in command and any(x in command for x in
            ('localization-cli.py resume', 'finalize-localizations.py run', 'monitor-tooling-'))
        worker = 'codex exec ' in command and str(run) in command and '/result.txt' in command
        if coordinator or worker:
            raise ValueError(f'Task-owned process survives: {pid}; reconcile it, do not resubmit')


def interrupted_record(task, reader, delta, at, phase=None):
    attempt = Path(task['activeAttempt'])
    launch = read(attempt / 'launch.json')
    events = attempt / 'events.jsonl'
    ids, terminals = set(), []
    for line in events.read_text().splitlines():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        if event.get('type') == 'thread.started':
            ids.add(event['thread_id'])
        if event.get('type') in ('turn.completed', 'turn.failed'):
            terminals.append(event)
    session = task['sessions'][phase] if phase else task['sessionId']
    if ids != {session} or (launch.get('sessionId') and launch['sessionId'] != session):
        raise ValueError('Interrupted request has missing/conflicting exact session identity')
    if terminals or (attempt / 'result.txt').exists():
        raise ValueError('Terminal request needs result reconciliation rather than interruption replay')
    after = reader(session)
    before = launch['usageBefore'] if phase else launch['sessionUsageBefore']
    record = {'sessionId': session, 'status': 'interrupted-by-workstation-restart',
        'outcome': 'Partial work retained; exact same session queued after verified process absence',
        'attempt': str(attempt) if phase else int(attempt.name), 'finishedAt': at,
        'exitCode': None, 'usage': delta(before, after), 'sessionUsageBefore': before,
        'sessionUsageAfter': after, 'events': str(events), 'eventsSha256': sha(events),
        'model': 'gpt-6.1-sol', 'reasoning': 'medium',
        'measurementLimits': 'Own-session cumulative delta once; unknown unrecorded tail. Cache/reasoning are subsets.'}
    if phase:
        record['phase'] = phase
    else:
        record['threadId'] = session
    return record


def recover(apply=False):
    with contextlib.ExitStack() as stack:
        for path in (RUN / 'execution.lock', RUN / 'monitor.lock', BASE / 'coordinator.lock'):
            handle = stack.enter_context(path.open('a+'))
            fcntl.flock(handle, fcntl.LOCK_EX | fcntl.LOCK_NB)
        processes = inventory()
        require_absent(processes)
        draft = read(RUN / 'execution.json')
        editorial = read(BASE / 'state.json')
        if draft['status'] != 'running' or editorial['status'] != 'running':
            raise ValueError('This recovery requires the original interrupted running checkpoints')
        if editorial.get('alerts'):
            raise ValueError('Existing editorial guard must be resolved, never silently cleared')
        revision = RUN / 'revisions' / draft['executionVersion']
        runner = module('restart_draft_runner', revision / 'localization-cli.py')
        runner.verify_revision()
        finalizer = module('restart_editorial_runner', BASE / 'editorial-v1/finalize-localizations.py')
        finalizer.verified_manifest()
        context = module('restart_context', revision / 'localization_context.py')
        stamp = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
        at = datetime.datetime.now(datetime.timezone.utc).isoformat()
        receipts = []
        for locale, task in draft['tasks'].items():
            context.committed_targets(RUN, locale)
            if task.get('status') != 'running':
                continue
            record = interrupted_record(task, runner.session_usage, runner.usage_delta, at)
            if any(a.get('attempt') == record['attempt'] for a in task.get('attempts', [])):
                raise ValueError('Attempt already accounted; do not count twice')
            record['locale'] = locale
            task.setdefault('attempts', []).append(record)
            task.update(status='queued', workerPid=None,
                repairReason='Owner-authorized workstation-restart recovery: previous exact PID/request is absent. Preserve and reconcile any interrupted authored batch, then resume this own session without rereading unchanged instructions/glossary.')
            receipts.append(record)
        for locale, task in editorial['tasks'].items():
            finalizer.load_locale(locale)
            progress = finalizer.packet(locale)
            if task.get('status') != 'running':
                continue
            record = interrupted_record(task, finalizer.usage, finalizer.usage_delta, at, task['phase'])
            record['locale'] = locale
            if any(a.get('attempt') == record['attempt'] for a in editorial['attempts']):
                raise ValueError('Editorial attempt already accounted')
            editorial['attempts'].append(record)
            task.update(status='queued', workerPid=None, semanticPercent=progress['percent'])
            receipts.append(record)
        if len(receipts) != 6:
            raise ValueError('Expected the six interrupted owned requests; reconcile changed scope before recovery')
        result = {'kind': 'verified-workstation-restart-recovery', 'at': at,
            'status': 'verified-not-applied', 'oldDraftCoordinatorPid': draft['pid'],
            'oldEditorialCoordinatorPid': editorial['pid'], 'survivingTaskOwnedRequests': 0,
            'records': receipts, 'globalConcurrency': 6,
            'coordinatorUsage': 'Mixed/unmeasured; reporting tail/platform overhead unmeasured.',
            'scope': 'Resume same six exact sessions with existing immutable helpers. No fresh locale, server lifecycle, upload or deployment.'}
        if not apply:
            print(json.dumps(result, ensure_ascii=False, indent=2))
            return
        require_absent(inventory())
        destination = RUN / ('restart-recovery-' + stamp)
        destination.mkdir()
        # Preserve preimages; the receipt is written last. Filesystem writes are
        # individually atomic, not a transaction. A partial recovery is never rerun blindly.
        for path in (RUN / 'execution.json', RUN / 'control.json', RUN / 'coordinator-handoff.json',
                     RUN / 'monitor.json', BASE / 'state.json'):
            (destination / (('editorial-' if path.parent == BASE else '') + path.name)).write_bytes(path.read_bytes())
        write(destination / 'intent.json', {**result, 'status': 'reconciliation-in-progress'})
        write(RUN / 'coordinator-handoff.json', {'recordedAt': at,
            'oldCoordinatorPid': draft['pid'], 'oldCoordinatorCommand': 'Verified absent after workstation restart',
            'workers': {}, 'scope': 'All interrupted attempts reconciled separately; same existing sessions queued.'})
        draft.update(status='handoff-ready', pid=None, restartRecovery=str(destination))
        editorial.update(status='restart-reconciled', pid=None, restartRecovery=str(destination),
                         activeDraftWorkers=[], activeEditorialWorkers=[], globalActive=0)
        write(RUN / 'execution.json', draft)
        write(BASE / 'state.json', editorial)
        write(RUN / 'control.json', {'dispatchEnabled': True, 'allowNewLocales': False,
            'reason': 'Owner authorized resume after workstation restart; reconcile same six existing sessions first.',
            'updatedAt': at})
        result.update(status='reconciled-no-inference-started', receipt=str(destination / 'receipt.json'))
        write(destination / 'receipt.json', result)
        print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    recover(parser.parse_args().apply)
