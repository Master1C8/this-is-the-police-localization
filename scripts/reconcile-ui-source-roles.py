#!/usr/bin/env python3
"""Reconcile every exported UI text object with reviewed source-origin evidence."""
import argparse
from collections import defaultdict
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CODE = Path('/private/tmp/police-localization-code-20261021')


def read(name):
    return json.loads((ROOT / name).read_text())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def identity(row):
    return row['asset'], row['pathId']


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--reuse-code-evidence', type=Path,
                        help='Retain reviewed code evidence only after matching its pins and original assembly')
    args = parser.parse_args()
    assert not args.output.exists(), 'Keep prior evidence immutable'
    trace_name = 'localization/review/ui-consumers.json'
    decisions_name = 'localization/review/ui-source-decisions.json'
    localizers_name = 'localization/assets/ui-localizers.json'
    candidates_name = 'localization/review/ui-extra-source-candidates.json'
    trace, decisions = read(trace_name), read(decisions_name)
    assert len(decisions['groups']) == 137
    assert sha(ROOT / trace_name) == decisions['traceSha256']
    indexed = {identity(row): row for row in trace['rows']}
    assert len(indexed) == len(trace['rows']) == 2178
    group_map = defaultdict(list)
    for index, group in enumerate(decisions['groups']):
        for row in group['objects']:
            key = identity(row)
            assert key in indexed, key
            group_map[key].append(index)

    source_name = 'localization/assets/text/source.en.jsonl'
    source = defaultdict(list)
    for row in map(json.loads, (ROOT / source_name).read_text().splitlines()):
        source[row['id']].append(row)
    localizers = {identity(row): row for row in read(localizers_name)}
    candidates = {identity(row): row for row in read(candidates_name)['rows']}
    fixed = {identity(row) for index in [37, 136] for row in decisions['groups'][index]['objects']}
    assert fixed == set(candidates) and len(fixed) == 47
    extensions_name = 'localization/assets/text/extensions/ui-source.en.jsonl'
    extensions = {row['uid']: row for row in map(json.loads, (ROOT / extensions_name).read_text().splitlines())}
    for key, candidate in candidates.items():
        row = extensions[candidate['uid']]
        assert row['source'] == candidate['source'] == indexed[key]['value']
        assert row['binding']['asset'] == key[0] and row['binding']['pathId'] == key[1]

    beta = {('level0', n) for n in [371, 376, 391, 481]} | {
        ('resources.assets', n) for n in [42697, 42880, 53770, 53862]}
    evidence = {('resources.assets', n) for n in [47035, 50265, 51649]}
    dropdown = {('resources.assets', n) for n in [55232, 55255]}
    records = []
    supplemental, localized = set(), set()
    for key, row in indexed.items():
        binding = {'asset': key[0], 'pathId': key[1],
                   'initialValueSha256': hashlib.sha256(row['value'].encode()).hexdigest()}
        if key in group_map:
            binding.update(role='existing-reviewed-controller-group', groupIndices=group_map[key])
        else:
            refs = [r for r in row['references'] if r['controller'] == 'UITextLocalizer']
            if refs:
                keys = []
                for ref in refs:
                    controller = localizers[(key[0], ref['controllerPathId'])]['data']
                    assert controller['Text'] == {'m_FileID': 0, 'm_PathID': key[1]}
                    assert controller['TextId'] in source
                    keys.append(controller['TextId'])
                localized.add(key)
                binding.update(role='main-table-UITextLocalizer', keys=keys)
            else:
                supplemental.add(key)
                if key in beta:
                    assert row['path'].startswith('BetaOverlay/BugReportWindow/')
                    binding['role'] = 'beta-overlay-disabled-by-pinned-build-flag'
                elif key in evidence:
                    assert row['value'] == ''
                    assert any(r['controller'] in ['SerialKillerLeftPage', 'SerialKillerEvidenceReportWindow']
                               and r['field'] == '/EvidenceText' for r in row['references'])
                    binding['role'] = 'empty-template-replaced-by-localized-murder-evidence-or-hidden'
                else:
                    assert key in dropdown and row['value'] == 'Option A', key
                    assert any(r['controller'] == 'PlayStorySceneButton' and r['field'] == '/DropDown'
                               for r in row['ancestorReferences'])
                    binding['role'] = 'dropdown-options-replaced-by-protected-story-scene-IDs'
        records.append(binding)
    assert supplemental == beta | evidence | dropdown
    assert len(group_map) == 1204 and len(localized) == 961 and len(supplemental) == 13
    null_localizers = []
    for key, row in localizers.items():
        if row['data']['Text']['m_PathID'] == 0:
            null_localizers.append({'asset': key[0], 'pathId': key[1], 'textId': row['data']['TextId']})
        else:
            assert (key[0], row['data']['Text']['m_PathID']) in localized
    assert len(null_localizers) == 3
    assert read('localization/review/build-flags.json')['showBetaOverlay'] == 0
    code_inventory = read('localization/review/code-source-inventory-01.json')
    pinned = {row['path']: row['sha256'] for row in code_inventory['inputs']}
    code_names = ['UITextLocalizer.cs', 'BuildVersionOverlay.cs', 'PlayStorySceneButton.cs',
                  'SerialKillerLeftPage.cs', 'SerialKillerEvidenceReportWindow.cs',
                  'SerialKillerMurder.cs', 'Mp3DLocationCalculator.cs', 'GoogleDataConnector.cs']
    code_reuse = None
    if args.reuse_code_evidence:
        previous_path = args.reuse_code_evidence.resolve()
        previous_path.relative_to(ROOT/'localization/review')
        previous = json.loads(previous_path.read_text())
        retained = {r['file']:r['sha256'] for r in previous['codeEvidence']}
        assert retained == {name:pinned[name] for name in code_names}
        provenance = read('localization/review/code-source-inventory-01.provenance.json')
        assert provenance['inventorySha256'] == sha(ROOT/'localization/review/code-source-inventory-01.json')
        assembly = Path('/Applications/This Is the Police.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll')
        assert sha(assembly) == provenance['sourceAssemblySha256']
        code_reuse = {'priorEvidenceSha256':sha(previous_path),
                      'sourceAssemblySha256':sha(assembly),
                      'boundary':'Unchanged original assembly and identical per-file pins retain prior code review; no new semantic reads credited. Temporary decompiler directory is not required for this status reconciliation.'}
    else:
        for name in code_names:
            assert sha(CODE / name) == pinned[name]
    inputs = [trace_name, decisions_name, localizers_name, candidates_name, source_name, extensions_name,
              'localization/review/build-flags.json', 'localization/review/text-key-role-closure-01.json']
    result = {
        'kind': 'complete-UI-object-origin-partition-not-complete-semantic-or-runtime-acceptance',
        'inputs': [{'path': name, 'sha256': sha(ROOT / name)} for name in inputs],
        'codeEvidence': [{'file': name, 'sha256': pinned[name]} for name in code_names],
        'retainedCodeEvidence': code_reuse,
        'textObjects': len(records), 'reviewedControllerObjects': len(group_map),
        'controllerGroupOverlapObjects': sum(len(v) > 1 for v in group_map.values()),
        'mainTableLocalizedObjects': len(localized), 'supplementalObjects': len(supplemental),
        'fixedLogicalUIIncluded': len(fixed), 'unexplainedTextObjects': 0,
        'nullTargetLocalizers': null_localizers, 'records': records,
        'supplementalBoundaryFindings': [
            'BetaOverlay is disabled/destroyed by BuildVersionOverlay.Awake with the pinned false flag.',
            'Evidence fields receive SerialKillerMurder.EvidenceText: SerialKillerEvidence5Text for MURDER5, otherwise empty. Hidden when evidence is absent.',
            'PlayStorySceneButton.Start clears Dropdown options and supplies protected scene IDs; Option A is a template value.',
            'Two failed Mp3DLocationCalculator reads do not hide a text sink: complete source contains only map transforms, coordinate settings and location IDs.',
            'Failed GoogleDataConnector payload read does not establish missing logical UI: fixed displayed statuses are already in the shared code extension; its display sink is UpdateDataButton.'
        ],
        'limits': [
            'Existing group decisions retain their recorded upstream/caller and runtime qualifications.',
            'This reconciles the exported UI object set, not all special-scene meaning or visual dependencies.',
            'No source inventory, authored target or original game file changed.'
        ],
        'independentReview': 'not performed', 'fullSourceGate': 'pending consolidated closure'
    }
    args.output.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps({key: result[key] for key in ['textObjects', 'reviewedControllerObjects',
                      'mainTableLocalizedObjects', 'supplementalObjects', 'unexplainedTextObjects']}))


if __name__ == '__main__':
    main()
