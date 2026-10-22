"""Bounded, version-bound packets for the shared localization corpus; no wording generation."""
import hashlib
import json
from pathlib import Path

def packet_view(value):
    """Lossless source display, with repeated case contracts interned once.

    The authoring packet stays unchanged on disk. This is a presentation of it,
    never a translation or a replacement for actual image/consumer inspection.
    """
    header = {k: value[k] for k in ['locale', 'phase', 'progress', 'sourceWords',
              'pendingCaseCount', 'uncommittedBatchFiles', 'dependencyFiles',
              'technicalSupplements'] if k in value}
    header['kind'] = 'packet'
    records = [header]
    contracts = {}
    fields = ['observedBehavior', 'invariant', 'adaptationRoute', 'acceptanceScenarios']
    for case in value['cases']:
        contract = {k: case[k] for k in fields if k in case}
        identity = json.dumps(contract, sort_keys=True, ensure_ascii=False)
        if identity not in contracts:
            contracts[identity] = len(contracts) + 1
            records.append(dict(kind='contract', ref=contracts[identity], **contract))
        records.append(dict(kind='case', contract=contracts[identity],
                            **{k: v for k, v in case.items() if k not in fields}))
    for row in value['sourceRows']:
        record = dict(kind='source', **{k: row[k] for k in ['uid', 'id', 'source']})
        if row.get('protectedTokens'):
            record['protectedTokens'] = row['protectedTokens']
        if row.get('existingTarget') is not None:
            record['existingTarget'] = row['existingTarget']
        records.append(record)
    return '\n'.join(json.dumps(row, ensure_ascii=False, separators=(',', ':')) for row in records)

def investigation_bindings(value):
    """Project only selected, hash-verified records; retain full raw graph at source."""
    selected = [case['caseId'].split('/')[-1] for case in value['cases'] if case['category'] == 'investigation']
    if not selected:return {}
    maps = [s for s in value.get('technicalSupplements', []) if s['kind'] == 'investigation-resource-map']
    if len(maps) != 1:raise ValueError('One verified investigation map required')
    source = maps[0]
    if sha(source['path']) != source['sha256']:raise ValueError('Investigation map changed')
    data = read(source['path'])['investigations']
    result = {}
    for key in selected:
        record = data[key]
        images = {}
        for label, binding in record['images'].items():
            if sha(binding['png']) != binding['pngSha256']:raise ValueError('Original image changed')
            images[label] = {k: binding[k] for k in ['png', 'pngSha256']}
        result[key] = dict(databaseRecord=record['databaseRecord'], images=images)
    return result

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def read(path):
    return json.loads(Path(path).read_text())

def committed_targets(run, locale):
    directory = run / 'locales' / locale
    progress = read(directory / 'progress.json')
    targets = {}
    for batch in progress.get('batches', []):
        file = Path(batch['path'])
        if sha(file) != batch['sha256']:
            raise ValueError('Committed authored batch changed: ' + str(file))
        review = file.with_name(file.name.replace('.targets.json', '.review.json'))
        if sha(review) != batch['reviewSha256']:
            raise ValueError('Committed review changed: ' + str(review))
        values = read(file)
        if targets.keys() & values.keys():
            raise ValueError('Overlapping committed batch IDs')
        targets.update(values)
    for path, fingerprint in progress.get('artifactHashes', {}).items():
        if sha(path) != fingerprint:
            raise ValueError('Committed generation changed: ' + path)
    return progress, targets

def case_entries(decisions):
    entries = {}
    for key in ['cases', 'reviewedCases', 'decisions']:
        for entry in decisions.get(key, []):
            if isinstance(entry, dict) and entry.get('caseId'):
                if entry['caseId'] in entries and entries[entry['caseId']] != entry:
                    raise ValueError('Conflicting case declarations')
                entries[entry['caseId']] = entry
    return entries

def complete_interrogation_packs(selected, registry, items):
    by_id = {}
    for item in items:
        if item['Id'] in by_id:
            raise ValueError('Duplicate interrogation database ID')
        by_id[item['Id']] = (item['GangId'], item['PackIndex'])
    selected_groups = set()
    for case in selected:
        if case.get('category') == 'interrogation':
            selected_groups.add(by_id[case['caseId'].split('/')[-1]])
    wanted = {item['Id'] for item in items if by_id[item['Id']] in selected_groups}
    registered = {case['caseId'].split('/')[-1] for case in registry if case.get('category') == 'interrogation'}
    if wanted - registered:
        raise ValueError('Interrogation pack has unregistered source members')
    selected_ids = {case['caseId'] for case in selected}
    return [case for case in registry if case['caseId'] in selected_ids or
            (case.get('category') == 'interrogation' and case['caseId'].split('/')[-1] in wanted)]

