#!/usr/bin/env python3
"""Enumerate correction dependencies from stable IDs, owning cases and shared consumers."""
import hashlib
import argparse
import json
import re
import unicodedata
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CYCLE = ROOT / 'localization/review/ru-correction-cycle-01'
DEST = CYCLE / 'closure-01'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def normalized(text):
    return ' '.join(unicodedata.normalize('NFKC', text).casefold().translate(
        str.maketrans({'’': "'", '‘': "'", '–': '-', '—': '-', '‑': '-', '“': '"', '”': '"'})).split())

def main():
    global DEST
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--revision', type=int, choices=[1, 2], default=1)
    args = parser.parse_args()
    DEST = CYCLE / ('closure-01' if args.revision == 1 else 'closure-02')
    assert not DEST.exists(), 'Never replace an earlier closure'
    selected = CYCLE / 'selected-draft-02.jsonl'
    rows = [json.loads(line) for line in selected.read_text().splitlines()]
    assert sha(ROOT / 'localization/ru/text.ru.draft.jsonl') == sha(selected)
    changes = json.loads((CYCLE / 'selected-corrections-02.json').read_text())
    by_uid = {row['uid']: row for row in rows}
    by_key = {}
    for row in rows:
        by_key.setdefault(row['id'], []).append(row['uid'])
    components = {name: {} for name in ['changed', 'owning-context', 'repetitions', 'concepts-referents', 'runtime-bindings', 'mandatory-regressions']}
    def add(component, uid, reason):
        assert uid in by_uid, uid
        reasons = components[component].setdefault(uid, [])
        if reason not in reasons:
            reasons.append(reason)
    def keys(component, predicate, reason):
        for row in rows:
            if predicate(row):
                add(component, row['uid'], reason)
    changed_keys = {item['id'] for item in changes}
    for item in changes:
        add('changed', item['uid'], 'adjudicated authored replacement')
    # Full source-key families are actual call/case consumers, not JSON adjacency.
    family_rules = set()
    for key in changed_keys:
        match = re.match(r'^(?:CRIME|QUEST)(\d{4})_', key)
        if match:
            code = match.group(1)
            family_rules.add(('call', code))
        family_pattern = r'^(INVEST\d{4}|SIDE\d{4}|CLIMAX\d{4})_' if args.revision == 1 else r'^(INVEST\d{4}|SIDE\d{4}|CLIMAX\d{4}|INFACE\d{3}|ATTICUS\d{4}|LABOUR\d{4}|WAR\d{4}|SEND\d{4}|HEAR\d{4}|PRESS\d{4}|COP\d{4})_'
        match = re.match(family_pattern, key)
        if match:
            family_rules.add(('prefix', match.group(1)))
    for kind, value in sorted(family_rules):
        prefixes = ('CRIME' + value + '_', 'QUEST' + value + '_') if kind == 'call' else (value + '_',)
        keys('owning-context', lambda row: row['id'].startswith(prefixes), 'complete owning family: ' + ','.join(prefixes))
    scenes_path = ROOT / 'localization/assets/context/StorySceneDatabase.json'
    scenes = json.loads(scenes_path.read_text())['data']['Items']
    owners = {item['Id'] + '_TEXT': item['SceneId'] for item in scenes}
    affected_scenes = {owners[key] for key in changed_keys if key in owners}
    keys('owning-context', lambda row: owners.get(row['id']) in affected_scenes,
         'actual StorySceneDatabase timeline owning a changed utterance')
    # Retain explicit contextual proofs and the named film callback.
    explicit = ['CRIME0445_REPORT', 'CRIME0564_DESC', 'MURDER5_TEXT', 'NEWS0198_TEXT',
                'INVEST0063_DESC', 'GANG0010_MEMBER3', 'INVEST0049_LOCATIONDESC1']
    for key in explicit:
        assert key in by_key, key
        for uid in by_key[key]:
            add('owning-context', uid, 'explicit attribution, repetition, callback or actor proof')
    changed_source = {normalized(by_uid[item['uid']]['source']) for item in changes}
    keys('repetitions', lambda row: bool(row['source']) and normalized(row['source']) in changed_source,
         'exact source repetition with whitespace, quote and hyphen normalization')
    # Bounded lexical defect classes include variants, not only one literal spelling.
    concepts = {
        'weapon specificity': r'\b(?:guns?|handguns?|firearms?|machine[ -]?guns?|shotguns?|automatic rifles?)\b',
        'dozen quantity': r'\bdozens?\b',
        'nursing role and labels': r'\b(?:nurses?|nursing)\b',
        'inference qualifiers': r'\bapparently\b',
        'shared film title': r'\bhard[ -]?boiled women\b',
        'twice-fried food callback': r'\brefried\b',
        'explosive garment': r'\b(?:suicide vests?|burqas?)\b',
    }
    for concept, pattern in concepts.items():
        expression = re.compile(pattern, re.I)
        keys('concepts-referents', lambda row: bool(expression.search(normalized(row['source']))), concept)
    proposals = [json.loads(line) for line in (CYCLE / 'proposal-rows.jsonl').read_text().splitlines()]
    gender_sources = [normalized(row['source']) for row in proposals
                      if re.search(r'gender|sex|referent|agreement', row.get('type', '') + ' ' + row.get('reason', ''), re.I)]
    references = json.loads((ROOT / 'source/reference-list.json').read_text())['entries']
    affected_references = []
    for entry in references:
        term = normalized(entry['term'])
        if len(term) >= 4 and any(term in source for source in gender_sources):
            affected_references.append(entry['id'])
            keys('concepts-referents', lambda row: term in normalized(row['source']),
                 'affected named referent: ' + entry['id'])
    keys('runtime-bindings', lambda row: row['id'].startswith('RGI') and '_FRAME' in row['id'],
         'all caption arguments of the three changed evidence templates')
    keys('runtime-bindings', lambda row: row['id'].startswith('GANG') and ('_MEMBER' in row['id'] or row['id'].endswith('_NAME')),
         'gang/member values bound by shared first-member window; includes every possible last index')
    keys('runtime-bindings', lambda row: '<RandomSurname>' in row['source'] or '<RandomAsianCop>' in row['source'],
         'shared dynamic employee-name replacement surface')
    if args.revision == 2:
        # These actors are bound by offer IDs rather than named in their prose.
        # Include the related contact fields, not every line naming Jack/Rogers.
        keys('concepts-referents', lambda row: row['id'].startswith('LABOUR'),
             'Avi Carlos contact binding: first-person agreement risk across union offers')
        keys('concepts-referents', lambda row: row['id'].startswith('INFACE002_'),
             'Chef Mastroianni contact binding: name/title/offer authored as separate fields')
        keys('runtime-bindings', lambda row: row['id'].startswith(('Snitch', 'SmartAss')),
             'shared employee selector warning/refusal sibling templates and labels')
    catalog_path = ROOT / 'localization/review/mandatory-regressions.json'
    catalog = json.loads(catalog_path.read_text())
    for rule in catalog['rules']:
        for key in rule.get('canonicalSelector', {}).get('ids', []):
            assert key in by_key, key
            for uid in by_key[key]:
                add('mandatory-regressions', uid, rule['id'] + ': ' + rule['surface'])
    closure = set().union(*(set(values) for values in components.values()))
    ordered = [row['uid'] for row in rows if row['uid'] in closure]
    changed = [row['uid'] for row in rows if row['id'] in changed_keys]
    assert len(changed) == len(changes) == 207
    DEST.mkdir()
    artifacts = {}
    def put(name, payload):
        path = DEST / name
        path.write_bytes(payload)
        artifacts[name] = {'sha256': sha(path), 'bytes': len(payload)}
    put('changed-ids.txt', ''.join(uid + '\n' for uid in changed).encode())
    put('closure-ids.txt', ''.join(uid + '\n' for uid in ordered).encode())
    delta = None
    if args.revision == 2:
        previous = CYCLE / 'closure-01'
        prior_manifest = json.loads((previous / 'manifest.json').read_text())
        expected = prior_manifest['artifacts']['closure-ids.txt']['sha256']
        assert sha(previous / 'closure-ids.txt') == expected
        prior_ids = set((previous / 'closure-ids.txt').read_text().splitlines())
        assert prior_ids <= closure, 'Still-applicable dependencies were lost'
        added = [row['uid'] for row in rows if row['uid'] in closure - prior_ids]
        removed = [row['uid'] for row in rows if row['uid'] in prior_ids - closure]
        put('added-ids.txt', ''.join(uid + '\n' for uid in added).encode())
        put('removed-ids.txt', ''.join(uid + '\n' for uid in removed).encode())
        delta = {'previousDirectory': str(previous.relative_to(ROOT)),
                 'previousManifestSha256': sha(previous / 'manifest.json'),
                 'addedOccurrences': len(added), 'removedOccurrences': len(removed),
                 'reason': 'Repair owning-offer/hearing/press/personnel family selectors and indirect contact/selected-employee bindings. Original closure had not been reviewed, so complete current closure review remains pending.'}
    for name, values in components.items():
        records = [{'uid': row['uid'], 'id': row['id'], 'reasons': values[row['uid']]} for row in rows if row['uid'] in values]
        put(name + '.json', (json.dumps(records, ensure_ascii=False, indent=2) + '\n').encode())
    changes_by_uid = {item['uid']: item for item in changes}
    review = [dict(by_uid[uid], previousTarget=changes_by_uid[uid]['before'] if uid in changes_by_uid else by_uid[uid]['target'],
                   components=[name for name, values in components.items() if uid in values]) for uid in ordered]
    put('review-rows.jsonl', ''.join(json.dumps(row, ensure_ascii=False) + '\n' for row in review).encode())
    inputs = ['localization/assets/text/source.en.jsonl', 'localization/assets/text/extensions/ui-source.en.jsonl',
              'localization/assets/text/extensions/code-source.en.jsonl', 'source/glossary.draft.json', 'source/glossary-ru.json',
              'source/reference-list.json', 'localization/assets/context/StorySceneDatabase.json',
              'localization/review/mandatory-regressions.json', 'localization/review/ru-semantic-audit-01/full-read-coverage-01.json',
              'localization/review/ru-correction-cycle-01/application-receipt.json',
              'scripts/build-ru-correction-closure.py', '/Users/antonkrutov/.codex/instructions/game-localization-audit-workflow.md']
    receipt = {'kind': 'first-applied-correction-dependency-closure', 'candidateSha256': sha(selected),
        'inputs': [{'path': name, 'sha256': sha(ROOT / name)} for name in inputs],
        'changedOccurrences': len(changed), 'closureOccurrences': len(ordered),
        'nonemptyClosureOccurrences': sum(bool(by_uid[uid]['source']) for uid in ordered),
        'componentCounts': {name: len(values) for name, values in components.items()},
        'affectedStoryTimelines': sorted(affected_scenes), 'affectedSecondaryReferences': affected_references,
        'artifacts': artifacts, 'newline': 'UTF-8 LF; every nonempty list ends in LF',
        'selectorStatus': 'constructed; model reconciliation and dependency review pending',
        'semanticStatus': 'not a new semantic read or independent acceptance',
        'mandatoryRegressions': 'All15 catalog rules remain required; all-scope rules are hashed runtime/context requirements, not inflated semantic UID coverage.',
        'runtimeContext': 'Nontranslatable consumer code and case metadata remain separately hashed in consumer-preflight/adjudication receipts; never create fake translation IDs.',
        'nextReview': 'Reconcile selector with actual consumer topology; then review closure. No prior applied closure exists; next cycle must preserve this exact UID list and compute exact delta.'}
    if delta:
        receipt['selectorRepair'] = delta
        receipt['nextReview'] = 'First closure has not been semantically reviewed; review complete repaired current closure. Preserve immutable previous and current lists for future exact delta cycles.'
    (DEST / 'manifest.json').write_text(json.dumps(receipt, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps({key: receipt[key] for key in ['changedOccurrences', 'closureOccurrences', 'nonemptyClosureOccurrences', 'componentCounts']}, indent=2))

if __name__ == '__main__':
    main()
