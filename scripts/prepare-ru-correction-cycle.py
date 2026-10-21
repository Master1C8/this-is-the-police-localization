#!/usr/bin/env python3
"""Freeze the complete RU correction proposal; never mutate authored targets."""
import collections
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AUDIT = ROOT / 'localization/review/ru-semantic-audit-01'
DEST = ROOT / 'localization/review/ru-correction-cycle-01'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_text())


def jsonl(rows):
    return ''.join(json.dumps(row, ensure_ascii=False) + '\n' for row in rows)


def main():
    assert not DEST.exists(), 'Resume an existing cycle; do not overwrite it'
    manifest = read(AUDIT / 'manifest.json')
    coverage_path = AUDIT / 'full-read-coverage-01.json'
    coverage = read(coverage_path)
    progress = read(ROOT / 'localization/ru/progress.json')
    draft_path = ROOT / progress['draftFile']
    assert sha(draft_path) == manifest['candidateSha256'] == coverage['candidateSha256']
    rows = [json.loads(line) for line in draft_path.read_text().splitlines()]
    by_uid = {row['uid']: row for row in rows}
    by_id = collections.defaultdict(list)
    for row in rows:
        by_id[row['id']].append(row)
    snapshots = {progress['draftFile']: draft_path}
    for item in manifest['files']:
        path = ROOT / item['path']
        # Bound audit rows and the original progress remain pinned to this cycle.
        assert sha(path) == item['sha256'], item['path']
    for item in progress['batches']:
        for key, fingerprint in [('authoredFile', 'authoredSha256'), ('boundFile', 'boundSha256')]:
            path = ROOT / item[key]
            assert sha(path) == item[fingerprint], item[key]
            snapshots[item[key]] = path
    findings = []
    for relative, fingerprint in coverage['receiptSha256'].items():
        path = AUDIT / relative
        assert sha(path) == fingerprint, relative
        receipt = read(path)
        for finding in receipt['findings']:
            row = by_uid[finding['uid']]
            assert row['id'] == finding['id'] and row['target'] == finding['observedTarget']
            findings.append(dict(finding, source=row['source'], origin=[str(path.relative_to(ROOT))]))
        snapshots[str(path.relative_to(ROOT))] = path
    assert len(findings) == coverage['activeFindings'] == 207
    special_path = ROOT / 'localization/ru/special-scene-decisions.json'
    special = read(special_path)
    existing = {finding['id']: finding for finding in findings}
    reconciliation = []
    for case in special['cases']:
        for finding in case['findings']:
            key = finding['id']
            if key in existing:
                proposed = finding.get('proposedTarget')
                if proposed:
                    assert existing[key]['proposedTarget'] == proposed, key
                elif finding.get('proposedPrefix'):
                    assert existing[key]['proposedTarget'].startswith(finding['proposedPrefix']), key
                existing[key]['origin'].append(str(special_path.relative_to(ROOT)) + '#' + case['caseId'])
                reconciliation.append({'id': key, 'action': 'duplicate preparation finding merged'})
            else:
                matches = by_id[key]
                assert len(matches) == 1 and finding.get('proposedTarget')
                row = matches[0]
                item = dict(id=key, uid=row['uid'], source=row['source'],
                            observedTarget=row['target'], proposedTarget=finding['proposedTarget'],
                            type='prepared-selected-officer-referent', reason=finding['reason'],
                            origin=[str(special_path.relative_to(ROOT)) + '#' + case['caseId']])
                findings.append(item)
                existing[key] = item
                reconciliation.append({'id': key, 'action': 'missing preparation finding included'})
    assert len(findings) == 208
    rank = {row['uid']: index for index, row in enumerate(rows)}
    findings.sort(key=lambda item: rank[item['uid']])
    changes = {}
    for finding in findings:
        key = finding['id']
        target = finding['proposedTarget']
        assert target != finding['observedTarget']
        assert key not in changes or changes[key] == target, key
        assert all(row['target'] == finding['observedTarget'] for row in by_id[key]), key
        changes[key] = target
        finding['adjudication'] = 'pending-author-review; not accepted or applied'
    proposed = [dict(row, target=changes.get(row['id'], row['target'])) for row in rows]
    changed = [row['uid'] for row, old in zip(proposed, rows) if row['target'] != old['target']]
    for path in [coverage_path, AUDIT / 'manifest.json', special_path,
                 ROOT / 'localization/ru/progress.json', ROOT / 'source/glossary.draft.json',
                 ROOT / 'source/glossary-ru.json', ROOT / 'source/reference-list.json',
                 ROOT / 'localization/review/mandatory-regressions.json']:
        snapshots[str(path.relative_to(ROOT))] = path
    for item in progress['sourceInputs']:
        path = ROOT / 'localization/assets' / item['path']
        assert sha(path) == item['sha256']
        snapshots[str(path.relative_to(ROOT))] = path
    DEST.mkdir()
    for name, path in snapshots.items():
        target = DEST / 'inputs' / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(path.read_bytes())
        assert sha(target) == sha(path)
    outputs = {'proposal-rows.jsonl': jsonl(findings), 'proposed-draft.jsonl': jsonl(proposed),
               'proposed-changed-uids.txt': ''.join(uid + '\n' for uid in changed),
               'preparation-reconciliation.json': json.dumps(reconciliation, ensure_ascii=False, indent=2) + '\n'}
    for name, payload in outputs.items():
        (DEST / name).write_text(payload)
    receipt = {'kind': 'immutable-proposal-inputs-not-accepted-correction-cycle',
               'candidateBeforeSha256': sha(draft_path), 'fullReadCoverageSha256': sha(coverage_path),
               'fullAuditFindings': 207, 'uniqueProposals': len(findings),
               'proposedChangedOccurrences': len(changed), 'proposedChangedKeys': len(changes),
               'snapshots': {name: sha(path) for name, path in sorted(snapshots.items())},
               'outputs': {name: sha(DEST / name) for name in outputs},
               'newline': 'UTF-8 LF, final newline',
               'adjudication': 'pending; proposals must be read and checked in their consumers',
               'structuralPreflight': 'pending; not implied by snapshot creation',
               'dependencyClosure': 'pending; this proposed changed list is not a closure',
               'independentReview': 'unavailable; author review is not independent',
               'application': 'not applied; authored targets and game installation unchanged'}
    (DEST / 'manifest.json').write_text(json.dumps(receipt, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps({key: receipt[key] for key in ['uniqueProposals', 'proposedChangedOccurrences', 'proposedChangedKeys', 'application']}))


if __name__ == '__main__':
    main()
