#!/usr/bin/env python3
"""Print bounded discovery records while withholding credential-bearing values."""
import argparse
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--start', type=int, default=0)
parser.add_argument('--count', type=int, default=180)
parser.add_argument('--no-invocation', action='store_true')
parser.add_argument('--has-invocation', action='store_true')
args = parser.parse_args()
if args.no_invocation and args.has_invocation:
    parser.error('Choose one invocation filter')
records = json.loads((ROOT / 'localization/review/code-source-inventory-01.json').read_text())['records']
records = [r for r in records if r['bucket'] == 'needs-source-review' and (not args.no_invocation or not r['invocation'])]
if args.has_invocation:
    records = [r for r in records if r['invocation']]
for i, row in enumerate(records[args.start:args.start + args.count], args.start):
    value = row['value']
    sensitive = (
        row['file'] in {'GoGConnector.cs', 'AssetServerConnector.cs'}
        or re.search(r'password|secret|token|credential|api.?key', row.get('assignment') or '', re.I)
        or re.search(r'[?&](?:pass|password|token|api_?key|secret)=', value, re.I)
    )
    shown = '<credential-related technical value withheld>' if sensitive else repr(value)
    print(i, row['file'] + ':' + str(row['line']), row['method'] or '-', row['assignment'] or '-', row['invocation'] or '-', shown)
