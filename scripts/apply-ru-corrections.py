#!/usr/bin/env python3
"""Apply a pinned adjudicated batch with exact-state resumability, then rebuild."""
import argparse
import hashlib
import json
import os
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CYCLE = ROOT / 'localization/review/ru-correction-cycle-01'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def encode(value):
    return (json.dumps(value, ensure_ascii=False, indent=2) + '\n').encode()

def immutable(path, value):
    payload = encode(value)
    if path.exists():
        assert path.read_bytes() == payload, f'Immutable evidence changed: {path}'
    else:
        path.write_bytes(payload)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--stop-after', type=int, help='Deliberately stop after N writes to verify continuation from partial state')
    args = parser.parse_args()
    gate_path = CYCLE / 'consumer-preflight-02.json'
    gate = json.loads(gate_path.read_text())
    assert gate['readyForAuthoredInputApplication'] is True
    selected = CYCLE / 'selected-draft-02.jsonl'
    corrections = CYCLE / 'selected-corrections-02.json'
    assert sha(selected) == gate['candidateSha256'] and sha(corrections) == gate['correctionsSha256']
    for evidence in gate['evidence']:
        assert sha(ROOT / evidence['path']) == evidence['sha256'], evidence['path']
    manifest = json.loads((CYCLE / 'manifest.json').read_text())
    for relative, expected in manifest['snapshots'].items():
        assert sha(CYCLE / 'inputs' / relative) == expected
        if relative.startswith(('source/', 'localization/assets/')):
            assert sha(ROOT / relative) == expected, f'Live source changed: {relative}'
    changes = json.loads(corrections.read_text())
    by_id = {row['id']: row for row in changes}
    assert len(by_id) == len(changes) == 207
    matched = set()
    plan = []
    unchanged = []
    for relative, expected in sorted(manifest['snapshots'].items()):
        if not relative.endswith('.targets.json'):
            continue
        original = CYCLE / 'inputs' / relative
        targets = json.loads(original.read_text())
        owned = sorted(set(targets) & set(by_id))
        if not owned:
            assert sha(ROOT / relative) == expected, f'Unrelated authored input changed: {relative}'
            unchanged.append({'path': relative, 'sha256': expected})
            continue
        for key in owned:
            assert targets[key] == by_id[key]['before'], key
            targets[key] = by_id[key]['after']
            matched.add(key)
        payload = encode(targets)
        plan.append({'path': relative, 'beforeSha256': expected,
                     'afterSha256': hashlib.sha256(payload).hexdigest(),
                     'ids': owned, 'afterPayload': targets})
    assert matched == set(by_id)
    immutable(CYCLE / 'application-plan.json', {
        'kind': 'resumable-exact-whole-file-application-plan',
        'gateSha256': sha(gate_path), 'candidateSha256': sha(selected),
        'files': plan, 'unchangedAuthoredFiles': unchanged,
        'commitBoundary': 'Each authored file uses atomic replacement. The complete batch is not a filesystem transaction. A stopped run resumes only verified exact before/after file states; derived artifacts rebuild after every authored file reaches after-state.'
    })
    # Validate the complete state before any mutation, including continuation.
    states = {item['path']: sha(ROOT / item['path']) for item in plan}
    for item in plan:
        assert states[item['path']] in (item['beforeSha256'], item['afterSha256']), item['path']
    already = sum(states[item['path']] == item['afterSha256'] for item in plan)
    completed = CYCLE / 'application-receipt.json'
    if completed.exists():
        prior = json.loads(completed.read_text())
        assert already == len(plan), 'Completed batch no longer in verified after-state'
        assert sha(ROOT / 'localization/ru/text.ru.draft.jsonl') == prior['derivedDraftSha256'] == sha(selected)
        assert sha(CYCLE / 'application-plan.json') == prior['applicationPlanSha256']
        assert sha(CYCLE / 'application-progress.json') == prior['progressSha256']
        print('Verified completed207-correction postcondition; no files changed.')
        return
    written = 0
    for item in plan:
        path = ROOT / item['path']
        if sha(path) == item['afterSha256']:
            continue
        assert sha(path) == item['beforeSha256']
        temporary = path.with_name(path.name + '.ru-correction-01.tmp')
        assert not temporary.exists(), f'Unreconciled temporary file: {temporary}'
        with temporary.open('xb') as stream:
            stream.write(encode(item['afterPayload']))
            stream.flush()
            os.fsync(stream.fileno())
        os.replace(temporary, path)
        assert sha(path) == item['afterSha256']
        written += 1
        if args.stop_after is not None and written == args.stop_after:
            observed = {entry['path']: sha(ROOT / entry['path']) for entry in plan}
            after = sum(observed[entry['path']] == entry['afterSha256'] for entry in plan)
            assert after == already + written < len(plan)
            immutable(CYCLE / 'application-interruption-check.json', {
                'kind': 'verified-real-partial-state-before-continuation',
                'authoredFilesAfter': after, 'authoredFilesBefore': len(plan) - after,
                'observedSha256': observed,
                'derivedDraftSha256': sha(ROOT / 'localization/ru/text.ru.draft.jsonl'),
                'expectedContinuation': 'Run same pinned application without --stop-after; verify already-applied file and finish remaining exact before states.'
            })
            print(f'Intentional interruption after {written} verified authored-file replacement; no derived rebuild yet.')
            raise SystemExit(86)
    subprocess.run([sys.executable, str(ROOT / 'scripts/assemble-ru-draft.py')], cwd=ROOT, check=True)
    assert sha(ROOT / 'localization/ru/text.ru.draft.jsonl') == sha(selected), 'Rebuilt draft differs from adjudicated candidate'
    for item in plan:
        assert sha(ROOT / item['path']) == item['afterSha256']
    frozen_progress = CYCLE / 'application-progress.json'
    progress_bytes = (ROOT / 'localization/ru/progress.json').read_bytes()
    if frozen_progress.exists():
        assert frozen_progress.read_bytes() == progress_bytes
    else:
        frozen_progress.write_bytes(progress_bytes)
    immutable(CYCLE / 'application-receipt.json', {
        'kind': 'authored-corrections-applied-derived-draft-exact',
        'changedOccurrences': len(changes), 'changedAuthoredFiles': len(plan),
        'unchangedAuthoredFiles': len(unchanged), 'applicationPlanSha256': sha(CYCLE / 'application-plan.json'),
        'candidateSha256': sha(selected), 'derivedDraftSha256': sha(ROOT / 'localization/ru/text.ru.draft.jsonl'),
        'progressSha256': sha(ROOT / 'localization/ru/progress.json'),
        'continuation': {'verifiedPreviouslyAppliedFilesAtStart': already,
                         'newlyWrittenFiles': written,
                         'interruptionReceiptSha256': sha(CYCLE / 'application-interruption-check.json') if (CYCLE / 'application-interruption-check.json').exists() else None},
        'semanticAcceptance': 'pending dependency diff audit; independent reviewer unavailable',
        'runtime': 'pending final-text execution'
    })
    print(f'Applied207 corrections across{len(plan)} authored files; rebuilt draft exactly matches selected candidate.')

if __name__ == '__main__':
    main()
