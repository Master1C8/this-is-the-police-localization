#!/usr/bin/env python3
"""Print complete bounded frozen source/target rows; refuse oversize output."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AUDIT = ROOT / 'localization/review/ru-semantic-audit-01'
parser = argparse.ArgumentParser()
parser.add_argument('--batch', type=int, required=True)
parser.add_argument('--start', type=int, default=0)
parser.add_argument('--count', type=int, default=200)
parser.add_argument('--max-chars', type=int, default=18000)
args = parser.parse_args()
manifest = json.loads((AUDIT / 'manifest.json').read_text())
batch = manifest['batchOrder'][args.batch - 1]
expected = next(row['sha256'] for row in manifest['files'] if row['path'] == batch)
data = (AUDIT / 'inputs' / batch).read_bytes()
assert hashlib.sha256(data).hexdigest() == expected
rows = [json.loads(line) for line in data.decode().splitlines()]
assert 0 <= args.start < len(rows)
selected = rows[args.start:args.start + args.count]
output = '\n'.join(str(i) + ' ' + row['uid'] + ' ' + row['id'] + '\nEN: ' + row['source'] + '\nRU: ' + row['target']
                   for i, row in enumerate(selected, args.start))
if len(output) > args.max_chars:
    raise SystemExit('Output would exceed bounded view; lower --count. No rows credited as read.')
print('BATCH', args.batch, batch, 'TOTAL', len(rows), 'RANGE', args.start, args.start + len(selected) - 1)
print(output)
