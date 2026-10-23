#!/usr/bin/env python3
"""Bounded multilingual editorial work, sharing six slots with the live draft queue.

This tool never generates translated wording or credits machine checks as a read.
It freezes itself before dispatch; workers only write their assigned review directory.
"""
import argparse
import datetime
import fcntl
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import re
import shutil
import signal
import subprocess
import sys
import time

ROOT = Path('/Users/antonkrutov/Desktop/This is police')
RUN = ROOT / 'localization/multilingual'
BASE = RUN / 'finalization'
PYTHON = ROOT / '.venv-localization/bin/python'
CODEX = '/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex'
VERSION = 'editorial-v13'
TOOL = BASE / VERSION / 'finalize-localizations.py'
MODEL = 'gpt-6.1-sol'


def now():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()


def read(path):
    def unique(pairs):
        result = {}
        for key, value in pairs:
            if key in result:
                raise ValueError('Duplicate JSON key: ' + key)
            result[key] = value
        return result
    return json.loads(Path(path).read_text(), object_pairs_hook=unique)


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def write(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + '.tmp-' + str(os.getpid()))
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')
    temporary.replace(path)


def archive_request(path, data=None):
    """Preserve exact operational request bytes before any pointer replacement."""
    path = Path(path)
    data = path.read_bytes() if data is None else data
    digest = hashlib.sha256(data).hexdigest()
    target = path.parent / 'repair-request-history' / digest / 'repair-request.json'
    if target.exists() and target.read_bytes() != data:
        raise ValueError('Immutable request archive differs')
    if not target.exists():
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
    return target


def verify_bound_file(path, fingerprint):
    """Resolve ONLY a locale's mutable request to hash-identical archived bytes."""
    path = Path(path)
    if path.is_file() and sha(path) == fingerprint:
        return path
    try:
        relative = path.relative_to(BASE / 'locales')
    except ValueError:
        raise ValueError('Bound input hash mismatch: ' + str(path))
    if len(relative.parts) != 2 or relative.parts[1] != 'repair-request.json':
        raise ValueError('Bound input hash mismatch: ' + str(path))
    snapshot = path.parent / 'repair-request-history' / fingerprint / 'repair-request.json'
    if not re.fullmatch('[0-9a-f]{64}', fingerprint) or not snapshot.is_file() or sha(snapshot) != fingerprint:
        raise ValueError('Exact historical request snapshot missing or changed')
    return snapshot


