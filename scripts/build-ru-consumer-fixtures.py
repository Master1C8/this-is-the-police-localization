#!/usr/bin/env python3
"""Build static formatting fixtures from the adjudicated candidate, not game saves."""
import json
import argparse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CYCLE = ROOT / 'localization/review/ru-correction-cycle-01'
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--revision', type=int, default=1)
args = parser.parse_args()
assert args.revision in (1, 2)
candidate = 'selected-draft.jsonl' if args.revision == 1 else 'selected-draft-02.jsonl'
output = 'consumer-format-fixtures-02.json' if args.revision == 1 else 'consumer-format-fixtures-03.json'
rows = [json.loads(line) for line in (CYCLE / candidate).read_text().splitlines()]
targets = {row['id']: row['target'] for row in rows}
fixtures = []
for gang in json.loads((ROOT / 'localization/assets/context/GangDatabase.json').read_text())['data']['Items']:
    key = gang['Id']
    fixtures.append({'id': 'first-gang/' + key, 'kind': 'format',
        'text': targets['GangMemberFirstArrestMessage'],
        'arguments': ['<b>' + targets[key + '_MEMBER' + str(len(gang['Members']))] + '</b>',
                      '<b>' + targets[key + '_NAME'] + '</b>']})
for count in [0, 1, 2, 5, 21, 24]:
    fixtures.append({'id': 'penalty/' + str(count), 'kind': 'format',
        'text': targets['EmployeePenaltyHint'], 'arguments': [count]})
for key in ['SCENE1399_TEXT', 'SCENE1401_TEXT']:
    fixtures.append({'id': key, 'kind': 'story-speaker', 'text': targets[key]})
groups = {}
for row in rows:
    if row['id'].startswith('RGI') and '_FRAME' in row['id'] and row['target']:
        groups.setdefault(row['id'].split('_FRAME')[0], []).append(row)
assert len(groups) == 5 and sum(map(len, groups.values())) == 80
for frames in groups.values():
    for index, row in enumerate(frames):
        values = ['<b>' + frames[(index + offset) % len(frames)]['target'] + '</b>' for offset in range(3)]
        # All fixture captions belong to the same case. These permutations exercise
        # argument roles, not actual randomized CorrectOrder generation or Unity UI.
        for key, arguments in [('RGIEvidenceBefore', values[:2]),
                               ('RGIEvidenceAfter', values[:2]),
                               ('RGIEvidenceBetween', [values[1], values[0], values[2]])]:
            fixtures.append({'id': row['id'] + '/' + key, 'kind': 'format',
                             'text': targets[key], 'arguments': arguments})
path = CYCLE / output
content = json.dumps(fixtures, ensure_ascii=False, indent=2) + '\n'
if path.exists():
    assert path.read_text() == content
else:
    path.write_text(content)
print(f'{len(fixtures)} static fixtures; 80 captions in their own five case groups.')
