#!/usr/bin/env python3
"""Reconcile existing literal-role reads without claiming new semantic reads."""
import hashlib
import json
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
def read(name): return json.loads((ROOT / name).read_text())
def sha(name): return hashlib.sha256((ROOT / name).read_bytes()).hexdigest()

inventory_name = 'localization/review/code-source-inventory-01.json'
inventory_hash = sha(inventory_name)
inventory = read(inventory_name)
assert not inventory['parseErrors']
records = inventory['records']
assert len(records) == len({r['uid'] for r in records}) == 4058
evidence = {}
classified = {}
for name, expected, buckets in [
    ('code-invocation-read-01.json', 1701, {'needs-source-review'}),
    ('code-no-invocation-role-review-01.json', 852, {'needs-source-review'}),
    ('code-metadata-diagnostics-01.json', 829, {'diagnostic-log', 'metadata', 'diagnostic-exception'}),
]:
    path = 'localization/review/' + name
    document = read(path)
    assert document['inventorySha256'] == inventory_hash
    evidence[path] = sha(path)
    assert len(document['records']) == expected
    for row in document['records']:
        assert row['uid'] not in classified
        original = next(r for r in records if r['uid'] == row['uid'])
        assert original['bucket'] in buckets
        assert original['sourceSha256'] == row['sourceSha256']
        assert hashlib.sha256(original['value'].encode()).hexdigest() == row['valueSha256']
        classified[row['uid']] = {'roleReceipt': path}

call_path = 'localization/review/text-key-callers-01.json'
closure_path = 'localization/review/text-key-role-closure-01.json'
closure = read(closure_path)
assert closure['discovery']['sha256'] == sha(call_path)
calls = read(call_path)['calls']
checks = {r['uid']: r for r in closure['checks']}
assert set(checks) == {c['uid'] for c in calls}
evidence.update({call_path: sha(call_path), closure_path: sha(closure_path)})
prefix = len('TextDatabase.GetLocalizedText(')
for row in records:
    if row['bucket'] != 'main-table-key-expression': continue
    offset = int(row['uid'].rsplit(':', 1)[1])
    matches = [c for c in calls if c['file'] == row['file']
               and c['sourceSha256'] == row['sourceSha256']
               and int(c['uid'].rsplit(':', 1)[1]) + prefix <= offset
               < int(c['uid'].rsplit(':', 1)[1]) + prefix + len(c['argument'].encode('utf-16-le')) // 2]
    assert len(matches) == 1
    assert row['uid'] not in classified
    classified[row['uid']] = {'roleReceipt': closure_path, 'callUid': matches[0]['uid'],
                               'status': checks[matches[0]['uid']]['status']}
assert set(classified) == {r['uid'] for r in records}
output = ROOT / 'localization/review/code-discovery-bucket-reconciliation-01.json'
assert not output.exists()
result = {'kind': 'retained-source-role-read-bucket-reconciliation',
          'inventorySha256': inventory_hash, 'buckets': dict(Counter(r['bucket'] for r in records)),
          'reconciledRecords': len(classified), 'unclassifiedRecords': 0,
          'evidence': evidence, 'records': classified, 'newSemanticReadsCredited': 0,
          'boundary': 'Every discovered literal maps to a pinned prior role receipt or one exact UTF-16 canonical lookup argument span. Prior caller qualifications remain; this adds no new caller, alias, reachability or native UI evidence.',
          'fullSourceGate': 'Pending consolidated caller qualifications and special-scene acceptance. Group133 already resolves all seven GenericTutorial NextWindow pointers as null; stale top-level tutorial wording is not an additional gap. No exhaustive runtime acceptance inferred.',
          'scriptSha256': sha(Path(__file__))}
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps({k: result[k] for k in ['reconciledRecords', 'unclassifiedRecords', 'buckets', 'newSemanticReadsCredited', 'fullSourceGate']}))
