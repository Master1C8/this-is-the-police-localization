#!/usr/bin/env python3
"""Flag literal square brackets for review against GenericMessageWindow grammar."""
import argparse
import hashlib
import json
from pathlib import Path

from localization_inventory import source_rows, source_inputs

ROOT = Path(__file__).resolve().parents[1]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--candidate', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    if args.output.exists():
        raise ValueError('Earlier evidence must remain immutable')
    assets = ROOT / 'localization/assets'
    source = source_rows(assets)
    target = [json.loads(line) for line in args.candidate.read_text().splitlines()]
    if len(source) != len(target):
        raise ValueError('Incomplete candidate')
    findings = []
    for original, translated in zip(source, target):
        if any(original[k] != translated[k] for k in original if k != 'target'):
            raise ValueError('Source identity changed: ' + original['uid'])
        if not isinstance(translated['target'], str):
            raise ValueError('Missing target: ' + original['uid'])
        if any(c in original['source'] + translated['target'] for c in '[]'):
            findings.append({
                'uid': original['uid'], 'id': original['id'],
                'source': original['source'], 'target': translated['target'],
                'status': 'needs-actual-sink-review; not automatically an error',
            })
    consumer = ROOT / 'localization/review/ui-code/GenericMessageWindow.cs'
    result = {
        'kind': 'literal-bracket-safety-preflight-not-semantic-or-runtime-acceptance',
        'sourceInputs': source_inputs(assets),
        'candidateSha256': sha(args.candidate),
        'consumer': {'path': str(consumer.relative_to(ROOT)), 'sha256': sha(consumer)},
        'occurrences': len(source),
        'literalBracketCandidates': findings,
        'status': 'no-literal-brackets' if not findings else 'sink-review-required',
        'grammar': 'GenericMessageWindow strips [employeeId] into employee cards. Runtime-appended IDs are technical and remain outside authored linguistic text.',
        'limitation': 'Does not execute C# or prove valid dynamic employee IDs, backlog persistence, caller coverage or gameplay.',
    }
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps({'occurrences': len(source), 'literalBracketCandidates': len(findings), 'status': result['status']}))


if __name__ == '__main__':
    main()
