#!/usr/bin/env python3
"""Project final installer outputs into an isolated existing QA source template.

Runtime identities and the shared seven-screen route are unchanged. No launch,
profile creation, translation, catalogue mutation or original-game write occurs.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[2]
DATA = Path('Contents/Resources/Data')
SOURCE = Path('/Applications/This Is the Police.app')


def sha(path):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1048576), b''):
            digest.update(chunk)
    return digest.hexdigest()


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--locale', required=True)
    parser.add_argument('--payload', type=Path, required=True)
    parser.add_argument('--candidates', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    payload, candidates, output = args.payload.resolve(), args.candidates.resolve(), args.output.resolve()
    for path in (payload, candidates, output):
        path.relative_to(ROOT / 'localization/candidates')
    assert not output.exists(), 'Preserve prior QA evidence'
    config = json.loads((ROOT / 'localization/runtime-locales.json').read_text())
    locale = config['locales'][args.locale]
    catalog = json.loads((payload / 'catalog.json').read_text())
    language = next(l for l in catalog['languages'] if l['siteLocale'] == args.locale)
    assert language['runtimeLocale'] == locale['runtimeLocale']
    manifest = json.loads((payload / language['manifest']).read_text())
    assert sha(payload / language['manifest']) == catalog['files'][language['manifest']]
    candidate = candidates / args.locale / 'candidate.jsonl'
    assert sha(candidate) == manifest['candidateSha256'], 'QA candidate fingerprint differs from packaged text'
    template = ROOT / locale['qaSourceRun']
    evidence = json.loads((template / 'evidence.json').read_text())
    app_source = Path(evidence['app']).resolve()
    app_source.relative_to(template)
    assert not evidence['adapter']['disposableQABridge']
    assert sha(app_source / DATA / 'resources.assets') == evidence['patchedSha256']
    assert not (app_source / DATA / 'Managed/PoliceProbeBridge.dll').exists()
    for row in evidence['adapter']['files']:
        assert sha(app_source / DATA / 'Managed' / row['path']) == row['outputSha256']
    output.mkdir()
    app = output / 'Police Final QA Source.app'
    subprocess.run(['/bin/cp', '-cR', str(app_source), str(app)], check=True)
    for entry in manifest['entries']:
        name = Path(entry['path'])
        assert not name.is_absolute() and '..' not in name.parts
        target = app / name
        blob = payload / entry['payload']
        assert sha(blob) == catalog['files'][entry['payload']]
        if entry['operation'] == 'new-file':
            target.write_bytes(blob.read_bytes())
        else:
            source = SOURCE / name
            assert sha(source) == entry['sourceSha256']
            if entry.get('basePatch'):
                base = output / 'shared-base.assets'
                assert sha(payload / entry['basePatch']) == entry['basePatchSha256']
                subprocess.run(['/usr/bin/bspatch', str(source), str(base), str(payload / entry['basePatch'])], check=True)
                assert sha(base) == entry['baseOutputSha256']
                subprocess.run(['/usr/bin/bspatch', str(base), str(target), str(blob)], check=True)
                base.unlink()
            else:
                subprocess.run(['/usr/bin/bspatch', str(source), str(target), str(blob)], check=True)
        assert sha(target) == entry['outputSha256']
    (output / 'Settings.xml').write_bytes((template / 'Settings.xml').read_bytes())
    for row in evidence['adapter']['files']:
        row['outputSha256'] = sha(app / DATA / 'Managed' / row['path'])
    evidence.update(app=str(app), candidateSha256=manifest['candidateSha256'], patchedSha256=sha(app / DATA / 'resources.assets'),
                    processStoppedVerified=True, profilePrepared=False, runtime='not-launched',
                    status='final-payload-projection-awaiting-isolated-visual-qa',
                    editorialAcceptance='Final installer candidate; acceptance remains bound to the editorial snapshot',
                    fontAcceptance='Exact packaged resources; final rendered readability pending')
    for key in ('pid', 'launchIntentId', 'cleanupReceipt', 'localeFontPreparation', 'localeQaAdapter'):
        evidence.pop(key, None)
    if 'automaticFonts' in evidence:
        evidence['automaticFonts']['runtimeSha256'] = sha(app / DATA / 'Managed/VnrFontRuntime.dll')
    evidence['packagedProjection'] = {'catalogSha256': sha(payload / 'catalog.json'),
        'manifestSha256': sha(payload / language['manifest']), 'allPayloadEntriesExact': True,
        'qaTemplate': str(template), 'qaTemplateEvidenceSha256': sha(template / 'evidence.json'),
        'boundary': 'Exact final payload outputs; pre-existing isolated QA global settings/profile template. No game launched.'}
    write(output / 'evidence.json', evidence)
    locale.update(candidatePath=str(candidate.relative_to(ROOT)), qaSourceRun=str(output.relative_to(ROOT)))
    write(output / 'runtime-locales.json', config)
    print(json.dumps({'source': str(output), 'runtimeManifest': str(output / 'runtime-locales.json'), 'locale': args.locale}))


if __name__ == '__main__':
    main()
