#!/usr/bin/env python3
"""Resolve explicitly authored adjudications into a pinned review candidate."""
import hashlib
import importlib.util
import json
import sys
import argparse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
from localization_inventory import source_rows, preserved_sources

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def write_once(path, value):
    text = json.dumps(value, ensure_ascii=False, indent=2) + '\n'
    if path.exists():
        assert path.read_text() == text, f'Immutable evidence differs: {path}'
    else:
        path.write_text(text)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--revision', type=int, default=1)
    args = parser.parse_args()
    assert args.revision in (1, 2)
    suffix = '' if args.revision == 1 else '-02'
    cycle = ROOT / 'localization/review/ru-correction-cycle-01'
    manifest = json.loads((cycle / 'manifest.json').read_text())
    before = ROOT / 'localization/ru/text.ru.draft.jsonl'
    assert sha(before) == manifest['candidateBeforeSha256'], 'Authored baseline changed'
    for relative, expected in manifest['snapshots'].items():
        assert sha(cycle / 'inputs' / relative) == expected, relative
        if relative.startswith(('source/', 'localization/assets/')) or relative.endswith('.targets.json'):
            assert sha(ROOT / relative) == expected, f'Live input changed: {relative}'
    proposals = [json.loads(line) for line in (cycle / 'proposal-rows.jsonl').read_text().splitlines()]
    decisions = {}
    receipts = {}
    for path in sorted((cycle / 'adjudication').glob('00[123]-*.json')):
        receipts[str(path.relative_to(ROOT))] = sha(path)
        for item in json.loads(path.read_text())['items']:
            index = item['index']
            assert index not in decisions
            row = proposals[index]
            assert item['uid'] == row['uid'] and item['id'] == row['id']
            assert item['sourceSha256'] == hashlib.sha256(row['source'].encode()).hexdigest()
            target = row['observedTarget'] if item['textDecision'].startswith('reject') else item.get('selectedTarget', row['proposedTarget'])
            expected = item.get('selectedTargetSha256', item['proposedTargetSha256'])
            assert hashlib.sha256(target.encode()).hexdigest() == expected
            decisions[index] = target
    assert set(decisions) == set(range(len(proposals)))
    delta = cycle / 'adjudication/004-first-gang-actor-delta.json'
    receipts[str(delta.relative_to(ROOT))] = sha(delta)
    item = json.loads(delta.read_text())
    assert item['index'] == 2 and item['uid'] == proposals[2]['uid']
    assert hashlib.sha256(item['selectedTarget'].encode()).hexdigest() == item['selectedTargetSha256']
    decisions[2] = item['selectedTarget']
    if args.revision == 2:
        delta = cycle / 'adjudication/005-first-gang-quote-delta.json'
        receipts[str(delta.relative_to(ROOT))] = sha(delta)
        item = json.loads(delta.read_text())
        assert item['index'] == 2 and item['uid'] == proposals[2]['uid']
        assert hashlib.sha256(item['selectedTarget'].encode()).hexdigest() == item['selectedTargetSha256']
        decisions[2] = item['selectedTarget']
    draft = [json.loads(line) for line in before.read_text().splitlines()]
    by_uid = {row['uid']: row for row in draft}
    changes = []
    for index, target in sorted(decisions.items()):
        proposal = proposals[index]
        current = by_uid[proposal['uid']]
        assert current['id'] == proposal['id'] and current['source'] == proposal['source']
        assert current['target'] == proposal['observedTarget']
        if target != current['target']:
            changes.append({'index': index, 'uid': current['uid'], 'id': current['id'], 'before': current['target'], 'after': target})
            current['target'] = target
    validator_spec = importlib.util.spec_from_file_location('validator', ROOT / 'scripts/validate-localization-assets.py')
    validator = importlib.util.module_from_spec(validator_spec)
    validator_spec.loader.exec_module(validator)
    validator.validate_candidate(source_rows(ROOT / 'localization/assets'), draft, preserved_sources(ROOT / 'localization/assets'))
    selected = cycle / ('selected-draft' + suffix + '.jsonl')
    text = ''.join(json.dumps(row, ensure_ascii=False) + '\n' for row in draft)
    if selected.exists():
        assert selected.read_text() == text
    else:
        selected.write_text(text)
    write_once(cycle / ('selected-corrections' + suffix + '.json'), changes)
    write_once(cycle / ('selection-receipt' + suffix + '.json'), {
        'kind': 'adjudicated-selection-text-contract-passed',
        'baselineSha256': sha(before), 'proposalRowsSha256': sha(cycle / 'proposal-rows.jsonl'),
        'adjudications': receipts, 'proposalCount': len(proposals), 'changedOccurrences': len(changes),
        'candidateSha256': sha(selected), 'correctionsSha256': sha(cycle / ('selected-corrections' + suffix + '.json')),
        'validatorSha256': sha(ROOT / 'scripts/validate-localization-assets.py'),
        'authoredTargetsChanged': False, 'consumerPreflight': 'pending',
        'independentReview': 'unavailable; author adjudication only', 'runtime': 'pending'
    })
    print(f'Selected {len(changes)} changes; all {len(draft)} text contracts passed; authored inputs unchanged.')

if __name__ == '__main__':
    main()