def module(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    result = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(result)
    return result


def frozen_module(name, filename):
    return module(name, BASE / VERSION / filename)


def verified_manifest():
    # The original manifest is an input of accepted historical review handoffs.
    # A later execution revision must never overwrite it.
    path = BASE / VERSION / 'manifest.json'
    manifest = read(path if path.exists() else BASE / 'manifest.json')
    for path, fingerprint in manifest['files'].items():
        if sha(path) != fingerprint:
            raise ValueError('Frozen finalization dependency changed: ' + path)
    return manifest


def process_inventory():
    result = subprocess.run(['ps', '-axo', 'pid=,ppid=,command='], capture_output=True, text=True, check=True)
    return {int(parts[0]): (int(parts[1]), parts[2])
            for line in result.stdout.splitlines() if len(parts := line.strip().split(None, 2)) == 3}


def process_exited(pid):
    result=subprocess.run(['ps','-p',str(pid),'-o','stat='],capture_output=True,text=True)
    if result.returncode not in (0,1):raise ValueError('Unable to verify coordinator process state')
    return result.returncode==1 or not result.stdout.strip() or result.stdout.lstrip().startswith('Z')


def draft_reservations(state, processes):
    """Reserve even between requests: a surviving coordinator can immediately redispatch."""
    terminal = {'draft-finished-awaiting-editorial'}
    coordinator = processes.get(state.get('pid'))
    live = bool(coordinator and str(RUN) in coordinator[1] and 'localization-cli.py resume' in coordinator[1])
    reservations = sum(task.get('status') not in terminal for task in state['tasks'].values()) if live else 0
    active = []
    for locale, task in state['tasks'].items():
        proc = processes.get(task.get('workerPid'))
        expected = str(Path(task['activeAttempt']) / 'result.txt') if task.get('activeAttempt') else None
        if proc and expected and expected in proc[1] and 'codex exec ' in proc[1]:
            active.append(locale)
    return max(reservations, len(active)), active


def usage(session):
    if not session:
        return {k: 0 for k in ('input_tokens', 'cached_input_tokens', 'output_tokens', 'reasoning_output_tokens')}
    return frozen_module('final_monitor_usage', 'monitor-localization.py').latest_usage(session, {})


def usage_delta(before, after):
    keys = ('input_tokens', 'cached_input_tokens', 'output_tokens', 'reasoning_output_tokens')
    if before is None or after is None or any(k not in before or k not in after or after[k] < before[k] for k in keys):
        return None
    out = {k: after[k] - before[k] for k in keys}
    out['total_tokens'] = out['input_tokens'] + out['output_tokens']
    return out


def session_from_events(path):
    ids = set()
    if path.exists():
        for line in path.read_text().splitlines():
            try:
                event = json.loads(line)
            except ValueError:
                continue
            if event.get('type') == 'thread.started':
                ids.add(event['thread_id'])
    if len(ids) > 1:
        raise ValueError('Several sessions in one attempt')
    return next(iter(ids), None)


def prepare():
    if BASE.exists():
        raise ValueError('Existing finalization must be inspected and resumed, never overwritten')
    config = read(RUN / 'manifest.json')
    gate_path = ROOT / 'localization/review/ru-source-gate-consolidation-02.json'
    gate = read(gate_path)
    for path, fingerprint in gate['sourceInventory'].items():
        if sha(ROOT / path) != fingerprint:
            raise ValueError('Shared source differs from closed Russian source gate')
    for item in config['sourceInputs']:
        if gate['sourceInventory']['localization/assets/' + item['path']] != item['sha256']:
            raise ValueError('Draft inventory differs from source-role closure')
    master = Path('/Users/antonkrutov/Desktop/SiteForMods/data/games/this-is-the-police')
    if sha(master / 'glossary.json') != sha(RUN / 'glossary.en.json'):
        raise ValueError('Canonical glossary changed; reconcile affected locales before reviewing')
    canonical = read(master / 'glossary-translations.json')
    for locale in config['locales']:
        if read(RUN / 'locales' / locale / 'glossary.json')[locale] != canonical[locale]:
            raise ValueError('Canonical target glossary differs: ' + locale)
    BASE.mkdir()
    frozen = BASE / VERSION
    frozen.mkdir()
    for name in ('finalize-localizations.py', 'monitor-localization.py', 'validate-localization-assets.py', 'localization_inventory.py'):
        shutil.copy2(ROOT / 'scripts' / name, frozen / name)
    paths = list(frozen.glob('*.py')) + [gate_path, ROOT / 'localization/review/mandatory-regressions.json',
        ROOT / 'localization/scope.json', RUN / 'source.en.jsonl', RUN / 'preserve.json', RUN / 'technical-context.json',
        RUN / 'special-scenes.json', master / 'glossary.json']
    paths += [ROOT / 'localization/assets' / x['path'] for x in config['sourceInputs']]
    paths += [Path('/Users/antonkrutov/.codex/instructions') / n for n in
              ('sitefor-mods.md', 'game-localization-prompt.md', 'game-localization-audit-workflow.md')]
    paths += [ROOT / 'localization/review/multilingual-finalization-lessons.md']
    paths += [RUN / 'revisions/context-reuse-v22/glossaries' / (l + '.json') for l in config['locales']]
    write(BASE / 'manifest.json', {'version': VERSION, 'createdAt': now(), 'model': MODEL,
        'reasoning': 'medium', 'globalConcurrency': 6, 'locales': config['locales'],
        'files': {str(p): sha(p) for p in paths}, 'sourceRoleGate': str(gate_path),
        'sourceOccurrences': 10297, 'editorialDistinctKeys': 8229,
        'scope': 'Text only; credits and all raster/vector artwork preserved. No site upload or deployment.',
        'algorithm': 'Full semantic read, consolidated corrections, reproducible closure, independent diff/deltas; resources/package/runtime separate.',
        'usageLimits': 'Measured per-session deltas; coordinator mixed/unknown; reporting tail and platform overhead unmeasured.'})
    write(BASE / 'state.json', {'status': 'prepared', 'pid': None, 'tasks': {}, 'attempts': [], 'alerts': [],
                              'updatedAt': now(), 'editorialAcceptance': 'not-run'})
    print('Prepared immutable finalization runner; no inference dispatched.')


def load_locale(locale):
    manifest = verified_manifest()
    if locale not in manifest['locales']:
        raise ValueError('Unknown configured locale')
    directory = BASE / 'locales' / locale
    inputs = read(directory / 'inputs.json')
    for path, fingerprint in inputs['files'].items():
        if sha(path) != fingerprint:
            raise ValueError('Locale review input changed: ' + path)
    rows = [read_line for line in Path(inputs['candidate']).read_text().splitlines()
            if (read_line := json.loads(line))]
    return directory, inputs, rows


def initialize_locale(locale):
    directory = BASE / 'locales' / locale
    if (directory / 'inputs.json').exists():
        return
    progress_path = RUN / 'locales' / locale / 'progress.json'
    progress = read(progress_path)
    if progress['translatedDistinctKeys'] != progress['totalTranslatableDistinctKeys'] or progress['untranslatedOccurrences']:
        raise ValueError('Incomplete draft: ' + locale)
    for path, fingerprint in progress['artifactHashes'].items():
        if sha(path) != fingerprint:
            raise ValueError('Draft artifact changed')
    candidate = Path(progress['draftFile'])
    rows = list(map(json.loads, candidate.read_text().splitlines()))
    sources = list(map(json.loads, (RUN / 'source.en.jsonl').read_text().splitlines()))
    validator = frozen_module('final_validator', 'validate-localization-assets.py')
    validator.validate_candidate(sources, rows, read(RUN / 'preserve.json'))
    directory.mkdir(parents=True, exist_ok=True)
    shutil.copy2(progress_path, directory / 'draft-progress.snapshot.json')
    paths = [candidate, directory / 'draft-progress.snapshot.json', RUN / 'locales' / locale / 'glossary.json',
             RUN / 'locales' / locale / 'special-scene-decisions.json', RUN / 'locales' / locale / 'special-scene-gate.json']
    inputs = {'locale': locale, 'candidate': str(candidate), 'candidateSha256': sha(candidate),
        'files': {str(p): sha(p) for p in paths}, 'preflight': 'complete occurrence/field/protected-token equality passed',
        'reviewable': '8229 nonempty noncredit distinct IDs; all 10297 occurrences structurally covered',
        'editorial': 'not-run', 'independent': 'not-run', 'package': 'not-run', 'runtime': 'not-run'}
    write(directory / 'inputs.json', inputs)


def selected_rows(locale):
    directory, inputs, rows = load_locale(locale)
    preserve = read(RUN / 'preserve.json')
    unique = {}
    for row in rows:
        if row['source'] and row['uid'] not in preserve:
            unique.setdefault(row['id'], row)
    assert len(unique) == 8229
    return directory, inputs, list(unique.values())


def packet(locale):
    directory, inputs, rows = selected_rows(locale)
    done = set()
    for receipt in sorted((directory / 'coverage').glob('*.json')):
        value = read(receipt)
        if value['candidateSha256'] != inputs['candidateSha256']:
            raise ValueError('Stale coverage receipt')
        if done.intersection(value['reviewedIds']):
            raise ValueError('Duplicate semantic credit')
        done.update(value['reviewedIds'])
    selected, chars, words = [], 0, 0
    for row in rows:
        if row['id'] in done:
            continue
        cost = len(row['source']) + len(row['target']) + len(row['id']) + 80
        if selected and (chars + cost > 16000 or words + len(row['source'].split()) > 2200 or len(selected) >= 180):
            break
        selected.append({k: row[k] for k in ('uid', 'id', 'source', 'target')})
        chars += cost
        words += len(row['source'].split())
    return {'locale': locale, 'candidateSha256': inputs['candidateSha256'], 'reviewed': len(done),
            'total': len(rows), 'percent': round(100 * len(done) / len(rows), 2), 'rows': selected}


def next_packet(locale):
    state = read(BASE / 'state.json')
    alerts = [a for a in state.get('alerts', []) if a.get('locale') in (locale, 'queue', 'global')]
    if alerts:
        print(json.dumps({'status': 'dispatch-held', 'reason': alerts,
            'nextAction': 'Checkpoint turn-result.json status=blocked with this concrete guard reason. Do not start another language or reread manuals.'}))
        return
    value = packet(locale)
    directory = BASE / 'locales' / locale / 'packets'
    fingerprint = hashlib.sha256(json.dumps(value, ensure_ascii=False, sort_keys=True).encode()).hexdigest()
    path = directory / (fingerprint + '.json')
    if not path.exists():
        write(path, value)
    print(json.dumps({'packet': str(path), 'packetSha256': sha(path), **{k:v for k,v in value.items() if k != 'rows'}}))
    for row in value['rows']:
        print(json.dumps(row, ensure_ascii=False, separators=(',', ':')))


def cohort(rows):
    def category(key):
        for prefix, name in (('INVEST', 'investigation'), ('SCENE', 'story'), ('NEWS', 'news'),
                             ('VINYL', 'music'), ('QUEST', 'text-quest'), ('RGI', 'interrogation')):
            if key.startswith(prefix):
                return name
        return 'ordinary'
    groups = {category(row['id']) for row in rows}
    return next(iter(groups)) if len(groups) == 1 else 'mixed'


def record(locale, packet_file, review_file):
    directory, inputs, rows = selected_rows(locale)
    packet_file = packet_file.resolve()
    packet_file.relative_to((directory / 'packets').resolve())
    value, review = read(packet_file), read(review_file)
    expected = packet(locale)
    if value != expected:
        raise ValueError('Packet is stale or out of order')
    ids = [row['id'] for row in value['rows']]
    if not ids or review.get('reviewedIds') != ids or review.get('packetSha256') != sha(packet_file):
        raise ValueError('Receipt must bind every actually read complete packet row in order')
    if review.get('status') != 'semantically-read' or not review.get('contextChecks'):
        raise ValueError('Actual semantic read and context checks required, never validator-only credit')
    for finding in review.get('findings', []):
        if finding.get('id') not in ids or not all(isinstance(finding.get(k), str) and finding[k].strip() for k in ('before', 'after', 'reason')):
            raise ValueError('Finding needs exact full before/after, ID and objective source reason')
        original = next(row for row in value['rows'] if row['id'] == finding['id'])
        if finding['before'] != original['target']:
            raise ValueError('Finding before value differs from reviewed unit')
    attempt = read(directory / 'active-attempt.json')
    session = session_from_events(Path(attempt['events']))
    if not session:
        raise ValueError('Actual CLI session identity unavailable')
    target = directory / 'coverage' / (f'{value["reviewed"]:05d}' + '.json')
    if target.exists():
        raise ValueError('Immutable coverage exists')
    write(target, {**review, 'candidateSha256': inputs['candidateSha256'], 'reviewerSession': session,
        'at': now(), 'sourceWords': sum(len(row['source'].split()) for row in value['rows']),
        'cohort': cohort(value['rows']),
        'sourceTargetPacket': str(packet_file), 'measuredUsageAtBoundary': usage(session),
        'acceptance': 'Review author attestation; final semantic, independent, runtime gates remain separate'})
    print(json.dumps({'reviewed': value['reviewed'] + len(ids), 'total': len(rows),
                      'percent': round(100 * (value['reviewed'] + len(ids)) / len(rows), 2)}))


def bootstrap(locale, phase):
    directory = BASE / 'locales' / locale
    return f'''This Is the Police / {locale}: {phase} finalization. Fresh CLI session with NO inherited chat.
Model gpt-6.1-sol, medium. The owner authorized six TOTAL concurrent CLI workers and text finalization.
Only {directory} is writable. All drafts, Russian, shared code, glossaries, SiteForMods and Git are read-only.
Do not launch games, installers, subprocess agents/models, translations services, upload or deploy.
Read unchanged mandatory instructions ONCE per continuing session, separately with adequate OUTER output budgets:
/Users/antonkrutov/.codex/instructions/sitefor-mods.md;
/Users/antonkrutov/.codex/instructions/game-localization-prompt.md;
/Users/antonkrutov/.codex/instructions/game-localization-audit-workflow.md;
/Users/antonkrutov/.codex/skills/vn-game-localize/SKILL.md and its required common/workflow/checkpoint/special-scene references.
Load the full compact 80-entry source/target glossary ONCE:
{RUN / 'revisions/context-reuse-v22/glossaries' / (locale + '.json')}.
Retain rules/glossary through compaction. No full rereads or historical chat dumps.
Read the compact shared game lessons ONCE: {ROOT / 'localization/review/multilingual-finalization-lessons.md'}.
Read {directory / 'inputs.json'} once. Source-role closure matches the exact shared inventory;
this is not permission to change source, scope, approved terminology or copy Russian target wording.
Use actual original scene/consumer/image context selectively; all original artwork remains UNTRANSLATED.
Use frozen helper {TOOL}. Do not edit it or its frozen dependencies.
''' + continuation(locale, phase)


def continuation(locale, phase):
    directory = BASE / 'locales' / locale
    common = f'''Continue this exact {locale}/{phase} assignment in its OWN session. Reuse retained instructions/glossary.
Current controller/helper: {TOOL}. Older frozen helpers are historical evidence; do not rerun their repaired guards.
Never reload unchanged manuals between packets. Do real source-to-target and native-language reading;
machine validation is not semantic evidence. Continue many packets in one turn; do not stop after one packet.
Never hash live active-attempt.json, repair-request.json, state files or growing event logs as immutable editorial inputs;
retain a frozen hash-bound snapshot when their provenance matters. Keep original finding fields unchanged.
Repair request snapshots are under repair-request-history/<sha256>/repair-request.json; bind those immutable paths.
On genuine missing context/technical blockage, write {directory / 'turn-result.json'} with status=blocked,
exact reason and nextAction. Do not start another language. On context-limit return status=continue,
reason and reviewedCount; continuation must include actual new review coverage, not metadata-only work.
'''
    if phase == 'correction':
        return common + f'''This is the normal consolidated correction phase, not another full semantic read.
Reuse your completed full-read coverage. Read {directory / 'repair-request.json'} and the exact independent
findings/context it binds. Adjudicate every proposal against actual source/topology. Do not invent wording
for the coordinator or edit glossaries/source. Apply all accepted objective corrections together.
Preserve EVERY prior candidate, handoff, independent review, closure and cycle file byte-for-byte.
Create a NEW cycle directory and candidate there; root candidate.final.jsonl and independent-review.json
are historical and must remain unchanged. Archive the prior independent-input.json before replacing
that current pointer with a new handoff. Reuse the existing closure recipe; repair its selectors where
necessary, retain all still-applicable dependencies and record justified removed dependencies.
The handoff must satisfy the same original 10297-row full structural gate and original-draft cumulative
changedIds/closureIds/reviewRows contract. Add reviewOutput=<new cycle independent-review.json>.
Add delta={{previousInput:<immutable previous handoff>,previousReview:<previous independent review>,
correctedIds:<UID list differing from previous candidate>,invalidatedIds:<explicitly invalidated UID list>,
reviewIds:<exact ordered delta UID list>,reviewRows:<complete delta source/target rows>}}.
Closure-only findings use kind='closure' (or an existing closure: finding ID), an explicit accepted
adjudication and exact closureUids in its adjudication entry; keep those correct targets unchanged.
Existing dependency-closure/context-evidence findings retain their original kind and IDs (including real
text IDs); use resolutionKind='closure' in the accepted adjudication instead of relabeling the finding.
Bind adjudication and selector code in files. Legacy findings with literal TextDatabase/NNNNN references
may use those exact UIDs instead. Unknown or unresolved obligations remain blocked.
All paths, selector code, components and contexts must be bound in the handoff files map. UID lists are
canonical source order, UTF-8 LF. reviewIds MUST equal corrected IDs union (new closure minus previous
closure) union explicitly invalidated prior IDs. Do not reread unchanged old closure just to count rows.
Do not silently retain a known finding or apply a proposed excerpt as an entire replacement unit.
If proposing rejection or a glossary/source change, checkpoint blocked with precise evidence rather
than fabricating clean acceptance. Check the complete LCD labels are seven UTF-16 cells and all15 regressions.
Write turn-result.json status='correction-ready' after all corrections, exact delta and immutable hashes
are prepared. The distinct independent reviewer then resumes their own previous session.
'''
    if phase == 'independent-delta':
        return common + f'''Continue your OWN independent review. The semantic author has prepared a new immutable cycle.
Read independent-input.json once and verify its delta.previousInput/previousReview and hashes. Reuse your
prior actually-read unchanged closure evidence; do NOT repeat the full closure or full corpus.
Actually read every complete delta.reviewRows record and its actual minimum scene/consumer dependencies.
Confirm corrected IDs + new closure IDs + explicitly invalidated prior IDs is the exact delta selection;
reconcile changed selectors, removed dependencies and all15 mandatory regressions. Preserve every old review.
Write the handoff's reviewOutput file with status='clean' or 'findings', candidateSha256, closureIdsSha256,
reviewedUids=<every actual delta UID in canonical order>, regressionChecks=<all15 IDs>, findings and contextEvidence.
Keep runtime='not-run'. Do not edit candidate wording or certify resources/package/runtime from this read.
If additional unrelated older defects reveal a systemic issue, collect them together and explain the bounded
remedial scope; do not enter one-style-change cycles. Write turn-result.json status='independent-ready'.
'''
    if phase == 'semantic':
        return common + f'''Perform ONE COMPLETE semantic read of all8229 nonempty noncredit distinct IDs.
The helper accounts for10297 occurrence coverage separately; exact empty/credit rows are deterministic exemptions.
Run: {PYTHON} '{TOOL}' next --locale {locale}
It shows ONE complete bounded source/target packet and its immutable path/hash. Do not dump the corpus again.
Read every row with actual scene, agency, character and runtime context. Expand bounded context when necessary.
For investigations consult the exact original image map; never guess a vehicle/frame from its filename.
Collect exhaustive objective errors across the whole read before applying any wording changes.
Write a new receipt JSON under your directory, with status='semantically-read', packetSha256,
reviewedIds in exact packet order, contextChecks describing real checks, findings=[{{id,before,after,reason}}].
Do not add stylistic rewrites, invent gender, repair intentional bad answers or early-reveal identities.
after is the COMPLETE proposed target unit, preserving unchanged sentences and protected syntax.
Then: {PYTHON} '{TOOL}' record --locale {locale} --packet <packet.json> --review <receipt.json>
Repeat next/read/record until8229/8229. No script may fabricate your findings or semantic reads.
After the FULL read, adjudicate and preflight all findings together; author corrections only in your directory,
keeping the original draft immutable. Create candidate.final.jsonl with ALL10297 source-identical records,
only approved target values changed; preserve credits, exact empties, placeholders, tags, story separators,
square-bracket employee serialization, seven-cell LCD strings and complete replacement units.
Create immutable cycle-01/: changed-ids.txt and closure-ids.txt (occurrence UIDs, canonical order, UTF-8 LF),
review-rows.jsonl (corrected full rows, including previousTarget), closure-spec.json (reproducible selectors,
context/repetitions/concepts/referents/runtime/regressions components, exact input hashes and code).
Build the dependency closure using real consumer topology, all affected repetitions and bounded concept uses;
reconcile against inventory. Do not mechanically use all corpus or every line naming a character.
Keep context/runtime fragments separately hashed, never invent text IDs. Check ALL15 mandatory regressions.
Use {BASE / VERSION / 'validate-localization-assets.py'} validate_candidate() for the full corrected corpus.
Prepare independent-input.json with candidate=<absolutepath>, changedIds=<path>, closureIds=<path>,
reviewRows=<path>, closureSpec=<path>, files={{absolutePath:sha256 for every input/output/selector/context}},
status='ready-for-independent-diff', regressionReport=<path>, fullSemanticCoverage=8229.
This is a proposal for a distinct reviewer, NOT editorial acceptance. Source/glossary cannot change incidentally.
Then turn-result.json status='semantic-ready'. Package/runtime remain pending; do not mark them ready.
'''
    return common + f'''You are a DISTINCT independent dependency-aware diff reviewer, not the semantic author.
Read independent-input.json and verify its hashes and complete reproducible closure against real source topology.
Do not perform another whole-corpus read: read the COMPLETE first corrected closure and all mandatory regressions.
All source/target fields must be actually read in bounded packets with sufficient context, not counted by iteration.
Check every correction and actual assembled joins/branches, unknown-gender strategies and all game lessons.
Write independent-review.json with status='clean' or 'findings', candidateSha256, closureIdsSha256,
reviewedUids (every actually read closure UID in canonical order), regressionChecks (all15 rule IDs with results),
findings=[{{id,before,after,reason}}], contextEvidence, and honest runtime='not-run'.
Do not apply edits or overwrite earlier cycles. If a selector is incomplete, return an objective finding and
the missing exact dependency; do not claim clean. Coordinator will arrange correction and exact delta review.
Finally turn-result.json status='independent-ready'. Clean static review does not prove packaging/runtime readiness.
'''


def validate_independent_input(locale, value=None):
    directory, inputs, rows = load_locale(locale)
    if packet(locale)['reviewed'] != 8229:
        raise ValueError('Full semantic coverage incomplete')
    if value is None:
        value = read(directory / 'independent-input.json')
    if value.get('status') != 'ready-for-independent-diff' or value.get('fullSemanticCoverage') != 8229:
        raise ValueError('Independent handoff not ready')
    for field in ('candidate', 'changedIds', 'closureIds', 'reviewRows', 'closureSpec', 'regressionReport'):
        path = Path(value[field]).resolve()
        path.relative_to(directory)
        if str(path) not in value['files']:
            raise ValueError('Handoff artifact not hash bound: ' + field)
    for path, fingerprint in value['files'].items():
        verify_bound_file(path, fingerprint)
    candidate = list(map(json.loads, Path(value['candidate']).read_text().splitlines()))
    sources = list(map(json.loads, (RUN / 'source.en.jsonl').read_text().splitlines()))
    frozen_module('final_input_validator', 'validate-localization-assets.py').validate_candidate(sources, candidate, read(RUN / 'preserve.json'))
    for row in candidate:
        if row['id'] in ('VNR_CODE_CDPlayer_UpdateLCD_open', 'VNR_CODE_CDPlayer_UpdateLCD_playing_start'):
            if len(row['target'].encode('utf-16-le')) != 14:
                raise ValueError('LCD label must occupy exactly seven UTF-16 cells: ' + row['id'])
    changed = [a['uid'] for a, b in zip(rows, candidate) if a['target'] != b['target']]
    closure = Path(value['closureIds']).read_text().splitlines()
    if Path(value['changedIds']).read_text().splitlines() != changed or not set(changed) <= set(closure):
        raise ValueError('Changed list/closure differs from actual candidate delta')
    if closure != [row['uid'] for row in candidate if row['uid'] in set(closure)]:
        raise ValueError('Closure unknown/duplicate/out of canonical order')
    review_rows = list(map(json.loads, Path(value['reviewRows']).read_text().splitlines()))
    if [r['uid'] for r in review_rows] != closure:
        raise ValueError('Review rows do not cover closure')
    by_uid = {r['uid']: r for r in candidate}
    for row in review_rows:
        if any(row.get(k) != v for k, v in by_uid[row['uid']].items()):
            raise ValueError('Independent review row changed source/target')
    return value


def legacy_dependency_evidence(finding, entry, value, previous_review_path, by_uid):
    """Recognize a legacy metadata finding only from original reviewer evidence.

No wording heuristics: before/after cannot be real target units, anchor targets
must be unchanged, and the reviewer must have recorded the exact missing UID map.
"""
    if finding.get('kind') is not None or entry.get('resolutionKind') != 'closure':
        return False
    review = read(previous_review_path)
    context = review.get('contextEvidence', {})
    dependencies = context.get('missingDependencies', []) if isinstance(context, dict) else []
    if not isinstance(dependencies, list) or not dependencies:
        return False
    required = []
    for dependency in dependencies:
        if not isinstance(dependency, dict):
            return False
        uid = dependency.get('uid')
        if uid not in by_uid or dependency.get('id') != by_uid[uid]['id'] or uid in required:
            return False
        required.append(uid)
    if entry.get('closureUids') != required:
        return False
    previous = read(value['delta']['previousInput'])
    old = {r['uid']: r for r in map(json.loads, Path(previous['candidate']).read_text().splitlines())}
    anchors = [r for r in by_uid.values() if r['id'] == finding['id']]
    if not anchors or any(r['uid'] not in old or old[r['uid']]['target'] != r['target'] for r in anchors):
        return False
    def metadata_record(item):
        targets = {r['target'] for r in old.values() if r['id'] == item['id']}
        targets.update(r['target'] for r in by_uid.values() if r['id'] == item['id'])
        return bool(targets) and item.get('kind') is None and all(item.get(k) and item[k] not in targets for k in ('before', 'after'))
    # Global legacy dependency evidence must have exactly one unambiguous owner.
    owners = [f for f in review.get('findings', []) if metadata_record(f)]
    return len(owners) == 1 and owners[0] == finding


def closure_resolution(finding, value, previous_review_path, by_uid):
    structural_kinds = {'closure', 'dependency-closure', 'context-evidence'}
    original_structural = finding.get('kind') in structural_kinds
    adjudication_path = value.get('adjudication')
    if not adjudication_path or value['files'].get(adjudication_path) != sha(adjudication_path):
        raise ValueError('Closure finding requires hash-bound accepted adjudication')
    adjudication = read(adjudication_path)
    if sha(adjudication['previousReview']) != sha(previous_review_path):
        raise ValueError('Closure adjudication refers to another independent review')
    entries = [f for f in adjudication.get('findings', []) if f.get('id') == finding['id']]
    if len(entries) != 1 or any(entries[0].get(k) != v for k,v in finding.items()):
        raise ValueError('Closure adjudication substituted the exact independent finding')
    entry = entries[0]
    if (finding['id'] in {r['id'] for r in by_uid.values()} and not original_structural
            and not legacy_dependency_evidence(finding, entry, value, previous_review_path, by_uid)):
        raise ValueError('Prior finding left uncorrected; a text finding cannot be relabeled as closure')
    classified = (finding.get('kind') == 'closure' or finding['id'].startswith('closure:')
                  or entry.get('kind') == 'closure' or entry.get('resolutionKind') == 'closure')
    if finding.get('kind') not in structural_kinds | {None}:
        classified = False
    if not classified:
        raise ValueError('Prior finding left uncorrected; explicit closure classification required')
    if entry.get('decision') != 'accept' or not entry.get('resolution', '').strip():
        raise ValueError('Closure finding has no accepted resolution')
    # Old reviewer records name literal occurrence UIDs in their complete
    # finding fields. Reuse those exact references, never infer text edits
    # from the structural finding ID or fabricate a translation ID.
    literals = set(re.findall(r'(?<![\w/])TextDatabase/[0-9]+(?![\w/])',
        '\n'.join(str(finding.get(k,'')) for k in ('before','after','reason'))))
    for dependency in finding.get('missingDependencies',[]):
        uid=dependency.get('uid')
        if uid not in by_uid or (dependency.get('id') is not None and dependency['id']!=by_uid[uid]['id']):
            raise ValueError('Closure missing-dependency UID/text-ID mapping differs from canonical inventory')
        literals.add(uid)
    required = entry.get('closureUids', sorted(literals))
    if (not isinstance(required,list) or not required or len(required)!=len(set(required))
            or not literals <= set(required) or not set(required) <= set(by_uid)):
        raise ValueError('Closure resolution needs unique exact known occurrence UIDs')
    return required


def validate_delta(value, request):
    """Verify the exact repair selection against immutable previous candidate/closure."""
    delta = value['delta']
    for key in ('previousInput', 'previousReview'):
        expected = request.get(key + 'Sha256') or sha(request[key])
        if sha(delta[key]) != expected:
            raise ValueError('Repair substituted its previous handoff/reviewer content')
    for key in ('previousInput', 'previousReview', 'correctedIds', 'invalidatedIds', 'reviewIds', 'reviewRows'):
        path = delta[key]
        if path not in value['files'] or sha(path) != value['files'][path]:
            raise ValueError('Unbound delta component: ' + key)
    previous = read(delta['previousInput'])
    for path, fingerprint in previous['files'].items():
        verify_bound_file(path, fingerprint)
    old = list(map(json.loads, Path(previous['candidate']).read_text().splitlines()))
    current = list(map(json.loads, Path(value['candidate']).read_text().splitlines()))
    if len(old) != len(current) or any(a['uid'] != b['uid'] for a,b in zip(old,current)):
        raise ValueError('Repair candidate alignment changed')
    corrected = [b['uid'] for a,b in zip(old,current) if a['target'] != b['target']]
    if Path(delta['correctedIds']).read_text().splitlines() != corrected:
        raise ValueError('Corrected IDs differ from actual previous/current delta')
    prior_closure = set(Path(previous['closureIds']).read_text().splitlines())
    closure = set(Path(value['closureIds']).read_text().splitlines())
    invalidated = Path(delta['invalidatedIds']).read_text().splitlines()
    if not set(invalidated) <= prior_closure or len(invalidated) != len(set(invalidated)):
        raise ValueError('Invalidated IDs are not unique prior dependencies')
    wanted = set(corrected) | (closure - prior_closure) | set(invalidated)
    ordered = [r['uid'] for r in current if r['uid'] in wanted]
    if not wanted <= closure or Path(delta['reviewIds']).read_text().splitlines() != ordered:
        raise ValueError('Independent delta does not match corrected/new/invalidated formula')
    review_rows = list(map(json.loads, Path(delta['reviewRows']).read_text().splitlines()))
    if [r['uid'] for r in review_rows] != ordered:
        raise ValueError('Delta review rows do not cover exact selection')
    by_uid = {r['uid']:r for r in current}
    for row in review_rows:
        if any(row.get(k) != v for k,v in by_uid[row['uid']].items()):
            raise ValueError('Delta source/target row differs from actual candidate')
    previous_review = read(delta['previousReview'])
    prior_review_ids = previous_review['reviewedUids']
    required_prior = Path(previous.get('delta', {}).get('reviewIds', previous['closureIds'])).read_text().splitlines()
    if prior_review_ids != required_prior:
        raise ValueError('Prior actual independent coverage cannot be reused')
    corrected_text_ids = {r['id'] for r in current if r['uid'] in set(corrected)}
    unresolved = [f for f in previous_review.get('findings', []) if f['id'] not in corrected_text_ids]
    for finding in unresolved:
        required=closure_resolution(finding,value,delta['previousReview'],by_uid)
        if not set(required) <= closure or not set(required) <= wanted:
            raise ValueError('Closure resolution omitted a required dependency from exact delta')
        spec_path = value.get('closureSpec')
        if not spec_path or value['files'].get(spec_path) != sha(spec_path):
            raise ValueError('Closure resolution needs a bound reproducible selector specification')
        spec = read(spec_path)
        selector = spec.get('selectorCode')
        selector_hashes = [spec[k] for k in ('selectorSha256', 'selectorCodeSha256') if k in spec]
        if not selector or value['files'].get(selector) != sha(selector) or not selector_hashes or any(h != sha(selector) for h in selector_hashes):
            raise ValueError('Closure resolution needs bound selector code, not appended generated IDs')
    return ordered


def regression_check_ids(checks):
    """Accept keyed records or explicit unique ID records without discarding evidence."""
    if isinstance(checks, dict):
        if not all(isinstance(k, str) and isinstance(v, dict) and v for k, v in checks.items()):
            raise ValueError('Malformed independent regression records')
        return set(checks)
    if isinstance(checks, list):
        ids = [r.get('id') if isinstance(r, dict) else None for r in checks]
        if not all(isinstance(i, str) and i for i in ids) or len(ids) != len(set(ids)):
            raise ValueError('Duplicate or missing independent regression ID')
        if not all(r.get('result') or r.get('status') for r in checks):
            raise ValueError('Independent regression record has no result')
        return set(ids)
    raise ValueError('Malformed independent regression records')


def freeze_handoff_marker(locale):
    """Relocate one exact bound launch marker; never ignore a changed semantic input."""
    directory = BASE / 'locales' / locale
    current = directory / 'independent-input.json'
    before = current.read_bytes()
    value = read(current)
    marker = str(directory / 'active-attempt.json')
    expected = value['files'].get(marker)
    if expected is None:
        return None
    candidates = [(directory / 'active-attempt.json').read_bytes()]
    for launch in sorted((directory / 'attempts').glob('*/[0-9]*/launch.json')):
        # These are the exact two fields written by launch(), with its JSON encoding.
        candidates.append((json.dumps({'events': str(launch.parent / 'events.jsonl'),
                                       'phase': launch.parent.parent.name}, ensure_ascii=False, indent=2) + '\n').encode())
    matches = {b for b in candidates if hashlib.sha256(b).hexdigest() == expected}
    if len(matches) != 1:
        raise ValueError('Bound launch marker cannot be reconstructed byte-exactly')
    snapshot = directory / 'handoff-snapshots' / hashlib.sha256(before).hexdigest()
    snapshot.mkdir(parents=True, exist_ok=True)
    for name, data in [('independent-input.before.json', before), ('active-attempt.json', next(iter(matches)))]:
        path = snapshot / name
        if path.exists() and path.read_bytes() != data:
            raise ValueError('Immutable handoff provenance snapshot differs')
        if not path.exists():
            path.write_bytes(data)
    frozen = str(snapshot / 'active-attempt.json')
    value['files'].pop(marker)
    value['files'][frozen] = expected
    write(current, value)
    return {'previousInput': str(snapshot / 'independent-input.before.json'),
            'previousInputSha256': hashlib.sha256(before).hexdigest(), 'snapshot': frozen,
            'snapshotSha256': expected, 'updatedInputSha256': sha(current),
            'boundary': 'Only a live operational marker reference relocated to its exact historical bytes; every semantic artifact binding retained.'}


def queue_correction(locale, task, value, review_path):
    """Expected independent findings enter repair; they are not an infrastructure failure."""
    directory = BASE / 'locales' / locale
    review = read(review_path)
    if not review.get('findings'):
        raise ValueError('Non-clean reviewer outcome without actionable findings')
    identity = hashlib.sha256(json.dumps(review['findings'], ensure_ascii=False, sort_keys=True).encode()).hexdigest()
    if identity in task.get('priorFindingFingerprints', []):
        raise ValueError('Same independent findings repeated without verified repair; inspect the boundary')
    task.setdefault('priorFindingFingerprints', []).append(identity)
    request_path = directory / 'repair-request.json'
    previous = read(request_path) if request_path.exists() else None
    if previous is not None:
        archive_request(request_path)
    # A failed multi-file checkpoint may have written this exact request before
    # state.json was published. Reuse it only after every content binding matches.
    reusable = (previous and previous.get('locale') == locale
                and previous.get('previousReview') == str(review_path)
                and previous.get('previousReviewSha256') == sha(review_path)
                and previous.get('findingCount') == len(review['findings'])
                and sha(previous['previousInput']) == previous['previousInputSha256']
                and read(previous['previousInput']) == value)
    if reusable:
        request = previous
    else:
        snapshots = directory / 'repair-requests'
        snapshots.mkdir(exist_ok=True)
        number = len(list(snapshots.glob('*.json'))) + 1
        prior_input = snapshots / f'{number:02d}-previous-input.json'
        write(prior_input, value)
        request = {'locale': locale, 'at': now(), 'previousInput': str(prior_input),
            'previousInputSha256': sha(prior_input), 'previousReview': str(review_path),
            'previousReviewSha256': sha(review_path), 'findingCount': len(review['findings']),
            'policy': 'Consolidated correction and exact independent delta; do not repeat full semantic read.'}
        write(request_path, request)
    archive_request(request_path)
    task['sessions']['correction'] = task['sessions']['semantic']
    task['sessions']['independent-delta'] = task['sessions']['independent']
    task.update(phase='correction', status='queued', repairPending=True, repairRequest=request,
                repairFindingCount=len(review['findings']))


def fresh_locale_allowed(state):
    return not state.get('alerts') and not any(t.get('repairPending') or t.get('capacityRecovery', {}).get('pending')
                                              for t in state['tasks'].values())


def validate_capacity_checkpoint(locale, task, state, api):
    """Only an explicit native capacity failure may resume its verified own session."""
    reason = 'Failed/unknown CLI result or wrong session; no automatic replacement'
    if task.get('status') != 'needs-attention' or task.get('phase') != 'semantic' or task.get('error') != reason:
        raise ValueError('Exact failed semantic request absent')
    attempt = Path(task['activeAttempt'])
    launch_info = read(attempt / 'launch.json')
    events = []
    for line in (attempt / 'events.jsonl').read_text().splitlines():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        if event.get('type') in ('turn.completed', 'turn.failed'):
            events.append(event)
    if not events or events[-1] != {'type': 'turn.failed', 'error': {'message': 'Selected model is at capacity. Please try a different model.'}}:
        raise ValueError('Not an explicit terminal model-capacity failure')
    session = session_from_events(attempt / 'events.jsonl')
    if not session or session != task['sessions'].get('semantic') or (launch_info['sessionId'] and launch_info['sessionId'] != session):
        raise ValueError('Failed request session identity differs')
    records = [r for r in state['attempts'] if r.get('attempt') == str(attempt)]
    if len(records) != 1 or records[0].get('sessionId') != session or records[0].get('exitCode') != 1 or records[0].get('outcome') != 'CLI exited; checkpoint validation pending':
        raise ValueError('Failed request ledger absent, ambiguous or already reconciled')
    if task.get('workerPid') or api.audit_events(attempt, task):
        raise ValueError('Live request or unresolved instruction reread')
    directory, inputs, rows = api.selected_rows(locale)
    reviewed, files = [], {}
    for path in sorted((directory / 'coverage').glob('*.json')):
        receipt = read(path)
        packet_path = Path(receipt['sourceTargetPacket'])
        packet_path.resolve().relative_to((directory / 'packets').resolve())
        packet_value = read(packet_path)
        if (receipt['candidateSha256'] != inputs['candidateSha256'] or receipt['reviewerSession'] != session
                or receipt['packetSha256'] != sha(packet_path) or packet_value['candidateSha256'] != inputs['candidateSha256']
                or receipt.get('status') != 'semantically-read' or not receipt.get('contextChecks')
                or receipt['reviewedIds'] != [r['id'] for r in packet_value['rows']]):
            raise ValueError('Coverage does not bind actually reviewed packets/session')
        start = len(reviewed)
        wanted = [{k: r[k] for k in ('uid', 'id', 'source', 'target')} for r in rows[start:start + len(receipt['reviewedIds'])]]
        if not wanted or packet_value['rows'] != wanted:
            raise ValueError('Coverage is not the exact canonical source/target prefix')
        reviewed.extend(receipt['reviewedIds'])
        files.update({str(path): sha(path), str(packet_path): sha(packet_path)})
    if not reviewed or len(reviewed) > len(rows):
        raise ValueError('Verified saved semantic progress absent')
    return {'sessionId': session, 'reviewedBefore': len(reviewed), 'total': len(rows),
            'inputsSha256': sha(directory / 'inputs.json'), 'candidateSha256': inputs['candidateSha256'],
            'savedEvidence': files, 'failedAttempt': str(attempt), 'failedEventsSha256': sha(attempt / 'events.jsonl')}


def confirm_capacity_progress(locale, task):
    recovery = task.get('capacityRecovery')
    if not recovery or not recovery['pending']:
        return
    # A valid semantic handoff is stronger than another packet at 100% coverage.
    if task['phase'] != 'semantic':
        recovery.update(pending=False, confirmedAt=now(), confirmation='validated semantic handoff')
        return
    session = task['sessions'].get('semantic')
    if session != recovery['sessionId']:
        raise ValueError('Capacity recovery changed semantic session')
    current = packet(locale)
    if current['reviewed'] > recovery['reviewedBefore']:
        receipts = [read(p) for p in sorted((BASE / 'locales' / locale / 'coverage').glob('*.json'))]
        if any(r['reviewerSession'] != session for r in receipts):
            raise ValueError('Recovered progress belongs to another session')
        recovery.update(pending=False, confirmedAt=now(), confirmation='new same-session semantic receipt',
                        reviewedAfter=current['reviewed'])


def resume_capacity_failures():
    """Explicit operator recovery; never auto-repeat failed native requests."""
    state = read(BASE / 'state.json')
    previous_version = state['executionVersion']
    old_path = BASE / previous_version / 'manifest.json'
    old = read(old_path)
    for path, fingerprint in old['files'].items():
        if sha(path) != fingerprint:
            raise ValueError('Prior frozen dependency changed')
    api = module('capacity_previous_reader', BASE / previous_version / 'finalize-localizations.py')
    roots = [l for l,t in state['tasks'].items() if t.get('status') == 'needs-attention']
    reason = 'Failed/unknown CLI result or wrong session; no automatic replacement'
    if not roots or set(a['locale'] for a in state['alerts']) != set(roots) or any(a['reason'] != reason for a in state['alerts']):
        raise ValueError('Unrelated guards cannot be cleared by capacity recovery')
    proofs = {l: validate_capacity_checkpoint(l, state['tasks'][l], state, api) for l in roots}
    destination = BASE / VERSION
    if destination.exists() or VERSION == previous_version:
        raise ValueError('Recovery version already exists; reconcile its receipt')
    preflight = api.preflight_runtime()
    evidence = BASE / ('capacity-recovery-' + datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f'))
    evidence.mkdir()
    write(evidence / 'intent.json', {'status': 'prepared', 'roots': roots, 'proofs': proofs,
          'policy': 'Resume original sessions; preserve live children; fresh locales barred until verified recovery progress.'})
    destination.mkdir()
    for name in ('finalize-localizations.py', 'monitor-localization.py', 'validate-localization-assets.py', 'localization_inventory.py'):
        shutil.copy2(ROOT / 'scripts' / name, destination / name)
    manifest = dict(old, version=VERSION, preparedAt=now(), previousManifest=str(old_path))
    manifest['files'] = {**old['files'], str(old_path): sha(old_path), **{str(p): sha(p) for p in destination.glob('*.py')}}
    write(destination / 'manifest.json', manifest)
    old_pid = state.get('pid')
    old_process = process_inventory().get(old_pid)
    if old_process:
        if str(BASE / previous_version / 'finalize-localizations.py') + ' run' not in old_process[1]:
            raise ValueError('Old observer identity differs')
        if process_inventory().get(old_pid) != old_process:
            raise ValueError('Old observer identity changed before handoff')
        os.kill(old_pid, signal.SIGTERM)
        for _ in range(50):
            if process_exited(old_pid):
                break
            time.sleep(.1)
        else:
            raise ValueError('Old observer has not exited')
    with (BASE / 'coordinator.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        state = read(BASE / 'state.json')
        (evidence / 'state.before.json').write_bytes((BASE / 'state.json').read_bytes())
        # Revalidate against the stopped observer's final state; no stale guard clearing.
        if set(a['locale'] for a in state['alerts']) != set(roots) or any(a['reason'] != reason for a in state['alerts']):
            raise ValueError('Guard changed during observer handoff')
        proofs = {l: validate_capacity_checkpoint(l, state['tasks'][l], state, api) for l in roots}
        processes = process_inventory()
        survivors = []
        for locale, task in state['tasks'].items():
            if task['status'] != 'running':
                continue
            attempt = Path(task['activeAttempt'])
            launch_info = read(attempt / 'launch.json')
            process = processes.get(task['workerPid'])
            command = process[1] if process else ' '.join(launch_info['command'])
            if not command.startswith(CODEX + ' exec ') or str(attempt / 'result.txt') not in command or (launch_info['sessionId'] and launch_info['sessionId'] not in command):
                raise ValueError('Surviving request identity mismatch')
            task['adoptFrom'] = {'pid': task['workerPid'], 'command': command, 'attempt': str(attempt)}
            survivors.append(locale)
        for locale, proof in proofs.items():
            task = state['tasks'][locale]
            task.update(status='queued', capacityRecovery={**proof, 'pending': True, 'preparedAt': now()})
            task.pop('error', None)
        state.update(pid=None, status='capacity-recovery-ready', executionVersion=VERSION,
                     alerts=[], dispatchHeld=False, capacityRecovery=str(evidence), updatedAt=now())
        write(evidence / 'receipt.json', {'status': 'same-session-resume-prepared', 'proofs': proofs,
              'adoptedAssignments': survivors, 'frozenRunner': str(TOOL), 'newModelRequests': 0,
              'usage': 'Original failed attempt ledgers retained unchanged; future attempts use session usage deltas.'})
        write(BASE / 'state.json', state)
    print(json.dumps({'receipt': str(evidence), 'frozenRunner': str(TOOL), 'roots': roots, 'adopted': survivors}))


class AdoptedRequest:
    """Observe an exact surviving request; its native OS exit code is unknown."""
    def __init__(self, record):
        self.record = record
        self.returncode = None
        self.adopted = True
        self.succeeded = False

    def poll(self):
        current = process_inventory().get(self.record['pid'])
        if current and '<defunct>' not in current[1]:
            if current[1] != self.record['command']:
                raise ValueError('Adopted request PID was reused; never signal or resubmit it')
            return None
        attempt = Path(self.record['attempt'])
        terminal = []
        for line in (attempt / 'events.jsonl').read_text().splitlines():
            try:
                event = json.loads(line)
            except ValueError:
                continue
            if event.get('type') in ('turn.completed', 'turn.failed'):
                terminal.append(event)
        self.succeeded = bool(terminal and terminal[-1]['type'] == 'turn.completed' and (attempt/'result.txt').is_file())
        return 0 if self.succeeded else 1  # Observer state, not a fabricated native exit code.


def resume_findings():
    """Reconcile the v1 expected-review-finding hold; preserve all frozen history."""
    with (BASE / 'coordinator.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        state = read(BASE / 'state.json')
        processes = process_inventory()
        for _, command in processes.values():
            if command.startswith(CODEX + ' exec ') and str(BASE / 'locales') in command:
                raise ValueError('Editorial request still survives; do not duplicate it')
        if state.get('pid') in processes or any(t.get('workerPid') in processes for t in state['tasks'].values()):
            raise ValueError('Reconcile surviving coordinator/worker identity first')
        if state['status'] != 'needs-attention':
            raise ValueError('Expected the exact terminal v1 hold')
        reason = 'Independent findings require a consolidated correction/exact delta; preserve this cycle'
        if not state['alerts'] or any(reason not in a.get('reason', '') for a in state['alerts']):
            raise ValueError('Unrelated guards cannot be cleared by this review-transition repair')
        old_manifest = BASE / 'manifest.json'
        original = read(old_manifest)
        for path, fingerprint in original['files'].items():
            if sha(path) != fingerprint:
                raise ValueError('Historical dependency changed: ' + path)
        root_locales = []
        for locale, task in state['tasks'].items():
            if task['phase'] == 'independent' and task['status'] == 'needs-attention':
                review = read(BASE / 'locales' / locale / 'independent-review.json')
                if review.get('status') == 'findings' and review.get('findings'):
                    root_locales.append(locale)
        if not root_locales:
            raise ValueError('No bound independent findings to repair')
        destination = BASE / VERSION
        if destination.exists():
            raise ValueError('Repair version exists; inspect its receipt instead of repeating')
        stamp = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
        receipt_dir = BASE / ('finding-recovery-' + stamp)
        receipt_dir.mkdir()
        (receipt_dir / 'state.before.json').write_bytes((BASE / 'state.json').read_bytes())
        write(receipt_dir / 'intent.json', {'status':'preparing-immutable-repair', 'roots':root_locales,
            'originalManifestSha256':sha(old_manifest), 'policy':'No live editorial process; existing draft processes untouched.'})
        destination.mkdir()
        for name in ('finalize-localizations.py','monitor-localization.py','validate-localization-assets.py','localization_inventory.py'):
            shutil.copy2(ROOT / 'scripts' / name, destination / name)
        manifest = dict(original, version=VERSION, preparedAt=now(), previousManifest=str(old_manifest),
                        previousManifestSha256=sha(old_manifest))
        manifest['files'] = {**original['files'], str(old_manifest):sha(old_manifest),
                            **{str(p):sha(p) for p in destination.glob('*.py')}}
        write(destination / 'manifest.json', manifest)
        for locale in root_locales:
            value = validate_independent_input(locale)
            queue_correction(locale, state['tasks'][locale], value, BASE / 'locales' / locale / 'independent-review.json')
        for locale, task in state['tasks'].items():
            if locale in root_locales:
                task.pop('error', None)
                continue
            if task['status'] != 'needs-attention' or reason not in task.get('error','') or task['phase'] != 'semantic':
                raise ValueError('Unrelated stopped assignment requires separate reconciliation')
            task.update(status='queued', workerPid=None)
            task.pop('error', None)
        state.update(status='finding-repair-ready', pid=None, alerts=[], dispatchHeld=False,
                     executionVersion=VERSION, findingRecovery=str(receipt_dir), updatedAt=now())
        write(BASE / 'state.json', state)
        receipt = {'status':'same-session-correction-and-independent-delta-ready', 'at':now(),
            'rootLocales':root_locales, 'existingLocales':list(state['tasks']),
            'frozenRunner':str(destination / 'finalize-localizations.py'), 'newLocaleStarts':'barred until repairs clean',
            'originalManifestUnchanged':sha(old_manifest)==manifest['previousManifestSha256'],
            'oldEvidence':'Preserved byte-exact; snapshots and all current progress retained',
            'coordinatorUsage':'Mixed/unmeasured; reporting tail/platform overhead unmeasured.'}
        write(receipt_dir / 'receipt.json', receipt)
        print(json.dumps(receipt))


def resume_validated_repair(reason, previous_version, receipt_prefix, completed=False, semantic_resume=False, measurement_upgrade=False, prepared_proposals=None):
    """Validate the exact local repair and adopt every surviving request unchanged."""
    state = read(BASE / 'state.json')
    roots = [l for l,t in state['tasks'].items() if t.get('status') == 'needs-attention'
             and (completed or semantic_resume or t.get('phase') == 'correction') and t.get('error') == reason]
    if measurement_upgrade:
        roots=[l for l,t in state['tasks'].items() if t.get('status')=='running' and t.get('phase')=='semantic'
               and any(r.get('locale')==l and r.get('outcome')=='continued-after-verified-cost-window-repair' for r in state['attempts'])]
        roots += [l for l,t in state['tasks'].items() if t.get('status')=='needs-attention' and t.get('error')==reason]
    allowed_reasons={reason} | ({'Sustained normalized token growth over three nonoverlapping windows'} if semantic_resume else set())
    if not roots or any(a['reason'] not in allowed_reasons or a['locale'] not in roots for a in state['alerts']):
        raise ValueError('Exact repair rejection not present; unrelated guards preserved')
    destination = BASE / VERSION
    if destination.exists():
        raise ValueError('Execution version exists; reconcile its receipt rather than repeating')
    prior_manifest = BASE / previous_version / 'manifest.json'
    old = read(prior_manifest)
    for path, fingerprint in old['files'].items():
        if sha(path) != fingerprint:
            raise ValueError('Prior immutable dependency changed')
    destination.mkdir()
    for name in ('finalize-localizations.py','monitor-localization.py','validate-localization-assets.py','localization_inventory.py'):
        shutil.copy2(ROOT / 'scripts' / name, destination / name)
    manifest = dict(old, version=VERSION, preparedAt=now(), previousManifest=str(prior_manifest))
    manifest['files'] = {**old['files'], str(prior_manifest):sha(prior_manifest),
                        **{str(p):sha(p) for p in destination.glob('*.py')}}
    write(destination / 'manifest.json', manifest)
    proofs = {}
    for locale in roots:
        if measurement_upgrade:
            proofs[locale]=(validate_legacy_closure_checkpoint(locale,state['tasks'][locale]) if state['tasks'][locale]['status']=='needs-attention' else annotate_cost_epoch(locale,state['tasks'][locale],state));continue
        if semantic_resume:
            proofs[locale]=validate_cost_recovery(locale,state['tasks'][locale]);continue
        value = validate_independent_input(locale, prepared_proposals[locale]) if prepared_proposals and locale in prepared_proposals else validate_independent_input(locale)
        task = state['tasks'][locale]
        ids = (validate_delta(value, task['repairRequest']) if 'delta' in value and task.get('repairRequest')
               else Path(value['closureIds']).read_text().splitlines())
        proofs[locale] = {'deltaIds':ids, 'candidateSha256':sha(value['candidate']),
                         'previousInputSha256':sha(value['delta']['previousInput']) if value.get('delta') else None,
                         'previousReviewSha256':sha(value['delta']['previousReview']) if value.get('delta') else None}
    stamp = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
    receipt_dir = BASE / (receipt_prefix + '-' + stamp)
    receipt_dir.mkdir()
    (receipt_dir / 'state.before.json').write_bytes((BASE/'state.json').read_bytes())
    old_pid = state.get('pid')
    old_process = process_inventory().get(old_pid)
    if old_process:
        expected_script = str(BASE / previous_version / 'finalize-localizations.py')
        if expected_script + ' run' not in old_process[1]:
            raise ValueError('Coordinator PID belongs to another command')
    write(receipt_dir / 'intent.json', {'status':'verified-local-coordinator-handoff', 'proofs':proofs,
          'oldCoordinatorPid':old_pid, 'oldCoordinatorCommand':old_process[1] if old_process else None,
          'policy':'Only the exact local observer may stop; preserve all independent native requests and their immutable prior helpers.'})
    if old_process:
        if process_inventory().get(old_pid) != old_process:
            raise ValueError('Coordinator identity changed before handoff')
        os.kill(old_pid, signal.SIGTERM)
        for _ in range(50):
            current = process_inventory().get(old_pid)
            if current is None or process_exited(old_pid):
                break
            if current[1] != old_process[1]:
                raise ValueError('Coordinator PID reused during handoff')
            time.sleep(.1)
        else:
            raise ValueError('Verified observer has not exited; never start a duplicate')
    with (BASE/'coordinator.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        state = read(BASE/'state.json')
        live = process_inventory()
        survivors = []
        for locale, task in state['tasks'].items():
            if task['status'] != 'running':
                continue
            attempt = Path(task['activeAttempt'])
            launch_info = read(attempt/'launch.json')
            process = live.get(task['workerPid'])
            if process:
                command = process[1]
                if str(attempt/'result.txt') not in command or not command.startswith(CODEX+' exec '):
                    raise ValueError('Surviving request identity mismatch')
                if launch_info.get('sessionId') and launch_info['sessionId'] not in command:
                    raise ValueError('Surviving request session mismatch')
            else:
                command = ' '.join(launch_info['command'])
            task['adoptFrom'] = {'pid':task['workerPid'], 'command':command, 'attempt':str(attempt)}
            survivors.append(locale)
        if completed:
            roots = [l for l,t in state['tasks'].items() if t.get('status')=='needs-attention' and t.get('error')==reason]
        for locale in roots:
            task=state['tasks'][locale]
            if measurement_upgrade:
                if task['status']=='needs-attention':
                    validate_legacy_closure_checkpoint(locale,task)
                    task.update(status='queued',workerPid=None)
                    record=next(r for r in state['attempts'] if r.get('attempt')==task['activeAttempt'])
                    record.update(outcome='continued-after-legacy-closure-guard-repair',checkpointValidatedAt=now())
                else:annotate_cost_epoch(locale,task,state)
            elif semantic_resume:
                validate_cost_recovery(locale,task)
                task.update(status='queued',workerPid=None,costNormalizationEpochAt=now())
                record=next(r for r in state['attempts'] if r.get('attempt')==task['activeAttempt'])
                record.update(outcome='continued-after-verified-cost-window-repair',checkpointValidatedAt=now())
            elif completed:
                accept_recorded_checkpoint(locale,task,state)
            else:
                if prepared_proposals and locale in prepared_proposals:
                    current = BASE / 'locales' / locale / 'independent-input.json'
                    (receipt_dir / (locale + '-independent-input.before.json')).write_bytes(current.read_bytes())
                    value = validate_independent_input(locale, prepared_proposals[locale])
                    validate_delta(value, task['repairRequest'])
                    write(current, value)
                validate_delta(validate_independent_input(locale),task['repairRequest'])
                task.update(status='queued', phase='independent-delta', workerPid=None)
                if prepared_proposals and locale in prepared_proposals:
                    records = [r for r in state['attempts'] if r.get('attempt') == task['activeAttempt']]
                    if len(records) != 1 or records[0].get('exitCode') != 0:
                        raise ValueError('Prepared correction lacks unique completed request ledger')
                    records[0].update(outcome='queued-after-exact-provenance-recovery', checkpointValidatedAt=now())
            task.pop('error',None)
        state['alerts'] = [a for a in state['alerts'] if not(a['locale'] in roots and a['reason'] in allowed_reasons)]
        state.update(status='handoff-ready', pid=None, executionVersion=VERSION,
                     identityHandoff=str(receipt_dir), updatedAt=now())
        write(BASE/'state.json',state)
        result={'status':'same-reviewer-delta-ready-survivors-preserved', 'proofs':proofs,
                'adoptedAssignments':survivors, 'frozenRunner':str(destination/'finalize-localizations.py'),
                'scope':'No target wording changed or worker request repeated. Exact repaired delta verified; distinct independent reviewer acceptance remains required.'}
        write(receipt_dir/'receipt.json',result)
        print(json.dumps(result))


def restore_request_snapshot(locale, expected):
    """Recover exact old request bytes from its actual native command output."""
    directory = BASE / 'locales' / locale
    matches = {}
    for events in sorted((directory / 'attempts').glob('*/*/events.jsonl')):
        for line in events.read_text().splitlines():
            try:
                event = json.loads(line)
            except ValueError:
                continue
            item = event.get('item', {})
            if event.get('type') != 'item.completed' or item.get('type') != 'command_execution' or 'repair-request' not in item.get('command', ''):
                continue
            output = item.get('aggregated_output', '')
            for position, char in enumerate(output):
                if char != '{':
                    continue
                try:
                    value, _ = json.JSONDecoder().raw_decode(output[position:])
                except ValueError:
                    continue
                if not isinstance(value, dict) or value.get('locale') != locale or 'previousInputSha256' not in value:
                    continue
                data = (json.dumps(value, ensure_ascii=False, indent=2) + '\n').encode()
                if hashlib.sha256(data).hexdigest() == expected:
                    matches[data] = {'events': str(events), 'eventsSha256': sha(events), 'itemId': item['id']}
    if len(matches) != 1:
        raise ValueError('Historical request cannot be reconstructed byte-exactly')
    data, proof = next(iter(matches.items()))
    target = archive_request(directory / 'repair-request.json', data)
    return {'snapshot': str(target), 'sha256': expected, **proof}


def resume_request_provenance():
    state = read(BASE / 'state.json')
    task = state['tasks'].get('sr', {})
    reason = task.get('error', '')
    if state.get('executionVersion') != 'editorial-v11' or 'its files map binds the mutable sr/repair-request.json' not in reason:
        raise ValueError('Exact mutable-request provenance incident absent')
    if state['alerts'] != [{'locale': 'sr', 'reason': reason}]:
        raise ValueError('Unrelated guards must remain held')
    directory = BASE / 'locales/sr'
    previous = read(task['repairRequest']['previousInput'])
    expected = previous['files'][str(directory / 'repair-request.json')]
    proof = restore_request_snapshot('sr', expected)
    # All old handoff/review bytes remain in place; only the operational pointer
    # gets a new ready value after the exact blocked proposal passes every gate.
    turn = read(directory / 'turn-result.json')
    proposal = Path(turn['preparedProposal']).resolve()
    proposal.relative_to(directory / 'cycle-03')
    value = read(proposal)
    if turn.get('status') != 'blocked' or value.get('status') != 'blocked':
        raise ValueError('Author blocked proposal changed')
    ready = dict(value, status='ready-for-independent-diff')
    ledger = [r for r in state['attempts'] if r.get('attempt') == task['activeAttempt']]
    if len(ledger) != 1 or ledger[0].get('exitCode') != 0 or session_from_events(Path(task['activeAttempt']) / 'events.jsonl') != task['sessions']['correction']:
        raise ValueError('Completed original-author proposal identity differs')
    write(directory / 'repair-request-history' / expected / 'recovery-proof.json', proof)
    resume_validated_repair(reason, 'editorial-v11', 'request-provenance-recovery', prepared_proposals={'sr': ready})


def resume_legacy_dependency():
    state = read(BASE / 'state.json')
    task = state['tasks'].get('he', {})
    reason = task.get('error', '')
    if state.get('executionVersion') != 'editorial-v12' or 'immutable independent LOCATION0046_NAME finding' not in reason:
        raise ValueError('Exact legacy Hebrew dependency incident absent')
    if state['alerts'] != [{'locale': 'he', 'reason': reason}]:
        raise ValueError('Unrelated guards must remain held')
    directory = BASE / 'locales/he'
    turn = read(directory / 'turn-result.json')
    proposal = Path(turn['proposedInput']).resolve()
    proposal.relative_to(directory / 'cycle-02')
    if turn.get('status') != 'blocked' or turn.get('files', {}).get(str(proposal)) != sha(proposal):
        raise ValueError('Author prepared proposal changed')
    ready = read(proposal)
    if ready.get('status') != 'ready-for-independent-diff':
        raise ValueError('Prepared delta is not operationally ready')
    records = [r for r in state['attempts'] if r.get('attempt') == task['activeAttempt']]
    if len(records) != 1 or records[0].get('exitCode') != 0 or session_from_events(Path(task['activeAttempt']) / 'events.jsonl') != task['sessions']['correction']:
        raise ValueError('Original author proposal request identity differs')
    resume_validated_repair(reason, 'editorial-v12', 'legacy-dependency-recovery', prepared_proposals={'he': ready})


def resume_identical_handoff():
    resume_validated_repair('Repair substituted its previous handoff/reviewer', 'editorial-v2', 'identity-handoff')


def resume_closure_findings():
    state = read(BASE / 'state.json')
    task = state['tasks'].get('ko', {})
    reason = task.get('error', '')
    if 'frozen editorial-v3 validate_delta rejects the synthetic closure finding' not in reason:
        raise ValueError('Known typed closure rejection is absent; preserve unrelated blockers')
    resume_validated_repair(reason, 'editorial-v3', 'closure-handoff')


def preflight_runtime():
    # Import the real validator/dependencies before any inference or state change.
    # Resolving a venv Python symlink before launch can lose its site-packages.
    frozen_module('final_runtime_preflight', 'validate-localization-assets.py')


def accept_recorded_checkpoint(locale, task, state):
    attempt=Path(task['activeAttempt'])
    records=[r for r in state['attempts'] if r.get('attempt')==str(attempt) and r.get('locale')==locale and r.get('phase')==task['phase']]
    if len(records)!=1 or records[0].get('exitCode')!=0 or records[0].get('outcome')!='CLI exited; checkpoint validation pending':
        raise ValueError('No unique successfully exited pending checkpoint; never repeat or double-count a request')
    record=records[0];launch_info=read(attempt/'launch.json');session=session_from_events(attempt/'events.jsonl')
    if not session or session!=record['sessionId'] or (launch_info.get('sessionId') and session!=launch_info['sessionId']):
        raise ValueError('Recorded checkpoint session mismatch')
    terminal=False
    for line in (attempt/'events.jsonl').read_text().splitlines():
        try:event=json.loads(line)
        except json.JSONDecodeError:continue
        if event.get('type')=='turn.failed':raise ValueError('Recorded request has a failed terminal event')
        if event.get('type')=='turn.completed':terminal=True
    if not terminal or not (attempt/'result.txt').is_file():
        raise ValueError('Recorded request has no complete terminal result')
    accept_checkpoint(locale,task,session,launch_info,record,state)
    record['checkpointValidatedAt']=now()


def resume_report_boundaries():
    """Recover the three verified v8 report-boundary failures without new inference."""
    previous_version = 'editorial-v8'
    with (BASE / 'coordinator.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        state = read(BASE / 'state.json')
        processes = process_inventory()
        if state.get('pid') in processes or any(command.startswith(CODEX + ' exec ') and str(BASE/'locales') in command
                                               for _, command in processes.values()):
            raise ValueError('Existing observer/requests must be preserved and reconciled')
        if state.get('executionVersion') != previous_version:
            raise ValueError('Report repair requires the exact v8 checkpoint')
        errors = {'vi': "unhashable type: 'dict'", 'cs': 'Independent handoff hash mismatch'}
        if set(a['locale'] for a in state['alerts']) != {'vi','id','cs'}:
            raise ValueError('Unexpected blockers; do not clear unrelated guards')
        for locale, reason in errors.items():
            if state['tasks'][locale].get('error') != reason or state['tasks'][locale]['status'] != 'needs-attention':
                raise ValueError('Exact report-boundary checkpoint absent')
        id_task = state['tasks']['id']
        if id_task.get('phase') != 'correction' or not id_task.get('error','').startswith('Worker blocker: Both evidence corrections are accepted and packaged'):
            raise ValueError('Exact evidence-classification checkpoint absent')
        proposal_path = BASE/'locales/id/cycle-02/proposed-independent-input.json'
        proposal = read(proposal_path)
        blocked = read(BASE/'locales/id/turn-result.json')
        if (blocked.get('proposal') != str(proposal_path) or blocked.get('proposalSha256') != sha(proposal_path)
                or proposal.get('status') != 'blocked-controller-contract'):
            raise ValueError('Blocked author proposal identity/status changed')
        # The guard-only blocked proposal is retained verbatim. Promote only its
        # operational readiness label, after validating all other fields/deltas.
        ready = dict(proposal, status='ready-for-independent-diff')
        old_path = BASE / previous_version / 'manifest.json'
        old = read(old_path)
        for path, fingerprint in old['files'].items():
            if sha(path) != fingerprint:
                raise ValueError('Prior frozen dependency changed')
        destination = BASE / VERSION
        if destination.exists():
            raise ValueError('Repair revision already exists; reconcile its receipt')
        stamp = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
        evidence = BASE / ('report-boundary-recovery-' + stamp)
        evidence.mkdir()
        (evidence/'state.before.json').write_bytes((BASE/'state.json').read_bytes())
        for locale in ('vi','id','cs'):
            for name in ('independent-input.json','turn-result.json'):
                (evidence/(locale+'-'+name)).write_bytes((BASE/'locales'/locale/name).read_bytes())
        write(evidence/'intent.json', {'status':'preparing', 'version':VERSION, 'previousVersion':previous_version,
              'scope':'Report-schema/provenance repair only; no source/target wording or original finding changes.'})
        destination.mkdir()
        for name in ('finalize-localizations.py','monitor-localization.py','validate-localization-assets.py','localization_inventory.py'):
            shutil.copy2(ROOT/'scripts'/name,destination/name)
        manifest = dict(old, version=VERSION, preparedAt=now(), previousManifest=str(old_path))
        manifest['files'] = {**old['files'], str(old_path):sha(old_path), **{str(p):sha(p) for p in destination.glob('*.py')}}
        write(destination/'manifest.json',manifest)
        preflight_runtime()
        validate_independent_input('id',ready)
        ids = validate_delta(ready,id_task['repairRequest'])
        # The original CS marker is reconstructible from the exact native launch encoding/hash.
        provenance = freeze_handoff_marker('cs')
        for locale in ('vi','cs'):
            accept_recorded_checkpoint(locale,state['tasks'][locale],state)
        attempt = Path(id_task['activeAttempt'])
        records = [r for r in state['attempts'] if r.get('attempt') == str(attempt)]
        if len(records)!=1 or records[0].get('exitCode')!=0 or records[0]['outcome']!='CLI exited; checkpoint validation pending':
            raise ValueError('No unique completed evidence-repair request')
        if session_from_events(attempt/'events.jsonl') != records[0]['sessionId']:
            raise ValueError('Evidence-repair session identity changed')
        if read(BASE/'locales/id/independent-input.json') not in (read(id_task['repairRequest']['previousInput']),proposal,ready):
            raise ValueError('Current handoff no longer equals the author-retained previous input')
        write(BASE/'locales/id/independent-input.json',ready)
        validate_independent_input('id')
        id_task.update(phase='independent-delta',status='queued',workerPid=None,repairPending=True)
        records[0].update(outcome='queued',checkpointValidatedAt=now(),evidenceRepairDeltaCount=len(ids))
        for locale in ('vi','id','cs'):
            state['tasks'][locale].pop('error',None)
        state.update(pid=None,status='report-boundaries-repaired',alerts=[],dispatchHeld=False,
                     executionVersion=VERSION,reportBoundaryRecovery=str(evidence),updatedAt=now())
        write(evidence/'receipt.json',{'status':'three-report-boundaries-validated','frozenRunner':str(TOOL),
              'csOperationalSnapshot':provenance,'idExactDeltaCount':len(ids),
              'viAndCs':'Existing completed independent reviews accepted into their original-author correction phases.',
              'sameSessionAssignments':{l:state['tasks'][l]['sessions'] for l in ('vi','id','cs')},
              'newModelRequests':0,'usageAccounting':'Existing attempt ledgers retained; no added or duplicated request usage.',
              'newLocales':'Remain excluded while any existing correction is pending.'})
        write(BASE/'state.json',state)
        print(json.dumps({'receipt':str(evidence),'frozenRunner':str(TOOL),
                          'existingQueue':{l:state['tasks'][l]['phase'] for l in ('vi','id','uk','ar','cs','hu')}}))


def resume_runtime_checkpoints():
    module('prior_runtime_preflight', BASE / 'editorial-v4/validate-localization-assets.py')
    resume_validated_repair("No module named 'UnityPy'", 'editorial-v4', 'runtime-handoff', completed=True)


def validate_cost_recovery(locale, task):
    if task['phase']!='semantic' or 'Sustained normalized token growth over three nonoverlapping windows' not in task.get('error',''):
        raise ValueError('Known packet-window guard not present')
    attempt=Path(task['activeAttempt'])
    if audit_events(attempt,task):raise ValueError('Actual instruction/glossary reread remains unresolved')
    before=packet(locale)
    if before['reviewed']<=0 or before['reviewed']>=before['total']:
        raise ValueError('Expected verified partial semantic coverage absent')
    alert=audit_efficiency(locale,task)
    if alert:raise ValueError('Comparable complete-cycle growth remains unresolved: '+json.dumps(alert))
    windows=task['cycleEfficiency']['windows']
    if len([w for w in windows if w['cohort']=='semantic-story'])<2:
        raise ValueError('Insufficient comparable cycle evidence to resolve the old story guard')
    records=read(BASE/'state.json')['attempts']
    matches=[r for r in records if r.get('attempt')==str(attempt)]
    if len(matches)!=1 or matches[0].get('outcome')!='CLI exited; checkpoint validation pending':
        raise ValueError('Cost-stopped request already reconciled or ambiguous')
    result=read(BASE/'locales'/locale/'turn-result.json')
    if result.get('status')!='blocked' or 'Sustained normalized token growth' not in result.get('reason',''):
        raise ValueError('Cost-stopped checkpoint no longer matches the exact incident')
    terminal=[]
    with (attempt/'events.jsonl').open('rb') as stream:
        stream.seek(max(0,(attempt/'events.jsonl').stat().st_size-65536))
        for line in stream:
            try:event=json.loads(line)
            except ValueError:continue
            if event.get('type') in ('turn.completed','turn.failed'):terminal.append(event['type'])
    if not terminal or terminal[-1]!='turn.completed' or not (attempt/'result.txt').is_file():
        raise ValueError('Cost-stopped request lacks a completed native result')
    return {'verifiedSemanticIds':before['reviewed'],'newCycleAlert':None,'comparableStoryCycles':[w for w in windows if w['cohort']=='semantic-story'],
            'scope':'Preserve full read coverage and usage; continue the same session from its next unread packet.'}


def validate_legacy_closure_checkpoint(locale, task):
    directory=BASE/'locales'/locale;result=read(directory/'turn-result.json')
    if task['phase']!='correction' or result.get('status')!='blocked' or 'lack kind=closure' not in result.get('reason',''):
        raise ValueError('Exact legacy closure correction checkpoint absent')
    checkpoint=Path(result['checkpoint']).resolve();checkpoint.relative_to(directory.resolve())
    if sha(checkpoint)!=result['checkpointSha256']:raise ValueError('Legacy closure checkpoint changed')
    data=read(checkpoint)
    for path,fingerprint in data['files'].items():
        if sha(path)!=fingerprint:raise ValueError('Legacy checkpoint input changed: '+path)
    request=read(directory/'repair-request.json');review=read(request['previousReview'])
    if sha(request['previousReview'])!=request['previousReviewSha256']:raise ValueError('Legacy independent review changed')
    _,_,rows=load_locale(locale);by_uid={r['uid']:r for r in rows}
    value={'adjudication':str(checkpoint.parent/'adjudication.json'),'files':data['files']}
    required=set()
    for finding in review['findings']:required.update(closure_resolution(finding,value,request['previousReview'],by_uid))
    return {'checkpointSha256':sha(checkpoint),'explicitMissingDependencies':len(required),'priorReviewSha256':sha(request['previousReview']),
            'scope':'Author resumes the same correction session to finish selector/cumulative/delta handoff. No target changes or independent acceptance inferred.'}


def annotate_cost_epoch(locale, task, state):
    records=[r for r in state['attempts'] if r.get('locale')==locale and r.get('outcome')=='continued-after-verified-cost-window-repair']
    if len(records)!=1:raise ValueError('Recovery epoch lacks a unique recorded terminal request')
    epoch=records[0]['checkpointValidatedAt'];item=task['cycleEfficiency']
    task['costNormalizationEpochAt']=epoch;item['epochAt']=epoch
    stamp=lambda v:datetime.datetime.fromisoformat(v.replace('Z','+00:00'))
    excluded=[]
    for window in item['windows']:
        if stamp(window['fromAt'])<stamp(epoch)<=stamp(window['at']):
            window['comparisonStatus']='excluded-verified-recovery-crossing'
            window['comparisonEpochAt']=epoch;excluded.append(window['at'])
    consecutive=0
    for window in reversed(item['windows']):
        if window.get('comparisonStatus') or not window['aboveReference'] or window['cohort']!=item.get('lastCohort'):break
        consecutive+=1
    item['consecutiveHighWindows']=consecutive
    return {'epochAt':epoch,'annotatedCycles':excluded,'usage':'Original request/cycle counters retained exactly; only comparison applicability corrected.'}


def upgrade_recovery_measurement():
    state=read(BASE/'state.json');reason=state['tasks'].get('pl',{}).get('error','')
    if 'lack kind=closure and their IDs do not start closure:' not in reason:
        raise ValueError('Exact legacy closure classification blocker absent')
    resume_validated_repair(reason,'editorial-v6','cost-epoch-handoff',measurement_upgrade=True)


def resume_cost_guard():
    state=read(BASE/'state.json');reason=state['tasks'].get('zh-TW',{}).get('error','')
    if 'Sustained normalized token growth over three nonoverlapping windows' not in reason:
        raise ValueError('Known Chinese packet-window guard absent')
    resume_validated_repair(reason,'editorial-v5','cost-handoff',semantic_resume=True)


def audit_events(attempt, task):
    monitor = frozen_module('final_read_monitor', 'monitor-localization.py')
    path = attempt / 'events.jsonl'
    if not path.exists():
        return []
    seen, violations = set(), []
    launch = read(attempt / 'launch.json')
    for line in path.read_text().splitlines():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        item = event.get('item', {})
        if event.get('type') != 'item.completed' or item.get('type') != 'command_execution':
            continue
        command, output = item.get('command', ''), item.get('aggregated_output', '')
        names = monitor.DOCS.findall(command) + monitor.GLOSSARIES.findall(command)
        references = monitor.reference_paths(RUN, RUN / 'locales' / task['locale'], names)
        violations.extend(monitor.rereads(command, 'resume' if launch['sessionId'] else 'fresh', seen,
            len(output), output, references, RUN / 'special-scenes.json'))
    if not launch['sessionId']:
        session = session_from_events(path)
        if session and violations:
            violations, _ = monitor.classify_recoveries(violations, 'fresh',
                monitor.truncated_startup_documents(session), set())
    return sorted(set(violations))


def read_compaction_points(path, cursor):
    """Incremental bounded telemetry only; never copy journal/context into model input."""
    path=Path(path);stat=path.stat()
    if cursor.get('inode') not in (None,stat.st_ino) or cursor.get('offset',0)>stat.st_size:
        raise ValueError('Cost journal identity/length changed')
    points=[]
    with path.open('rb') as stream:
        if not cursor:
            stream.seek(max(0,stat.st_size-8*1024*1024))
            if stream.tell():stream.readline()
            cursor.update(inode=stat.st_ino,offset=stream.tell())
        stream.seek(cursor['offset']);limit=stream.tell()+8*1024*1024
        while stream.tell()<limit:
            start=stream.tell();line=stream.readline(limit-start)
            if line and not line.endswith(b'\n') and len(line)==limit-start:
                raise ValueError('Cost telemetry record exceeds bounded read limit')
            if not line or not line.endswith(b'\n'):
                stream.seek(start);break
            try:event=json.loads(line)
            except ValueError:continue
            if event.get('type')=='compacted':cursor['pendingCompaction']=event['timestamp']
            payload=event.get('payload',{})
            if (cursor.get('pendingCompaction') and event.get('type')=='event_msg'
                    and payload.get('type')=='token_count'):
                usage=(payload.get('info') or {}).get('total_token_usage')
                if usage:
                    points.append({'at':cursor.pop('pendingCompaction'),'usage':usage})
        cursor['offset']=stream.tell()
    return points


def consume_compaction_cycle(item, point, receipts, monitor):
    previous=item.get('previous');item['previous']=point
    if previous is None:return None
    stamp=lambda v:datetime.datetime.fromisoformat(v.replace('Z','+00:00'))
    rows=[r for r in receipts if stamp(previous['at'])<stamp(r['at'])<=stamp(point['at'])]
    epoch=item.get('epochAt')
    if epoch and stamp(previous['at'])<stamp(epoch)<=stamp(point['at']):
        item.setdefault('excludedCycles',[]).append({'fromAt':previous['at'],'at':point['at'],'epochAt':epoch,
            'usage':{k:point['usage'][k]-previous['usage'][k] for k in ['input_tokens','cached_input_tokens','output_tokens']},
            'sourceWords':sum(r['sourceWords'] for r in rows),'reason':'Cycle crosses verified guard recovery; full usage retained, ordinary reading denominator is not comparable.'})
        item['consecutiveHighWindows']=0;item['lastCohort']=None;return None
    cohorts={r['cohort'] for r in rows}
    if len(cohorts)!=1 or 'mixed' in cohorts:
        item['consecutiveHighWindows']=0;return None
    cohort='semantic-'+next(iter(cohorts))
    words=sum(r['sourceWords'] for r in rows)
    reference=item.setdefault('referencesByCohort',{}).get(cohort)
    window=monitor.cost_window(dict(previous,cohort=cohort,words=0,batches=0),
        dict(point,cohort=cohort,words=words,batches=len(rows)),reference)
    if window is None:
        item['consecutiveHighWindows']=0;return None
    window.update(at=point['at'],fromAt=previous['at'],cohort=cohort,measurement='complete-compaction-cycle')
    item.setdefault('windows',[]).append(window)
    if reference is None:item['referencesByCohort'][cohort]=window
    same=item.get('lastCohort')==cohort
    item['consecutiveHighWindows']=(item.get('consecutiveHighWindows',0)+1 if same else 1) if window['aboveReference'] else 0
    item['lastCohort']=cohort
    if item['consecutiveHighWindows']==monitor.POLICY['sustainedWindows']:
        return {'at':point['at'],'reason':'Sustained token growth over three complete comparable compaction cycles',
                'window':window,'reference':reference}
    return None


def audit_efficiency(locale, task):
    if task['phase']!='semantic':return None
    attempt=Path(task['activeAttempt']);session=session_from_events(attempt/'events.jsonl')
    if not session:return None
    item=task.setdefault('cycleEfficiency',{'version':'compaction-aligned-v1','sessionId':session,'cursor':{},'previous':None,'windows':[],'referencesByCohort':{}})
    item['epochAt']=task.get('costNormalizationEpochAt')
    if item['sessionId']!=session:
        return {'reason':'Cost session identity changed; no cross-session normalization'}
    files=list((Path.home()/'.codex/sessions').glob('*/*/*/*'+session+'.jsonl'))
    if len(files)!=1:
        item['telemetry']='unavailable';return None
    monitor=frozen_module('final_cycle_monitor','monitor-localization.py')
    receipts=[read(p) for p in sorted((BASE/'locales'/locale/'coverage').glob('*.json'))]
    receipts=[r for r in receipts if r['reviewerSession']==session]
    try:points=read_compaction_points(files[0],item['cursor'])
    except ValueError as error:return {'reason':str(error)}
    complete=sum(len(r['reviewedIds']) for r in receipts)==8229
    cutoff=max((r['at'] for r in receipts),default='')
    for point in points:
        if complete and datetime.datetime.fromisoformat(point['at'].replace('Z','+00:00'))>datetime.datetime.fromisoformat(cutoff):
            item['postReadTailExcluded']=True;continue
        try:alert=consume_compaction_cycle(item,point,receipts,monitor)
        except ValueError as error:return {'reason':str(error)}
        if alert:return alert
    item['telemetry']='complete-cycle boundaries; incomplete tail not normalized'
    return None


def launch(locale, task, state):
    directory = BASE / 'locales' / locale
    phase = task['phase']
    attempts = directory / 'attempts' / phase
    attempt = attempts / f'{len(list(attempts.glob("[0-9]*"))) + 1:04d}'
    attempt.mkdir(parents=True)
    session = task.get('sessions', {}).get(phase)
    command = [CODEX, 'exec', '--cd', str(ROOT), '--approve-for-me', '--skip-git-repo-check',
               '-c', 'model_reasoning_effort="medium"', '-c', 'model_auto_compact_token_limit=60000']
    if session:
        command += ['resume', session]
    command += ['--model', MODEL, '--json', '-o', str(attempt / 'result.txt'), '-']
    prompt = continuation(locale, phase) if session else bootstrap(locale, phase)
    recovery = task.get('capacityRecovery', {})
    if recovery.get('pending'):
        prompt += f'''\nThe previous native request ended with explicit model-capacity failure, not an editorial failure.
Your SAME session has {recovery['reviewedBefore']} / {recovery['total']} hash-verified semantic IDs already read.
Preserve those receipts and reuse retained instructions/glossary. Do not reread accepted packets.
Continue at the next unread packet. If all IDs are read, finish the consolidated proposal/handoff
from your recorded findings without another full read. Preserve all earlier cycle outputs.
'''
    (attempt / 'prompt.txt').write_text(prompt)
    write(attempt / 'launch.json', {'command': command, 'sessionId': session, 'usageBefore': usage(session),
          'reviewedBefore': packet(locale)['reviewed'], 'at': now(), 'model': MODEL, 'reasoning': 'medium'})
    write(directory / 'active-attempt.json', {'events': str(attempt / 'events.jsonl'), 'phase': phase})
    with (attempt / 'events.jsonl').open('xb') as out, (attempt / 'stderr.log').open('xb') as err:
        child = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=out, stderr=err, cwd=ROOT, start_new_session=True)
        task.update(status='running', workerPid=child.pid, activeAttempt=str(attempt), startedAt=now())
        state['tasks'][locale] = task
        write(BASE / 'state.json', state)
        child.stdin.write(prompt.encode())
        child.stdin.close()
    return child


def finish(locale, task, child, state):
    directory = BASE / 'locales' / locale
    attempt = Path(task['activeAttempt'])
    launch_info = read(attempt / 'launch.json')
    session = session_from_events(attempt / 'events.jsonl')
    record = {'locale': locale, 'phase': task['phase'], 'sessionId': session, 'attempt': str(attempt),
        'finishedAt': now(), 'exitCode': child.returncode, 'model': MODEL, 'reasoning': 'medium',
        'usage': usage_delta(launch_info['usageBefore'], usage(session)) if session else None,
        'adoptedWorker': bool(getattr(child, 'adopted', False)),
        'outcome': 'CLI exited; checkpoint validation pending'}
    state['attempts'].append(record)
    task['workerPid'] = None
    if child.returncode or (getattr(child, 'adopted', False) and not child.succeeded) or not session or (launch_info['sessionId'] and session != launch_info['sessionId']):
        raise ValueError('Failed/unknown CLI result or wrong session; no automatic replacement')
    accept_checkpoint(locale,task,session,launch_info,record,state)


def accept_checkpoint(locale, task, session, launch_info, record, state):
    directory = BASE / 'locales' / locale
    task.setdefault('sessions', {})[task['phase']] = session
    result = read(directory / 'turn-result.json')
    if result['status'] == 'blocked':
        raise ValueError('Worker blocker: ' + result.get('reason', 'unspecified'))
    if result['status'] == 'continue':
        if task['phase'] != 'semantic' or packet(locale)['reviewed'] <= launch_info['reviewedBefore'] or not result.get('reason'):
            raise ValueError('No verified progress; do not blindly redispatch')
        task['status'] = 'queued'
    elif task['phase'] == 'semantic' and result['status'] == 'semantic-ready':
        freeze_handoff_marker(locale)
        validate_independent_input(locale)
        task.update(phase='independent', status='queued')
    elif task['phase'] == 'correction' and result['status'] == 'correction-ready':
        freeze_handoff_marker(locale)
        value = validate_independent_input(locale)
        validate_delta(value, task['repairRequest'])
        task.update(phase='independent-delta', status='queued')
    elif task['phase'] in ('independent', 'independent-delta') and result['status'] == 'independent-ready':
        value = validate_independent_input(locale)
        review_path = Path(value.get('reviewOutput', directory / 'independent-review.json')).resolve()
        review_path.relative_to(directory.resolve())
        review = read(review_path)
        if session == task['sessions']['semantic']:
            raise ValueError('Independent reviewer is the semantic author')
        closure = Path(value['closureIds']).read_text().splitlines()
        expected = validate_delta(value, task['repairRequest']) if task['phase'] == 'independent-delta' else closure
        if review.get('reviewedUids') != expected or review.get('candidateSha256') != sha(value['candidate']) or review.get('closureIdsSha256') != sha(value['closureIds']):
            raise ValueError('Independent read does not match candidate and complete closure')
        rules = {r['id'] for r in read(ROOT / 'localization/review/mandatory-regressions.json')['rules']}
        if regression_check_ids(review.get('regressionChecks')) != rules:
            raise ValueError('Independent mandatory regression coverage incomplete')
        if review.get('status') == 'findings' and review.get('findings'):
            queue_correction(locale, task, value, review_path)
        elif review.get('status') != 'clean' or review.get('findings'):
            raise ValueError('Unexpected independent outcome; no clean acceptance inferred')
        else:
            task.update(status='editorial-reviewed-package-runtime-pending', repairPending=False, finishedAt=now(),
                        finalCandidate=value['candidate'], editorialReview=str(review_path))
    else:
        raise ValueError('Unexpected worker checkpoint')
    record['outcome'] = task['status']


def supervise():
    verified_manifest()
    preflight_runtime()
    with (BASE / 'coordinator.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        state = read(BASE / 'state.json')
        processes = process_inventory()
        adopted = {t['adoptFrom']['pid']:t['adoptFrom'] for t in state['tasks'].values() if t.get('adoptFrom')}
        for pid, (_, command) in processes.items():
            if str(BASE / 'locales') in command and command.startswith(CODEX + ' exec '):
                if pid not in adopted or command != adopted[pid]['command']:
                    raise ValueError('Unknown surviving finalization request; no duplicate dispatch')
        if state.get('pid') in processes or any(t.get('workerPid') in processes and not t.get('adoptFrom') for t in state['tasks'].values()):
            raise ValueError('Surviving finalization coordinator/children must be reconciled before resume')
        if any(t.get('status') == 'running' and not t.get('adoptFrom') for t in state['tasks'].values()):
            raise ValueError('Unreconciled prior attempts; no automatic repeat')
        state.update(status='running', pid=os.getpid())
        children, event_checks = {}, {}
        for locale, task in state['tasks'].items():
            if task.get('adoptFrom'):
                children[locale] = AdoptedRequest(task.pop('adoptFrom'))
                task['adoptedWorker'] = True
        while True:
            verified_manifest()
            draft = read(RUN / 'execution.json')
            processes = process_inventory()
            reservations, active_drafts = draft_reservations(draft, processes)
            for locale, child in list(children.items()):
                task = state['tasks'][locale]
                attempt = Path(task['activeAttempt'])
                session = session_from_events(attempt / 'events.jsonl')
                if session:
                    task.setdefault('sessions', {})[task['phase']] = session
                if time.monotonic() - event_checks.get(locale, 0) > 30:
                    violations = audit_events(attempt, task)
                    event_checks[locale] = time.monotonic()
                    if violations:
                        for reason in violations:
                            alert = {'locale': locale, 'reason': reason}
                            if alert not in state['alerts']:
                                state['alerts'].append(alert)
                    cost_alert = audit_efficiency(locale, task)
                    if cost_alert:
                        state['alerts'].append(dict(locale=locale, **cost_alert))
                if child.poll() is not None:
                    try:
                        finish(locale, task, child, state)
                    except Exception as error:
                        task.update(status='needs-attention', error=str(error), workerPid=None)
                        state['alerts'].append({'locale': locale, 'reason': str(error)})
                    del children[locale]
            for locale, task in state['tasks'].items():
                if task.get('capacityRecovery', {}).get('pending') and task['status'] != 'needs-attention':
                    try:
                        confirm_capacity_progress(locale, task)
                    except Exception as error:
                        alert = {'locale': locale, 'reason': str(error)}
                        if alert not in state['alerts']:
                            state['alerts'].append(alert)
            draft_blocked = any(t.get('status') == 'needs-attention' or t.get('repairPending') for t in draft['tasks'].values())
            blocked = bool(state['alerts']) or draft_blocked
            capacity = max(0, 6 - reservations - len(children))
            if not blocked:
                for locale in verified_manifest()['locales']:
                    if capacity <= 0:
                        break
                    task = state['tasks'].get(locale)
                    if task and task['status'] != 'queued':
                        continue
                    if not task:
                        if not fresh_locale_allowed(state):
                            continue
                        if draft['tasks'][locale]['status'] != 'draft-finished-awaiting-editorial':
                            continue
                        initialize_locale(locale)
                        task = {'locale': locale, 'phase': 'semantic', 'status': 'queued', 'sessions': {}}
                    children[locale] = launch(locale, task, state)
                    capacity -= 1
            for locale, task in state['tasks'].items():
                task.update(semanticPercent=packet(locale)['percent'])
            state.update(updatedAt=now(), activeDraftWorkers=active_drafts, draftReservations=reservations,
                         activeEditorialWorkers=list(children), globalActive=len(active_drafts)+len(children),
                         dispatchHeld=blocked, status='guard-held' if blocked else 'running')
            write(BASE / 'state.json', state)
            pending = any(l not in state['tasks'] or state['tasks'][l]['status'] == 'queued' for l in verified_manifest()['locales'])
            if not children and (blocked or not pending):
                state.update(pid=None, status='needs-attention' if blocked else 'editorial-queue-finished-package-runtime-pending')
                write(BASE / 'state.json', state)
                return
            time.sleep(5)


def status():
    state = read(BASE / 'state.json')
    print('locale | draft % | semantic read % | phase | status')
    for locale in verified_manifest()['locales']:
        draft = read(RUN / 'locales' / locale / 'progress.json')
        task = state['tasks'].get(locale, {})
        print(f'{locale:7} | {draft["translationPercent"]:6.2f} | {task.get("semanticPercent", 0):6.2f} | {task.get("phase", "queued")} | {task.get("status", "waiting")}')
    print(json.dumps({k: v for k,v in state.items() if k not in ('tasks','attempts')}, ensure_ascii=False))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest='command', required=True)
    for name in ('prepare', 'run', 'status', 'resume-findings', 'resume-identical-handoff', 'resume-closure-findings', 'resume-runtime-checkpoints', 'resume-cost-guard', 'upgrade-recovery-measurement', 'resume-report-boundaries', 'resume-capacity-failures', 'resume-request-provenance', 'resume-legacy-dependency'):
        sub.add_parser(name)
    for name in ('next', 'record'):
        p = sub.add_parser(name)
        p.add_argument('--locale', required=True)
        if name == 'record':
            p.add_argument('--packet', type=Path, required=True)
            p.add_argument('--review', type=Path, required=True)
    args = parser.parse_args()
    if args.command == 'prepare':
        prepare()
    elif args.command == 'run':
        supervise()
    elif args.command == 'status':
        status()
    elif args.command == 'resume-findings':
        resume_findings()
    elif args.command == 'resume-identical-handoff':
        resume_identical_handoff()
    elif args.command == 'resume-closure-findings':
        resume_closure_findings()
    elif args.command == 'resume-runtime-checkpoints':
        resume_runtime_checkpoints()
    elif args.command == 'resume-cost-guard':
        resume_cost_guard()
    elif args.command == 'upgrade-recovery-measurement':
        upgrade_recovery_measurement()
    elif args.command == 'resume-report-boundaries':
        resume_report_boundaries()
    elif args.command == 'resume-capacity-failures':
        resume_capacity_failures()
    elif args.command == 'resume-request-provenance':
        resume_request_provenance()
    elif args.command == 'resume-legacy-dependency':
        resume_legacy_dependency()
    elif args.command == 'next':
        next_packet(args.locale)
    elif args.command == 'record':
        record(args.locale, args.packet, args.review)


if __name__ == '__main__':
    main()
