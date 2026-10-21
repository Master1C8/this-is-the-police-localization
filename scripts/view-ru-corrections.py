#!/usr/bin/env python3
"""Show bounded complete correction proposals without accepting or editing them."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--start', type=int, default=0)
parser.add_argument('--count', type=int, default=10)
parser.add_argument('--max-chars', type=int, default=18000)
args = parser.parse_args()
path = ROOT / 'localization/review/ru-correction-cycle-01/proposal-rows.jsonl'
rows = [json.loads(line) for line in path.read_text().splitlines()]
assert args.start >= 0 and args.count > 0
parts = []
for index in range(args.start, min(args.start + args.count, len(rows))):
    row = rows[index]
    parts.append('\n'.join([f"{index} {row['uid']} {row['id']} [{row['type']}]",
                            'EN: ' + row['source'], 'OLD: ' + row['observedTarget'],
                            'NEW: ' + row['proposedTarget'],
                            'WHY: ' + row.get('reason', row.get('sourceMeaning', ''))]))
payload = '\n\n'.join(parts)
assert len(payload) <= args.max_chars, 'Reduce count; no partial proposal printed'
print(f'PROPOSALS {args.start}-{args.start + len(parts) - 1} OF {len(rows)}')
print(payload)
