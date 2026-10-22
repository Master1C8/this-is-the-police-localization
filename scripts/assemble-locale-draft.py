#!/usr/bin/env python3
"""Validate authored locale batches and commit progress last; never translate text."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def read(path):
    def unique(pairs):
        data = {}
        for key, value in pairs:
            if key in data:
                raise ValueError('Duplicate JSON key: ' + key)
            data[key] = value
        return data
    return json.loads(Path(path).read_text(), object_pairs_hook=unique)

def assemble(run, locale):
    config = read(run / 'manifest.json')
    if locale not in config['locales'] or locale == 'ru':
        raise ValueError('Explicit configured non-Russian locale required')
    for path, fingerprint in config['fingerprints'].items():
        if sha(path) != fingerprint:
            raise ValueError('Pinned input changed: ' + path)
    directory = run / 'locales' / locale
    rows = [json.loads(line) for line in (run / 'source.en.jsonl').read_text().splitlines()]
    preserve = read(run / 'preserve.json')
    protected = {r['id'] for r in rows if r['uid'] in preserve or not r['source']}
    known = {r['id'] for r in rows}
    by_id = {}
    for row in rows:
        by_id.setdefault(row['id'], set()).add(row['source'])
    ambiguous = {key for key, values in by_id.items() if len(values) != 1}
    spec = importlib.util.spec_from_file_location('validator', Path(__file__).with_name('validate-localization-assets.py'))
    validator = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(validator)
    targets = {}
    batches = []
    for file in sorted((directory / 'batches').glob('*.targets.json')):
        batch = read(file)
        if not batch or set(batch) - known or set(batch) & (protected | ambiguous | set(targets)):
            raise ValueError('Empty/unknown/protected/ambiguous/overlapping batch: ' + str(file))
        review = read(file.with_name(file.name.replace('.targets.json', '.review.json')))
        if review['locale'] != locale or review['targetsSha256'] != sha(file) or review['status'] != 'translated-edited':
            raise ValueError('Missing current author review: ' + str(file))
        if len(review['reviewedIds']) != len(batch) or set(review['reviewedIds']) != set(batch) or review.get('findings'):
            raise ValueError('Incomplete review or unresolved findings in committed batch')
        for key, target in batch.items():
            if not isinstance(target, str) or not target.strip():
                raise ValueError('Missing target: ' + key)
            if target in by_id[key] and not review.get('unchangedReasons', {}).get(key, '').strip():
                raise ValueError('Unexplained unchanged visible text: ' + key)
        source = [r for r in rows if r['id'] in batch]
        validator.validate_candidate(source, [dict(r, target=batch[r['id']]) for r in source], preserve)
        targets.update(batch)
        batches.append({'path': str(file), 'sha256': sha(file), 'reviewSha256': sha(file.with_name(file.name.replace('.targets.json', '.review.json'))), 'keys': len(batch)})
    eligible = known - protected
    draft = [dict(r, target=preserve.get(r['uid'], '' if not r['source'] else targets.get(r['id']))) for r in rows]
    # Content-addressed immutable generation; progress.json is the multi-output commit boundary.
    payload = ''.join(json.dumps(r, ensure_ascii=False) + '\n' for r in draft)
    generation = hashlib.sha256(payload.encode()).hexdigest()
    out = directory / 'generations' / generation
    out.mkdir(parents=True, exist_ok=True)
    artifacts = {out / f'text.{locale}.draft.jsonl': payload,
                 out / f'text.{locale}.translated.jsonl': ''.join(json.dumps(r, ensure_ascii=False) + '\n' for r in draft if r['id'] in targets)}
    for file, content in artifacts.items():
        if file.exists() and file.read_text() != content:
            raise ValueError('Immutable generation differs')
        if not file.exists():
            file.write_text(content)
    progress = {'locale': locale, 'phase': 'translate-edit', 'status': 'partial-draft' if set(targets) != eligible else 'draft-awaiting-editorial',
                'sourceOccurrences': len(rows), 'sourceDistinctKeys': len(known), 'totalTranslatableDistinctKeys': len(eligible),
                'translatedDistinctKeys': len(targets), 'translationPercent': round(100 * len(targets) / len(eligible), 3),
                'translatedOccurrences': sum(r['id'] in targets for r in rows),
                'untranslatedOccurrences': sum(r['target'] is None for r in draft), 'ambiguousSourceIds': sorted(ambiguous),
                'excludedCreditOccurrencesPreserved': len(preserve), 'emptySourceOccurrencesPreserved': sum(not r['source'] for r in rows),
                'sourceInputs': config['sourceInputs'], 'glossarySha256': sha(directory / 'glossary.json'),
                'batches': batches, 'artifactHashes': {str(p): sha(p) for p in artifacts},
                'draftFile': str(out / f'text.{locale}.draft.jsonl'), 'editorial': 'not-run', 'independentReview': 'not-run',
                'runtime': 'not-run; owner deferred rendering', 'sourceAcceptance': config['acceptance']['source'],
                'reviewEvidence': 'Author batch self-edit receipts; structural validation does not establish semantic acceptance'}
    temporary = directory / 'progress.tmp'
    temporary.write_text(json.dumps(progress, ensure_ascii=False, indent=2) + '\n')
    temporary.replace(directory / 'progress.json')
    print(json.dumps({k: progress[k] for k in ['locale', 'translatedDistinctKeys', 'totalTranslatableDistinctKeys', 'translationPercent']}))

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--run', type=Path, required=True)
    parser.add_argument('--locale', required=True)
    args = parser.parse_args()
    assemble(args.run.resolve(), args.locale)
