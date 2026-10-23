"""Verify retained files and successful fresh builds, then discard only test outputs."""
import json
import shutil
import subprocess
from cleanup import ROOT, HERE, check, record, sha, write

plan = json.loads((HERE / 'plan.json').read_text())
removed = {r['path'] for r in json.loads((HERE / 'obsolete-exports-plan.json').read_text())}
removed |= {r['path'] for d in json.loads((HERE / 'obsolete-payloads-plan.json').read_text())['selected'] for r in d['files']}
changed = {'localization/runtime-locales.json', 'scripts/build-ru-installer.py', 'scripts/build-windows-installer.py'}
verified = 0
for rec in plan['protected']:
    if rec['path'] in removed:
        assert not (ROOT / rec['path']).exists()
    elif rec['path'] not in changed:
        check(rec); verified += 1
finals = json.loads((HERE / 'final-translations.json').read_text())
cfg = json.loads((ROOT / 'localization/runtime-locales.json').read_text())
for loc, rec in finals.items():
    check(rec)
    assert cfg['locales'][loc]['candidatePath'] == rec['path']
assert len(finals) == 24
receipts = {}
for platform in ['macos', 'windows']:
    source = ROOT / '.tooling/translation-history-rebuild-20261024' / platform / 'build-receipt.json'
    data = json.loads(source.read_text())
    assert len(data['siteLocaleManifest']['locales']) == 24
    assert data['siteLocaleManifest']['archiveBytes'] <= 100_000_000
    if platform == 'macos':
        assert set(data['architectures'].split()) == {'arm64', 'x86_64'}
        assert data['payloadManifestSha256'] == '23539e116632c38f72679e118b5c458ad3e4ec6ec74e1f90f35eb02df189fe2a'
    else:
        assert data['catalogSha256'] == '9cc7dd869dd0185e8ece3142298f75361c47e583b21583bf0f5dd79285e36380'
    shutil.copy2(source, HERE / (platform + '-rebuild-receipt.json'))
    receipts[platform] = sha(source)
temporary_roots = [ROOT / '.tooling/translation-history-rebuild-20261024', ROOT / 'dist/translation-history-rebuild-20261024']
temporary = [record(p) for root in temporary_roots for p in root.rglob('*') if p.is_file()]
assert all(not p.is_symlink() for root in temporary_roots for p in root.rglob('*'))
write('temporary-rebuild-outputs.json', temporary)
opened = subprocess.run(['/usr/sbin/lsof', '-n', '-P', '-Fpn'], capture_output=True, text=True)
assert opened.returncode in (0, 1)
names = {str(ROOT / rec['path']) for rec in temporary}
assert not names & {line[1:] for line in opened.stdout.splitlines() if line.startswith('n')}
for rec in temporary: check(rec)
for root in temporary_roots: shutil.rmtree(root)
write('verification.json', dict(status='verified', retainedOriginalFilesVerified=verified,
    acceptedFinalLanguages=24, releasedInstallerFilesVerified=sum(rec['path'].startswith(('dist/1.0.1/macos-single-language/', 'dist/1.0.2/windows/')) for rec in plan['protected']),
    intendedSourceChanges=[record(ROOT / p) for p in sorted(changed)],
    icon=record(ROOT / 'installer/Assets/App.icns'),
    freshBuildReceipts=receipts, temporaryBuildFilesRemoved=len(temporary),
    gameplay='Not rerun for history cleanup; previous runtime evidence retained.',
    patchRegeneration='Not exercised; fresh packaging uses exact released frozen payloads.'))
print((HERE / 'verification.json').read_text())
