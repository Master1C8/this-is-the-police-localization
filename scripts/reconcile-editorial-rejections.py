#!/usr/bin/env python3
"""Obtain the original independent reviewer's bounded finding reconciliation.

No target wording is generated here. Original evidence remains immutable. The
coordinator must have exited before a reconciled repair can be queued.
"""
import argparse
import copy
import fcntl
import importlib.util
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / 'localization/multilingual/finalization'
spec = importlib.util.spec_from_file_location('finalizer', BASE / 'editorial-v10/finalize-localizations.py')
M = importlib.util.module_from_spec(spec)
spec.loader.exec_module(M)


def checked_files(files):
    for name, digest in files.items():
        if M.sha(name) != digest:
            raise ValueError('Reconciliation input changed: ' + name)


def reconciled_review(original, adjudication, decision, expected_uids):
    proposed = [f for f in adjudication['findings'] if f['decision'] == 'proposed-reject']
    ids = [f['id'] for f in proposed]
    if not ids or len(ids) != len(set(ids)):
        raise ValueError('Missing/duplicate proposed rejection')
    originals = {f['id']: f for f in original['findings']}
    for f in proposed:
        if f['id'] not in originals or any(f.get(k) != v for k, v in originals[f['id']].items()):
            raise ValueError('Author substituted the original finding')
    choices = decision.get('decisions', [])
    if [f.get('id') for f in choices] != ids or decision.get('reviewedUids') != expected_uids:
        raise ValueError('Reconciliation must review every exact disputed occurrence')
    for f in choices:
        if f.get('decision') not in ('withdraw', 'retain') or not f.get('reason', '').strip() or not f.get('evidence'):
            raise ValueError('Reconciliation decision lacks explicit evidence')
    withdrawn = {f['id'] for f in choices if f['decision'] == 'withdraw'}
    result = copy.deepcopy(original)
    result['findings'] = [f for f in original['findings'] if f['id'] not in withdrawn]
    result['status'] = 'findings' if result['findings'] else 'clean'
    return result


def start(locale):
    state = M.read(BASE / 'state.json')
    task = state['tasks'][locale]
    directory = BASE / 'locales' / locale
    turn = M.read(directory / 'turn-result.json')
    if task['status'] != 'needs-attention' or task['phase'] != 'correction' or turn['status'] != 'blocked' or not turn.get('proposedRejectionCount'):
        raise ValueError('No completed proposed-rejection checkpoint')
    if state['globalActive'] >= 6 or M.process_inventory().get(task.get('workerPid')):
        raise ValueError('No free reconciled slot or author still alive')
    checkpoint = M.read(turn['checkpointManifest'])
    if M.sha(turn['checkpointManifest']) != turn['checkpointManifestSha256']:
        raise ValueError('Checkpoint changed')
    checked_files(checkpoint['files'])
    request = M.read(directory / 'repair-request.json')
    original = M.read(request['previousReview'])
    adjudication = M.read(turn['adjudication'])
    disputed = [f['id'] for f in adjudication['findings'] if f['decision'] == 'proposed-reject']
    rows = [json.loads(x) for x in Path(M.read(request['previousInput'])['candidate']).read_text().splitlines()]
    uids = [r['uid'] for r in rows if r['id'] in disputed]
    session = task['sessions']['independent']
    if session == task['sessions']['semantic']:
        raise ValueError('Reconciliation reviewer is not independent')
    attempt = directory / 'reconciliations' / '0001'
    attempt.mkdir(parents=True, exist_ok=False)
    inputs = {'locale': locale, 'request': request, 'originalReview': request['previousReview'],
              'adjudication': turn['adjudication'], 'disputedIds': disputed, 'reviewedUids': uids,
              'rows': [r for r in rows if r['uid'] in uids], 'files': checkpoint['files'],
              'checkpointManifest': turn['checkpointManifest'], 'checkpointManifestSha256': turn['checkpointManifestSha256']}
    M.write(attempt / 'inputs.json', inputs)
    prompt = f'''Continue your OWN independent {locale} review in this exact existing session.
Reuse unchanged instructions, glossary and prior full closure evidence. Do not reread manuals,
the whole corpus or closure. The author proposes rejection of exactly {len(disputed)} findings.
Read {attempt / 'inputs.json'} and the bound adjudication/evidence for only these disputes.
Actually reread all listed full source/target rows with their minimum relevant context.
Independently decide each original finding: withdraw if unsupported/optional style, retain if
an objective error. Verify the cited grammar evidence rather than accepting the author's claim.
This is an authorized reviewer reconciliation, not an owner-permission request. No source,
glossary or target wording changes are authorized here. Preserve every old review/checkpoint.
Write ONLY {attempt / 'decision.json'} containing decisions in disputedIds order:
{{decisions:[{{id,decision:"withdraw"|"retain",reason,evidence:[specific evidence]}}],
reviewedUids:<all exact actual reviewed UIDs in source order>,runtime:"not-run"}}.
Do not claim editorial acceptance or overwrite turn-result.json. No agents, model subprocesses,
games, installers, publication or deployment. End after saving this bounded decision.
'''
    (attempt / 'prompt.txt').write_text(prompt)
    command = [M.CODEX, 'exec', '--cd', str(ROOT), '--approve-for-me', '--skip-git-repo-check',
               '-c', 'model_reasoning_effort="medium"', '-c', 'model_auto_compact_token_limit=60000',
               'resume', session, '--model', M.MODEL, '--json', '-o', str(attempt / 'result.txt'), '-']
    launch = {'command': command, 'sessionId': session, 'usageBefore': M.usage(session), 'at': M.now(),
              'model': M.MODEL, 'reasoning': 'medium', 'inputsSha256': M.sha(attempt / 'inputs.json')}
    M.write(attempt / 'launch.json', launch)
    with (attempt / 'events.jsonl').open('xb') as out, (attempt / 'stderr.log').open('xb') as err:
        child = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=out, stderr=err, cwd=ROOT, start_new_session=True)
        M.write(attempt / 'process.json', {'pid': child.pid, 'command': ' '.join(command), 'at': M.now()})
        child.stdin.write(prompt.encode())
        child.stdin.close()
    print(json.dumps({'attempt': str(attempt), 'pid': child.pid, 'additionalActiveSlot': 1}))


