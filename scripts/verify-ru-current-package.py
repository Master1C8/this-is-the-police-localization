#!/usr/bin/env python3
"""Bind retained editorial/contract evidence to the actual current packaged bytes.

This verifies provenance and exact equality, never semantic or runtime quality.
"""
import hashlib
import argparse
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--build', type=Path, required=True)
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()
args.build.resolve().relative_to(ROOT/'.tooling')
args.output.resolve().relative_to(ROOT/'localization/checks')
def read(path):
    return json.loads((ROOT / path).read_text())
def sha(path):
    return hashlib.sha256((ROOT / path).read_bytes()).hexdigest()
def lines(path):
    return [json.loads(x) for x in (ROOT / path).read_text().splitlines()]

draft = 'localization/ru/text.ru.draft.jsonl'
current = sha(draft)
rows = {r['uid']: r for r in lines(draft)}
review_path = 'localization/review/ru-independent-diff-02/review.json'
review = read(review_path)
assert review['candidateSha256'] == current
assert review['status'] == 'clean-independent-delta'
cycle = 'localization/review/ru-correction-cycle-03/'
ids = set((ROOT / (cycle + 'closure-01/closure-ids.txt')).read_text().splitlines())
previous = [u for r in lines('localization/review/ru-independent-diff-01/coverage.jsonl') for u in r['uids']]
delta = [u for r in lines('localization/review/ru-independent-diff-02/coverage.jsonl') for u in r['uids']]
retained = set((ROOT / (cycle + 'retained-independent-ids.txt')).read_text().splitlines())
assert len(previous) == len(set(previous)) == 1692
assert len(delta) == len(set(delta)) == 48
assert retained <= set(previous) and len(retained) == 1688
assert not retained.intersection(delta) and retained.union(delta) == ids
assert len(ids) == 1736

coverage_path = 'localization/review/ru-special-contracts-02/preparation-coverage.json'
coverage = read(coverage_path)
assert sha('localization/review/special-scenes.json') == coverage['registrySha256']
cases = []
references = 0
for name, digest in coverage['contractFiles'].items():
    assert sha(name) == digest
    for case in read(name)['cases']:
        cases.append(case['caseId'])
        for old in case['sourceTargetRows']:
            row = rows[old['uid']]
            assert all(old[key] == row[key] for key in ['id', 'source', 'target'])
            references += 1
assert len(cases) == len(set(cases)) == 439
assert set(cases) == {c['caseId'] for c in read('localization/review/special-scenes.json')['cases']}

build_path = args.build
build = read(build_path)
assert build['candidateSha256'] == current
assert sha(build['archive']) == build['archiveSha256']
for name, digest in build['sourceHashes'].items():
    assert sha(name) == digest
with zipfile.ZipFile(build['archive']) as archive:
    prefix = Path(build['app']).name + '/Contents/Resources/ModPayload/'
    manifest_bytes = archive.read(prefix + 'manifest.json')
    assert hashlib.sha256(manifest_bytes).hexdigest() == build['payloadManifestSha256']
    manifest = json.loads(manifest_bytes)
    assert set(manifest.get('perObjectScriptIdentityChecks',{})) == {'resources.assets','level5','level12','level13','level18','level20'}
    assert all(r['allPerObjectScriptIdentitiesExact'] for r in manifest['perObjectScriptIdentityChecks'].values())
    for entry in manifest['entries']:
        digest = entry.get('patchSha256', entry['outputSha256'])
        assert hashlib.sha256(archive.read(prefix + entry['payload'])).hexdigest() == digest
    for name, digest in manifest['licenseFiles'].items():
        assert hashlib.sha256(archive.read(prefix + 'LICENSES/' + name)).hexdigest() == digest
    assert not any(n.endswith(('build-intent.json', 'build-receipt.json')) for n in archive.namelist())

result = {
    'kind': 'current-package-provenance-verification', 'status': 'passed',
    'candidateSha256': current, 'independentReview': review_path,
    'independentReviewSha256': sha(review_path),
    'retainedIndependentRows': len(retained), 'newIndependentDeltaReads': len(delta),
    'currentIndependentClosureRows': len(ids),
    'unchangedPreparedCaseGroups': len(cases), 'exactCaseTextReferences': references,
    'newSemanticReadsCredited': 0,
    'archive': build['archive'], 'archiveSha256': build['archiveSha256'],
    'packagedPayloadEntries': len(manifest['entries']),
    'packagedFontLicenseFiles': len(manifest['licenseFiles']),
    'runtime': 'Not established by this check; prior native evidence remains limited to its exact inputs.',
    'scriptSha256': sha(Path(__file__)),
}
output = args.output.resolve()
assert not output.exists()
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result))
