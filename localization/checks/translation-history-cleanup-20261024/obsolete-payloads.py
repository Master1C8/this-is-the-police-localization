"""Discard superseded generated payloads; retain the exact two released inputs."""
import json
import shutil
import subprocess
from cleanup import ROOT, HERE, sha, record, check, write

assert json.loads((HERE / 'result.json').read_text())['status'] == 'verified'
base = ROOT / 'localization/candidates'
released = {
    'multilingual-editorial-ready-20261023-01': '23539e116632c38f72679e118b5c458ad3e4ec6ec74e1f90f35eb02df189fe2a',
    'windows-installer-bindings-20261023-01': '9cc7dd869dd0185e8ece3142298f75361c47e583b21583bf0f5dd79285e36380',
}
obsolete = [
    'multilingual-editorial-final-20261023-01',
    'windows-installer-compact-20261023-01',
    'windows-installer-20261023-01',
    'multilingual-installer-compact-20261023-02',
    'multilingual-installer-ready-20261023-01',
    'multilingual-installer-compact-20261023-01',
    'multilingual-installer-20261023-01',
]
license_hashes = set()
retained = []
for name, digest in released.items():
    payload = base / name / 'ModPayload'
    assert sha(payload / 'catalog.json') == digest
    c = json.loads((payload / 'catalog.json').read_text())
    for path, expected in c['files'].items(): assert sha(payload / path) == expected
    retained += [record(p) for p in payload.rglob('*') if p.is_file()]
    license_hashes |= {sha(p) for p in (payload / 'LICENSES').rglob('*') if p.is_file()}
selected = []
maintained = [p for b in ['scripts', 'installer'] for p in (ROOT / b).rglob('*') if p.is_file() and p.suffix in {'.py', '.sh', '.ps1', '.swift', '.c', '.cs', '.json'}]
for name in obsolete:
    payload = base / name / 'ModPayload'
    assert not any(name in p.read_text(errors='replace') for p in maintained), name
    assert not any(p.is_symlink() for p in payload.rglob('*'))
    c = json.loads((payload / 'catalog.json').read_text())
    assert len(c['languages']) == 24
    actual = {str(p.relative_to(payload)) for p in payload.rglob('*') if p.is_file()}
    assert actual == set(c['files']) | {'catalog.json'}
    for path, expected in c['files'].items():
        assert '..' not in path.split('/') and not path.startswith('/')
        assert sha(payload / path) == expected
    for p in (payload / 'LICENSES').rglob('*'):
        if p.is_file(): assert sha(p) in license_hashes
    assert all(p.suffix in {'.bsdiff', '.dll', '.zip', '.vnrzip'} for p in (payload / 'blobs').iterdir())
    for language in c['languages']:
        m = json.loads((payload / language['manifest']).read_text())
        assert m['siteLocale'] == language['siteLocale']
        assert all(e['operation'] in {'bspatch', 'patch', 'new-file'} for e in m['entries'])
    (HERE / (name + '-catalog.json')).write_bytes((payload / 'catalog.json').read_bytes())
    selected.append(dict(directory=str(payload.relative_to(ROOT)), files=[record(p) for p in payload.rglob('*') if p.is_file()]))
write('obsolete-payloads-plan.json', dict(selected=selected, released=retained))
opened = subprocess.run(['/usr/sbin/lsof', '-n', '-P', '-Fpn'], capture_output=True, text=True)
assert opened.returncode in (0, 1)
names = {str(ROOT / r['path']) for d in selected for r in d['files']}
assert not names & {line[1:] for line in opened.stdout.splitlines() if line.startswith('n')}
for rec in retained: check(rec)
for d in selected:
    directory = ROOT / d['directory']
    assert {str(p.relative_to(ROOT)) for p in directory.rglob('*') if p.is_file()} == {r['path'] for r in d['files']}
    for rec in d['files']: check(rec)
for d in selected: shutil.rmtree(ROOT / d['directory'])
for rec in retained: check(rec)
write('obsolete-payloads-result.json', dict(status='verified', removedPayloads=len(selected), removedFiles=sum(len(d['files']) for d in selected), removedBytes=sum(r['bytes'] for d in selected for r in d['files']), releasedFilesVerified=len(retained)))
print((HERE / 'obsolete-payloads-result.json').read_text())