def ordinary_groups(rows):
    """Consecutive numeric scene IDs form whole families; named UI keys are independent units.

    A packet may contain multiple complete families. This is selection, not scene-context
    acceptance: authors still inspect actual story/database consumers before wording.
    """
    import re
    groups = []
    previous = None
    for row in rows:
        match = re.match(r'^([A-Za-z]+[0-9]+)(?:_|$)', row['id'])
        family = match.group(1) if match else row['id']
        if family != previous:
            groups.append([])
        groups[-1].append(row)
        previous = family
    return groups

def fits_image_budget(selected_images, additional_images, budget=24):
    # A whole case is indivisible. Its own larger image set remains allowed.
    return not selected_images or selected_images + additional_images <= budget

def packet(run, locale, case_limit=16, word_limit=2500):
    config = read(run / 'manifest.json')
    if locale not in config['locales'] or locale == 'ru':
        raise ValueError('Explicit configured non-Russian locale required')
    if not 1 <= case_limit <= 24 or not 1 <= word_limit <= 4000:
        raise ValueError('Packet limits out of bounds')
    directory = run / 'locales' / locale
    progress, targets = committed_targets(run, locale)
    rows = [json.loads(line) for line in (run / 'source.en.jsonl').read_text().splitlines()]
    by_uid = {row['uid']: row for row in rows}
    preserve = read(run / 'preserve.json')
    registry = read(run / 'special-scenes.json')
    supplements = Path(__file__).resolve().parent / 'technical-context.json'
    if not supplements.exists():supplements = run / 'technical-context.json'
    image_counts = {}
    if supplements.exists():
        for supplement in read(supplements)['supplements']:
            if supplement['kind'] == 'investigation-resource-map':
                if sha(supplement['path']) != supplement['sha256']:raise ValueError('Technical context supplement changed')
                image_counts = {key: len(record['images']) for key, record in read(supplement['path'])['investigations'].items()}
    case_ids = [case['caseId'] for case in registry['cases']]
    if len(set(case_ids)) != len(case_ids):
        raise ValueError('Duplicate registry case IDs')
    decision_file = directory / 'special-scene-decisions.json'
    decisions = read(decision_file) if decision_file.exists() else {}
    entries = case_entries(decisions)
    if entries and decisions.get('registrySha256') != sha(run / 'special-scenes.json'):
        raise ValueError('Case declarations refer to a different registry')
    if entries.keys() - set(case_ids):
        raise ValueError('Unknown declared case IDs')
    pending = []
    for case in registry['cases']:
        needed = set()
        for reference in case.get('sourceOccurrences', []):
            row = by_uid[reference['uid']]
            if row['id'] != reference['id'] or hashlib.sha256(row['source'].encode()).hexdigest() != reference['sourceSha256']:
                raise ValueError('Case/source binding differs: ' + case['caseId'])
            if row['source'] and row['uid'] not in preserve:
                needed.add(row['id'])
        # Selection only: a declaration never grants editorial or runtime acceptance.
        if case['caseId'] not in entries or not needed <= targets.keys():
            pending.append(case)
    committed_files = {Path(batch['path']).resolve() for batch in progress.get('batches', [])}
    uncommitted = sorted(str(p) for p in (directory / 'batches').glob('*.targets.json') if p.resolve() not in committed_files)
    selected = []
    selected_uids = set()
    words = 0
    selected_images = 0
    for case in pending:
        uids = {ref['uid'] for ref in case.get('sourceOccurrences', [])}
        additional = sum(len(by_uid[uid]['source'].split()) for uid in uids - selected_uids)
        image_count = image_counts.get(case['caseId'].split('/')[-1], 0) if case.get('category') == 'investigation' else 0
        if selected and (len(selected) >= case_limit or words + additional > word_limit
                         or not fits_image_budget(selected_images, image_count)):
            break
        selected.append(case)
        selected_uids |= uids
        words += additional
        selected_images += image_count
    # Question packs are semantic units, even when the registry lists individual questions.
    pack_db = Path(__file__).resolve().parent / 'GangInterrogationDatabase.json'
    if not pack_db.exists():
        pack_db = run.parents[1] / 'localization/assets/context/GangInterrogationDatabase.json'
    pack_dependency = {}
    if any(case.get('category') == 'interrogation' for case in selected):
        groups = complete_interrogation_packs(selected, registry['cases'], read(pack_db)['data']['Items'])
        selected = groups
        selected_uids = {ref['uid'] for case in selected for ref in case.get('sourceOccurrences', [])}
        words = sum(len(by_uid[uid]['source'].split()) for uid in selected_uids)
        pack_dependency[str(pack_db)] = sha(pack_db)
    stage = 'special-scene-preparation'
    if not pending:
        gate_file = directory / 'special-scene-gate.json'
        gate = read(gate_file) if gate_file.exists() else {}
        if (gate.get('status') == 'wording-reviewed' and gate.get('registrySha256') == sha(run / 'special-scenes.json')
                and decision_file.exists() and gate.get('decisionsSha256') == sha(decision_file)
                and gate.get('caseIds') == case_ids):
            stage = 'ordinary-translation'
            # Stable scene families stay whole, but independent short UI keys share a packet.
            # The old prefix boundary emitted singleton packets for nearly every named UI key.
            missing = [row for row in rows if row['source'] and row['uid'] not in preserve and row['id'] not in targets]
            groups = ordinary_groups(missing)
            for group in groups:
                additional = sum(len(row['source'].split()) for row in group)
                if selected_uids and (words + additional > word_limit or len(selected_uids) + len(group) > 180):
                    break
                selected_uids.update(row['uid'] for row in group)
                words += additional
        else:
            stage = 'special-scene-gate-review'
    source = [dict(row, existingTarget=targets.get(row['id'])) for row in rows if row['uid'] in selected_uids]
    dependencies = {d['file']: d['sha256'] for case in selected for d in case.get('dependencies', [])}
    dependencies.update(pack_dependency)
    result = {'locale': locale, 'phase': stage, 'progress': {k: progress.get(k) for k in ['translatedDistinctKeys', 'totalTranslatableDistinctKeys', 'translationPercent']},
              'registrySha256': sha(run / 'special-scenes.json'), 'sourceSha256': sha(run / 'source.en.jsonl'),
              'declaredPreparedCases': len(entries), 'pendingCaseCount': len(pending),
              'selectionOnly': 'Case declarations select context; they do not establish semantic/editorial/runtime acceptance.',
              'uncommittedBatchFiles': uncommitted,
              'cases': [dict({k: case[k] for k in ['caseId', 'category', 'title', 'observedBehavior', 'invariant', 'adaptationRoute', 'acceptanceScenarios'] if k in case}, sourceUids=[ref['uid'] for ref in case.get('sourceOccurrences', [])]) for case in selected],
              'dependencyFiles': dependencies, 'sourceRows': source, 'sourceWords': words,
              'limits': {'maxCases': case_limit, 'targetSourceWords': word_limit, 'targetInvestigationImages': 24, 'selectedInvestigationImages': selected_images, 'wholeCaseMayExceedWordTarget': True},
              'nextAction': 'Reconcile uncommitted files first; use only this packet plus necessary linked database/consumer context. Never print the full registry or full decisions.'}
    # Frozen helpers consume their own immutable supplement pointer, never the mutable checkout pointer.
    supplements = Path(__file__).resolve().parent / 'technical-context.json'
    if not supplements.exists():
        supplements = run / 'technical-context.json'
    if supplements.exists():
        result['technicalSupplements'] = read(supplements)['supplements']
        for supplement in result['technicalSupplements']:
            if sha(supplement['path']) != supplement['sha256']:
                raise ValueError('Technical context supplement changed')
            if supplement.get('kind') == 'bounded-puzzle-context':
                for path, fingerprint in read(supplement['path'])['evidence'].items():
                    if sha(path) != fingerprint:raise ValueError('Puzzle evidence changed: '+path)
    encoded = json.dumps(result, ensure_ascii=False, separators=(',', ':'))
    if len(encoded) > 100000:
        raise ValueError('Oversized coherent packet: request a smaller case limit; do not truncate')
    return result
