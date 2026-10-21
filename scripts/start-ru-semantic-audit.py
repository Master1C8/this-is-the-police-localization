#!/usr/bin/env python3
"""Freeze the existing draft for one complete semantic review; never accept it here."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'localization/review/ru-semantic-audit-01'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def main():
    assert not DEST.exists(), 'Existing audit must be resumed, not replaced'
    progress = json.loads((ROOT / 'localization/ru/progress.json').read_text())
    checkpoint = json.loads((ROOT / 'localization/checkpoint.json').read_text())
    binding = checkpoint['translationDraft']['structuralValidation']
    assert binding['candidateSha256'] == progress['draftSha256']
    assert sha((ROOT / binding['path']).read_bytes()) == binding['sha256']
    expected = {
        progress['draftFile']: progress['draftSha256'],
        progress['glossaryFile']: progress['glossarySha256'],
        binding['path']: binding['sha256'],
    }
    for entry in progress['sourceInputs']:
        expected['localization/assets/' + entry['path']] = entry['sha256']
    for entry in progress['batches']:
        expected[entry['boundFile']] = entry['boundSha256']
    extra = ['source/glossary.draft.json', 'localization/ru/progress.json',
             'localization/review/mandatory-regressions.json',
             'localization/review/intentional-source-preservation.json',
             'localization/ru/special-scene-decisions.json',
             'localization/review/ui-source-role-reconciliation-01.json',
             'localization/review/ru-contextual-repeat-decisions.draft.json']
    for name in extra:
        expected[name] = sha((ROOT / name).read_bytes())
    payloads = {name: (ROOT / name).read_bytes() for name in expected}
    for name, data in payloads.items():
        assert sha(data) == expected[name], name
    candidate = [json.loads(line) for line in payloads[progress['draftFile']].decode().splitlines()]
    assert len(candidate) == progress['sourceOccurrences'] == 10297
    assert all(row['target'] is not None for row in candidate)
    assert len({row['uid'] for row in candidate}) == len(candidate)
    DEST.mkdir()
    files = []
    for name, data in payloads.items():
        target = DEST / 'inputs' / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        assert target.read_bytes() == data
        files.append({'path': name, 'sha256': expected[name], 'bytes': len(data)})
    manifest = {
        'kind': 'immutable-input-snapshot-for-one-complete-Russian-semantic-audit',
        'status': 'in-progress; no semantic acceptance inferred',
        'files': files, 'candidate': progress['draftFile'],
        'candidateSha256': progress['draftSha256'], 'sourceOccurrences': len(candidate),
        'batchOrder': [row['boundFile'] for row in progress['batches']],
        'preflight': {'status': 'reuse-unchanged-verified-candidate', **binding},
        'sourceUi': 'All 2178 UI objects have recorded origins; upstream qualifications remain recorded. No source gate silently accepted.',
        'specialScenes': 'Three case groups prepared; remaining case decisions and source ambiguities must be closed in the full review.',
        'execution': 'Read complete source-target fields with related source/gameplay context. Collect all objective findings before applying one correction batch. Record exact changed/dependency closure and review correction deltas.',
        'independentReview': 'unavailable; no independent reviewer dispatched',
        'coverage': 'Read coverage belongs in separate incremental receipts. Snapshot creation counts as zero reviewed rows.',
        'runtime': 'Final wording untested in game; synthetic earlier probes do not establish final runtime acceptance.'
    }
    (DEST / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    print(json.dumps({'audit': str(DEST), 'frozenFiles': len(files), 'candidateOccurrences': len(candidate),
                      'newlyReviewedRows': 0, 'candidateSha256': progress['draftSha256']}))


if __name__ == '__main__':
    main()
