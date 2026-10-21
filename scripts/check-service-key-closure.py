#!/usr/bin/env python3
"""Check six manually reviewed enum/key generators against the shared inventory."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CODE = Path('/private/tmp/police-localization-code-20261021')
FAMILIES = [
    ('AssaultUnits', 'Climax', ['Description', 'PrivateDescription']),
    ('AtticusServices', 'AtticusService', ['Title', 'Description', 'Hint', 'BuyMessage']),
    ('ChurchServices', 'ChurchService', ['Title', 'Description', 'BuyMessage']),
    ('DeputyServices', '', ['Title', 'Description']),
    ('LabourUnionServices', 'LabourUnionService', ['Title', 'Description', 'BuyMessage']),
    ('GangTortureTypes', 'Torture', ['', 'Description']),
]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    assert not args.output.exists(), 'Keep prior evidence immutable'
    inventory = json.loads((ROOT / 'localization/review/code-source-inventory-01.json').read_text())
    pinned = {row['path']: row['sha256'] for row in inventory['inputs']}
    evidence = []
    names = [name + suffix for name, _, _ in FAMILIES for suffix in ['.cs', 'Extensions.cs']]
    names += ['AtticusServiceCard.cs', 'LabourUnionServiceCard.cs', 'ChurchServiceCard.cs',
              'DeputyServiceCard.cs', 'TortureOption.cs', 'SquadListItem.cs', 'TextDatabase.cs']
    for name in names:
        assert sha(CODE / name) == pinned[name], name
        evidence.append({'file': name, 'sha256': pinned[name]})
    source_path = ROOT / 'localization/assets/text/source.en.jsonl'
    target_path = ROOT / 'localization/ru/text.ru.draft.jsonl'
    source = {}
    for line in source_path.read_text().splitlines():
        row = json.loads(line)
        source.setdefault(row['id'], []).append(row)
    targets = {row['uid']: row for row in map(json.loads, target_path.read_text().splitlines())}
    checks = []
    for name, prefix, suffixes in FAMILIES:
        body = (CODE / (name + '.cs')).read_text().split('{', 1)[1].split('}', 1)[0]
        values = [part.strip() for part in body.split(',') if part.strip()]
        assert all(value.isidentifier() for value in values), name
        for value in values:
            for suffix in suffixes:
                if name == 'DeputyServices' and value == 'None':
                    continue  # The reviewed switch throws; it never requests a key.
                if name == 'AssaultUnits' and value in ['ArmoredVehicle', 'WaterAssault'] and suffix == 'PrivateDescription':
                    continue  # Both private/public use the ordinary description.
                key = prefix + value + suffix
                rows = source.get(key, [])
                excluded = (
                    name == 'AtticusServices' and (
                        suffix == 'Hint' and value not in ['BigParty', 'SafeFiring']
                        or suffix == 'BuyMessage' and value not in ['OfficerSlot', 'DetectiveSlot'])
                    or name == 'LabourUnionServices' and suffix == 'BuyMessage' and value == 'HireSnitch'
                )
                if rows:
                    for row in rows:
                        target = targets[row['uid']]
                        assert target['source'] == row['source']
                        assert target['target'] is not None
                        assert not row['source'] or target['target'], row['uid']
                    status = 'shared-source-and-target-present'
                elif excluded:
                    status = 'not-requested-by-reviewed-card-branches'
                else:
                    assert name == 'AssaultUnits' and value == 'None', key
                    status = 'source-absent-lookup-preserves-original-empty-result'
                checks.append({'enum': name, 'value': value, 'suffix': suffix, 'key': key,
                               'status': status, 'sourceUids': [row['uid'] for row in rows]})
    result = {
        'kind': 'six-reviewed-enum-generator-key-closure-not-semantic-audit',
        'codeEvidence': evidence,
        'source': {'path': str(source_path.relative_to(ROOT)), 'sha256': sha(source_path)},
        'target': {'path': str(target_path.relative_to(ROOT)), 'sha256': sha(target_path)},
        'checks': checks,
        'sourceAbsentBehavior': 'TextDatabase.GetLocalizedText returns string.Empty for unknown IDs. No English wording exists for those lookups; do not invent new text.',
        'limitations': ['Not all generated key families.', 'AssaultUnits.None serialized caller reachability is not established.',
                       'Coverage does not establish Russian semantic quality or runtime rendering.'],
    }
    args.output.write_text(json.dumps(result, indent=2) + '\n')
    from collections import Counter
    print(json.dumps({'checks': len(checks), 'statuses': dict(Counter(row['status'] for row in checks))}))


if __name__ == '__main__':
    main()
