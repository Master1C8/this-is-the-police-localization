#!/usr/bin/env python3
"""Consolidate retained source-role evidence; never infer semantic or native acceptance."""
import argparse
import collections
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
def read(path): return json.loads((ROOT/path).read_text())
def sha(path): return hashlib.sha256((ROOT/path).read_bytes()).hexdigest()
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--ui-evidence',required=True)
parser.add_argument('--output',required=True)
args=parser.parse_args()
ui_path = args.ui_evidence
ui = read(ui_path)
for item in ui['inputs']:
    assert sha(item['path']) == item['sha256'], item['path']
assert ui['textObjects'] == 2178 and ui['unexplainedTextObjects'] == 0
assert ui['reviewedControllerObjects'] + ui['mainTableLocalizedObjects'] + ui['supplementalObjects'] == 2178
assert ui['fixedLogicalUIIncluded'] == 47
code_path = 'localization/review/code-discovery-bucket-reconciliation-01.json'
code = read(code_path)
for path, expected in code['evidence'].items(): assert sha(path) == expected, path
assert code['reconciledRecords'] == 4058 and code['unclassifiedRecords'] == 0
keys = read('localization/review/text-key-role-closure-01.json')
key_counts = collections.Counter(row['status'] for row in keys['checks'])
assert key_counts == {'static-key-source-and-target-present':565,'dynamic-lookup-argument-not-display-prose':137}
decisions_path = 'localization/review/ui-source-decisions.json'
decisions = read(decisions_path)
assert len(decisions['groups']) == 137
assert decisions['status'] == 'all137UIgroups-have-current-source-origin-or-explicit-scope-decisions; final-consolidated-gate-pending'
source_paths = ['localization/assets/text/source.en.jsonl','localization/assets/text/extensions/ui-source.en.jsonl','localization/assets/text/extensions/code-source.en.jsonl']
source = [json.loads(line) for path in source_paths for line in (ROOT/path).read_text().splitlines()]
target_path = 'localization/ru/text.ru.draft.jsonl'
target = [json.loads(line) for line in (ROOT/target_path).read_text().splitlines()]
assert len(source) == len(target) == 10297
assert [len((ROOT/path).read_text().splitlines()) for path in source_paths] == [10235,47,15]
for original, translated in zip(source,target):
    for key in ['uid','ordinal','id','source','protectedTokens']:
        assert original[key] == translated[key], (key, original['uid'])
    assert isinstance(translated['target'],str)
    assert not original['source'] or translated['target'], original['uid']
assert sha(target_path) == '1b31ca900e66a14fcb8bed6070f1863e869293e189692b649eb9788c8e3c6259'
closures = sorted({str(path.relative_to(ROOT)) for pattern in ['ru-ui-*-closure-*/review*.json','ru-ui-*-scope-*/review*.json'] for path in (ROOT/'localization/review').glob(pattern)})
closures.append('localization/review/ru-ui-upstream-closure-02/supplemental-consolidation.json')
assert len(closures) == 16
report = {
 'kind':'consolidated-current-source-inventory-and-role-gate',
 'status':'source-binding-closed-for-pinned-build; semantic-runtime-release-gates-separate',
 'candidateSha256':sha(target_path),
 'sourceInventory':{path:sha(path) for path in source_paths},
 'counts':{'sourceOccurrences':10297,'mainOccurrences':10235,'mainUniqueIds':10210,'supplementalUI':47,'supplementalCode':15,'visibleTextObjects':2178,'controllerGroups':137,'discoveredCodeLiteralRecords':4058,'unexplainedUIObjects':0,'unclassifiedCodeRecords':0,'nonemptySourceWithEmptyTarget':0},
 'retainedEvidence':{path:sha(path) for path in [ui_path,decisions_path,code_path,'localization/review/code-no-invocation-role-review-01.json','localization/review/text-key-role-closure-01.json']+closures},
 'qualifications':[
  'Closure means every exported source occurrence/object and discovered literal has an explained source role or explicit scope decision in this pinned macOS build.',
  'Dynamic ID construction, aliases and caller paths use their bounded retained receipts; this aggregation performs no new semantic reading.',
  'Eight original empty CrimeType codes and 29 absent optional female result keys remain classified source placeholders/fallbacks, not invented text.',
  'Three null-target localizers retain their exact object-specific decisions; a null pointer is not silently counted as translated text.',
  'Editor-only/unreachable test messages, user-entered text, technical symbols, excluded platforms, credits and artwork retain recorded scope decisions.',
  'Stored historical backlog strings are preserved rendered user-save content; the base game does not retrotranslate those old strings.',
  'Source-binding closure is not exhaustive native UI traversal, full semantic audit, renderer acceptance, independent review or release completion.'
 ],
 'newSemanticReadsCredited':0,
 'recipeSha256':sha('scripts/consolidate-ru-source-gate.py')
}
out=ROOT/args.output
out.resolve().relative_to(ROOT/'localization/review')
assert not out.exists()
out.write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps({'status':report['status'],'counts':report['counts'],'output':str(out)}))