def finish(locale):
    directory = BASE / 'locales' / locale
    attempt = directory / 'reconciliations/0001'
    launch = M.read(attempt / 'launch.json')
    inputs = M.read(attempt / 'inputs.json')
    if M.sha(attempt / 'inputs.json') != launch['inputsSha256']:
        raise ValueError('Reconciliation scope changed')
    checked_files(inputs['files'])
    if M.sha(inputs['checkpointManifest']) != inputs['checkpointManifestSha256']:
        raise ValueError('Checkpoint manifest changed')
    process = M.read(attempt / 'process.json')
    if not M.process_exited(process['pid']):
        raise ValueError('Reconciliation request still running')
    events = [json.loads(x) for x in (attempt / 'events.jsonl').read_text().splitlines()]
    if not events or events[-1].get('type') != 'turn.completed' or M.session_from_events(attempt / 'events.jsonl') != launch['sessionId']:
        raise ValueError('No successful same-reviewer terminal event')
    if M.audit_events(attempt, {'locale': locale}):
        raise ValueError('Reconciliation reread unchanged instructions')
    decision = M.read(attempt / 'decision.json')
    original = M.read(inputs['originalReview'])
    revised = reconciled_review(original, M.read(inputs['adjudication']), decision, inputs['reviewedUids'])
    revised['reconciliation'] = {'previousReview': inputs['originalReview'], 'previousReviewSha256': M.sha(inputs['originalReview']),
        'decision': str(attempt / 'decision.json'), 'decisionSha256': M.sha(attempt / 'decision.json'),
        'reviewerSession': launch['sessionId'], 'recheckedUids': inputs['reviewedUids'],
        'coveragePolicy': 'Reuse prior actual unchanged full closure; independently reread exact disputed occurrences.'}
    if revised['status'] != 'findings' or revised['findings'] == original['findings']:
        raise ValueError('No narrowed correction request; preserve unresolved dispute')
    with (BASE / 'coordinator.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        state = M.read(BASE / 'state.json')
        if (state.get('pid') and not M.process_exited(state['pid'])) or state['globalActive'] or any(t.get('status') == 'running' for t in state['tasks'].values()):
            raise ValueError('Wait for original coordinator and every owned request to finish')
        task = state['tasks'][locale]
        error = task.get('error')
        if task['status'] != 'needs-attention' or not error or not state['alerts'] or any(a['locale'] != locale or a['reason'] != error for a in state['alerts']):
            raise ValueError('Unrelated or missing guard; do not clear it')
        receipt = {'locale': locale, 'phase': 'finding-reconciliation', 'sessionId': launch['sessionId'],
            'attempt': str(attempt), 'finishedAt': M.now(), 'model': M.MODEL, 'reasoning': 'medium',
            'usage': M.usage_delta(launch['usageBefore'], M.usage(launch['sessionId'])), 'outcome': 'independently-reconciled-narrowed-findings'}
        if any(a['attempt'] == str(attempt) for a in state['attempts']):
            raise ValueError('Already accounted reconciliation; reconcile partial state explicitly')
        # Multi-file publication is intentionally explicit, not a transaction.
        M.write(attempt / 'state.before.json', state)
        M.write(attempt / 'superseding-review.json', revised)
        (attempt / 'repair-request.before.json').write_bytes((directory / 'repair-request.json').read_bytes())
        M.queue_correction(locale, task, M.read(directory / 'independent-input.json'), attempt / 'superseding-review.json')
        task.pop('error', None)
        state['attempts'].append(receipt)
        state.update(alerts=[], pid=None, status='handoff-ready', dispatchHeld=False, updatedAt=M.now())
        M.write(BASE / 'state.json', state)
        M.write(attempt / 'receipt.json', receipt)
        print(json.dumps(receipt))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('command', choices=['start', 'finish'])
    parser.add_argument('--locale', required=True)
    args = parser.parse_args()
    (start if args.command == 'start' else finish)(args.locale)
