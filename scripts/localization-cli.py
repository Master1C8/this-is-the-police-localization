#!/usr/bin/env python3
"""Six-lane CLI orchestration; translation wording is authored only by CLI workers."""
import argparse
import concurrent.futures
import datetime
import fcntl
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import threading

ROOT = Path('/Users/antonkrutov/Desktop/This is police')
MASTER = Path('/Users/antonkrutov/Desktop/SiteForMods')
CLI = '/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex'
PYTHON = str(ROOT / '.venv-localization/bin/python')
RUN = ROOT / 'localization/multilingual'
MODEL = 'gpt-6.1-sol'
STAGES = ['scope', 'probe', 'source', 'glossary', 'translate-edit', 'editorial', 'resources', 'package', 'runtime', 'delivery']

def now():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def read(path):
    def unique(pairs):
        result = {}
        for key, value in pairs:
            if key in result:
                raise ValueError('Duplicate key: ' + key)
            result[key] = value
        return result
    return json.loads(Path(path).read_text(), object_pairs_hook=unique)

def write(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_suffix(path.suffix + '.tmp')
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')
    temporary.replace(path)

def prepare():
    if RUN.exists():
        raise ValueError('Existing run: inspect status; do not overwrite or duplicate it')
    sys.path.insert(0, str(ROOT / 'scripts'))
    from localization_inventory import source_rows, source_inputs, preserved_sources
    assets = ROOT / 'localization/assets'
    rows = source_rows(assets)
    preserve = preserved_sources(assets)
    inventory = read(assets / 'translation-assets.json')
    assert inventory['translationInputs'] == source_inputs(assets)
    assert inventory['scopeSha256'] == sha(ROOT / 'localization/scope.json')
    old_run = ROOT / 'tasks/glossaries/runs/parallel-sol-20261021'
    old = read(old_run / 'manifest.json')
    source = MASTER / 'data/games/this-is-the-police/glossary.json'
    translations = read(MASTER / 'data/games/this-is-the-police/glossary-translations.json')
    assert sha(source) == old['sourceRawSha256']
    accepted = read(MASTER / 'data/game-drafts/this-is-the-police-glossary/reviews/parallel-sol-20261021/completion-audit.json')
    accepted_rows = {r['locale']: r for r in accepted['locales']}
    # Reuse the completed owner-selected queue, not a new game-specific language catalog.
    locales = [t['locale'] for t in old['tasks']]
    assert len(locales) == len(set(locales)) == 23 and 'ru' not in locales
    for locale in locales:
        layer = translations[locale]
        fingerprint = hashlib.sha256(json.dumps(layer, ensure_ascii=False, sort_keys=True, separators=(',', ':')).encode()).hexdigest()
        assert fingerprint == accepted_rows[locale]['canonicalLayerParsedSha256'], locale
    RUN.mkdir()
    tooling = RUN / 'tooling'
    tooling.mkdir()
    for name in ['localization-cli.py', 'assemble-locale-draft.py', 'localization_inventory.py', 'validate-localization-assets.py']:
        shutil.copy2(ROOT / 'scripts' / name, tooling / name)
    (RUN / 'source.en.jsonl').write_text(''.join(json.dumps(r, ensure_ascii=False) + '\n' for r in rows))
    write(RUN / 'preserve.json', preserve)
    shutil.copy2(source, RUN / 'glossary.en.json')
    shutil.copy2(ROOT / 'localization/review/special-scenes.json', RUN / 'special-scenes.json')
    config = {'schemaVersion': 1, 'createdAt': now(), 'model': MODEL, 'reasoning': 'medium', 'concurrency': 6,
              'sourceInputs': source_inputs(assets), 'sourceOccurrences': len(rows),
              'sourceDistinctKeys': len({r['id'] for r in rows}), 'locales': locales,
              'stages': STAGES, 'publication': 'not-authorized',
              'ownerDecisions': {'sixConcurrentCliProcesses': True, 'coordinatorMustNotTranslate': True,
                                'reuseRussianAssetSetForDrafts': True, 'deferRenderingUntilAfterDrafts': True,
                                'renderingDecision': 'Owner reply 2026-10-21: Да, начать черновики; проверку отображения выполнить позже'},
              'acceptance': {'source': 'provisional fixed Russian asset set; full source-role audit pending',
                             'probe': 'owner accepted deferral for drafts; no cross-script runtime claim',
                             'editorial': 'not-run', 'runtime': 'not-run', 'delivery': 'pending; canonical game folder has no Git repository'},
              'fingerprints': {}}
    for locale in locales:
        layer = translations[locale]
        fingerprint = hashlib.sha256(json.dumps(layer, ensure_ascii=False, sort_keys=True, separators=(',', ':')).encode()).hexdigest()
        assert fingerprint == accepted_rows[locale]['canonicalLayerParsedSha256'], locale
        directory = RUN / 'locales' / locale
        (directory / 'batches').mkdir(parents=True)
        write(directory / 'glossary.json', {locale: layer})
        shutil.copy2(old_run / 'coordinator' / locale / 'decisions-resolved.json', directory / 'glossary-decisions.json')
        write(directory / 'progress.json', {'locale': locale, 'phase': 'queued', 'translatedDistinctKeys': 0,
                                           'translationPercent': 0.0, 'editorial': 'not-run', 'runtime': 'not-run'})
    pinned = list(tooling.glob('*.py')) + [RUN / n for n in ['source.en.jsonl', 'preserve.json', 'glossary.en.json', 'special-scenes.json']]
    pinned += list((RUN / 'locales').glob('*/glossary*.json'))
    pinned += [ROOT / 'localization/assets/translation-assets.json', ROOT / 'localization/scope.json']
    pinned += [assets / item['path'] for item in config['sourceInputs']]
    pinned += [Path('/Users/antonkrutov/.codex/instructions') / name for name in ['game-localization-prompt.md', 'game-localization-audit-workflow.md']]
    for path in pinned:
        config['fingerprints'][str(path)] = sha(path)
    write(RUN / 'manifest.json', config)
    status()

def verify(config):
    assert config['concurrency'] == 6 and config['model'] == MODEL
    for path, fingerprint in config['fingerprints'].items():
        if sha(path) != fingerprint:
            raise ValueError('Pinned input changed: ' + path)

def status():
    config = read(RUN / 'manifest.json')
    state = read(RUN / 'execution.json') if (RUN / 'execution.json').exists() else {'status': 'prepared', 'tasks': {}}
    print('This Is the Police — draft translation; six CLI slots')
    print('Queue: ' + state['status'])
    total = 0
    denominator = 0
    for locale in config['locales']:
        progress = read(RUN / 'locales' / locale / 'progress.json')
        # A manifest-last progress file is credited only when its committed outputs match.
        for path, fingerprint in progress.get('artifactHashes', {}).items():
            if sha(path) != fingerprint:
                raise ValueError('Uncommitted/damaged locale output: ' + path)
        done = progress.get('translatedDistinctKeys', 0)
        count = progress.get('totalTranslatableDistinctKeys', 0)
        total += done
        denominator += count
        task = state['tasks'].get(locale, {})
        print(f"{locale:7} {progress.get('translationPercent', 0):6.2f}%  {done:5}/{count or '?'}  {task.get('status', progress['phase'])}")
    print(f'Translation: {total}/{denominator or "?"} ({100*total/denominator if denominator else 0:.2f}%). Editorial/runtime acceptance: pending.')

REVISION = RUN / 'revisions/context-reuse-v22'
VERSION = 'context-reuse-v22'

def prepare_resume():
    """Prepare a replacement execution version without dispatching any inference."""
    from localization_context import packet, committed_targets
    config = read(RUN / 'manifest.json')
    verify(config)
    state = read(RUN / 'execution.json')
    if state['status'] not in ['stopped-by-owner', 'running', 'workers-finished-review-required']:
        raise ValueError('Reconcile the existing execution before preparing a new immutable version')
    if REVISION.exists():
        raise ValueError('Execution version exists; preserve it instead of overwriting')
    prepared = {}
    source_glossary = read(RUN / 'glossary.en.json')
    for locale in config['locales']:
        # Validate the previous commit even if interrupted authored files are present.
        committed_targets(RUN, locale)
        context = packet(RUN, locale)
        layer = read(RUN / 'locales' / locale / 'glossary.json')[locale]
        compact = [dict(entry, target=layer[entry['id']]) for entry in source_glossary]
        prepared[locale] = (context, compact)
    REVISION.mkdir(parents=True)
    for name in ['localization-cli.py', 'localization_context.py']:
        shutil.copy2(ROOT / 'scripts' / name, REVISION / name)
    supplemental = RUN / 'technical-context.json'
    if supplemental.exists():
        shutil.copy2(supplemental, REVISION / 'technical-context.json')
    shutil.copy2(ROOT / 'localization/assets/context/GangInterrogationDatabase.json', REVISION / 'GangInterrogationDatabase.json')
    shutil.copy2(ROOT / 'localization/runtime-requirements.lock', REVISION / 'runtime-requirements.lock')
    for locale, (context, compact) in prepared.items():
        write(REVISION / 'packets' / (locale + '.json'), context)
        write(REVISION / 'glossaries' / (locale + '.json'), compact)
    # Preparing a future immutable runner must not alter a live queue's dispatch control.
    revision = {'schemaVersion': 2, 'preparedAt': now(), 'model': MODEL, 'reasoning': 'medium', 'concurrency': 6,
                'baseManifestSha256': sha(RUN / 'manifest.json'), 'files': {}, 'inferenceStarted': False,
                'rule': 'One fresh session per locale; subsequent turns resume that exact locale session. No inherited parent history.',
                'testingLimit': 'No live inference or measured token saving claimed by preparing this version.'}
    for path in sorted(REVISION.rglob('*')):
        if path.is_file():
            revision['files'][str(path)] = sha(path)
    supplemental = RUN / 'technical-context.json'
    if supplemental.exists():
        for entry in read(supplemental)['supplements']:
            revision['files'][entry['path']] = sha(entry['path'])
            if entry.get('kind') == 'bounded-puzzle-context':
                for evidence, fingerprint in read(entry['path'])['evidence'].items():
                    if sha(evidence) != fingerprint:raise ValueError('Puzzle context evidence changed: '+evidence)
                    revision['files'][evidence] = fingerprint
    write(REVISION / 'revision.json', revision)
    print('Prepared '+VERSION+'. Existing queue control unchanged; no model request made.')

def verify_revision():
    config = read(RUN / 'manifest.json')
    verify(config)
    revision = read(REVISION / 'revision.json')
    if revision['baseManifestSha256'] != sha(RUN / 'manifest.json'):
        raise ValueError('Base manifest changed')
    for path, fingerprint in revision['files'].items():
        if sha(path) != fingerprint:
            raise ValueError('Frozen execution version changed: ' + path)
    if revision['concurrency'] != 6 or revision['model'] != MODEL:
        raise ValueError('Owner execution parameters differ')
    return config

def preflight_runtime():
    """Check local validation prerequisites before spending a model request."""
    if not Path(PYTHON).is_file():
        raise ValueError('Project validation runtime missing: ' + PYTHON)
    check = subprocess.run([PYTHON, '-c', 'import UnityPy, PIL; print("UnityPy="+UnityPy.__version__+" Pillow="+PIL.__version__)'], capture_output=True, text=True)
    if check.returncode:
        raise ValueError('Project validation runtime imports failed: ' + check.stderr[-1500:])
    return {'interpreter': PYTHON, 'imports': check.stdout.strip()}

def validate_launch_overrides(value):
    if not isinstance(value, dict) or set(value) - {'autoCompactTokenLimit'}:
        raise ValueError('Unsupported launch override; model/reasoning/session changes are forbidden')
    limit = value.get('autoCompactTokenLimit', 60000)
    if type(limit) is not int or not 60000 <= limit <= 100000:
        raise ValueError('Compaction override must stay within 60000..100000 tokens')
    return limit

def command_for(attempt, session_id=None, launch_overrides=None):
    limit = validate_launch_overrides(launch_overrides or {})
    command = [CLI, 'exec', '--cd', str(ROOT), '--approve-for-me', '--skip-git-repo-check',
               '-c', 'model_reasoning_effort="medium"',
               '-c', 'model_auto_compact_token_limit='+str(limit)]
    # An exact session ID is mandatory for continuations. Never resume --last in a parallel queue.
    if session_id:
        command += ['resume', session_id]
    command += ['--model', MODEL, '--json', '-o', str(attempt / 'result.txt'), '-']
    return command

def continuation_prompt(locale, context_file, migrating=False, initializing=False):
    return f'''{'Complete the one-time initialization above before beginning the packet. The required sources have NOT yet been read; load them once.' if initializing else 'Continue your OWN '+locale+' assignment and existing session. Do not restart preparation.'}
{'After initialization, retain the rules and complete glossary through compaction.' if initializing else ('Execution repair: earlier instruction to start fresh on every assignment is superseded. Preserve the rules/glossary/context already read in this session.' if migrating else 'Reuse the instructions, complete glossary and prior decisions retained in this session.')}
Display the packet ONCE with: python3 '{REVISION / 'localization-cli.py'}' view --locale {locale} --packet '{context_file}'
The raw authoring packet is {context_file}; read it locally for writing/hashing, without dumping it.
The view contains complete source strings, grouping and all distinct case contracts. Do not also
print sourceRows, raw packet JSON, whole helper code, or full native image-map records. A genuine
fidelity/native read still requires your actual review; one necessary target read is allowed.
Keep the reviewed source in context while authoring. Never echo it again merely to inspect schema.
After compaction reread only unresolved current fields, not completed packets or prior batch wording.
Follow its NEW technicalSupplements when relevant. Investigation resource mapping now binds the
exact original Sprite/Texture/PNG graph for all 62 investigations; inspect only the current INVEST IDs
and their actual frame PNGs, not the full mapping. It includes original CorrectOrder/arrest records.
Artwork is context only and remains unchanged. This linkage is not a semantic or runtime approval.
A NEW bounded-puzzle-context supplement, when present, supplies the missing original source context.
Read only index.routes entries selected by index.localeRoutes['{locale}'] or the current case, once;
resolve relative paths from the index directory. Do not print the full index/evidence list or40-resource
map. Verify hashes locally without dumping content. For current psycho/murder IDs, select exact PNGs
from resource-map.json, batch independent image views, inspect each actual image, and author genuine
wording/contracts yourself. For Lead/INVEST0028/INVEST0036/QUEST5074 read their bounded source findings.
No source/glossary/artwork edits; provisional draft decisions never establish final editorial/runtime acceptance.
Do not reread unchanged manuals, skill files, complete glossaries, the full registry, full decisions,
or all prior batches. After compaction retain their pinned rules/decisions; consult only a concrete
missing/changed section. Ask for bounded additional context when the packet lacks a real dependency.
Reconcile any listed uncommitted batch first against your own previous saved intent; do not count
or overwrite it blindly. Preserve every correct committed translation. Objective fidelity corrections are allowed with exact backups, genuine reviewed full-target amendments, affected hash updates and immediate assembler validation; never preserve a known error solely because committed. All writes remain in your {locale} folder.
Validation runtime repair: the old /private/tmp environment is gone. Use ONLY the project-owned
interpreter and exact assembler command below. Already authored and genuinely reviewed batches may
have been successfully assembled by the coordinator during recovery; trust the new hash-verified
packet/progress rather than an old failure. Do not retranslate or reinitialize them.
Efficiency repair: the previous ordinary selector accidentally emitted one short UI label per packet.
Use ONLY this revision's context command below for every new packet. Translate and genuinely edit
one full coherent packet before assembly; do not split its independent UI labels into singleton batches.
Batch independent reads and image views in ONE functions.exec call (await Promise.all and emit each
image). Inspect every image; never replace inspection with filenames or automatic review claims.
Keep writes/checks together after authoring. Do not print the same full source/target pair again after
an unchanged genuine edit review. Read concrete failed fields once; collect related corrections.
Retain complete glossary, process constraints and unresolved dependencies in compaction summaries;
do not carry previous batch wording, duplicated source dumps or exhaustive historical tool output.
Continue through MULTIPLE coherent packets in this same turn; a completed batch is a checkpoint,
not a reason to end the turn. Finish only for a concrete blocker, full draft, or genuine context limit.
After each edited batch, use the existing hash-bound review schema and frozen assembler, then request
the next bounded packet with: python3 '{REVISION / 'localization-cli.py'}' context --locale {locale} --output '{RUN / 'locales' / locale / 'next-packet.json'}'
This writes the complete machine packet and prints its compact source view ONCE. Do not cat it
again. For image-dependent investigations, use: python3 '{REVISION / 'localization-cli.py'}' bindings --locale {locale} --packet '{RUN / 'locales' / locale / 'next-packet.json'}' --output '{RUN / 'locales' / locale / 'image-bindings.json'}'
It verifies the map and every selected PNG hash locally and writes exact databaseRecord and
image label/png/pngSha256, printing only counts. Read bindings locally to emit every required
actual image, plus the selected databaseRecord for source order/arrest semantics. Do not dump
Sprite/Texture/rect graphs or the full source map. Full raw evidence remains available for a
concrete unresolved binding; never dump it just to discover fields.
The assembler remains: {PYTHON} '{RUN / 'tooling/assemble-locale-draft.py'}' --run '{RUN}' --locale {locale}
Record a concise turn-result.json in your locale directory with status=continue|blocked|draft-complete,
reason, nextAction and contextSha256={sha(context_file)}; name the actual blocker or context limit.
Never invent review coverage.
Ordinary text stays behind the existing special-scene wording gate. Runtime/editorial acceptance is
unchanged. No recursion, external translation services, Git, publication, game launch or deployment.
'''

def bootstrap_prompt(locale, context_file):
    return f'''Original English-to-{locale} This Is the Police draft. Fresh locale session, no inherited
parent conversation. You are the wording author; coordinator does not translate. Six CLI lanes authorized.
Only {RUN / 'locales' / locale} is writable for your assignment. Shared inputs/Russian/other locales,
SiteForMods and Git are read-only. No subagents, external translation APIs/models, game launch,
installation, publication or deployment. Owner explicitly accepted rendering verification after drafts.
Read mandatory instructions ONCE in this session: /Users/antonkrutov/.codex/instructions/sitefor-mods.md,
game-localization-prompt.md and game-localization-audit-workflow.md in that same directory;
/Users/antonkrutov/.codex/skills/vn-game-localize/SKILL.md and its required references. Retain the rules
and pinned hashes through compaction. Do not repeatedly read unchanged instructions between batches.
Read each manual separately, emit only result.output, and set the OUTER functions.exec output
budget high enough for its full content. Do not concatenate manuals or glossaries into a default
10,000-token outer response: truncated startup output forces unnecessary recovery reads. For the
complete compact glossary, use one JSONL representation and an explicit outer output budget.
Load the COMPLETE compact source/target glossary ONCE: {REVISION / 'glossaries' / (locale + '.json')}.
Accepted name choices: {RUN / 'locales' / locale / 'glossary-decisions.json'} (once). No pivot wording.
Scope: exact existing shared English inventory, credits/artwork excluded, exact empties preserved.
Source-role/discovery gaps remain provisional; draft coverage is not editorial/runtime readiness.
Special scenes need actual reviewed target groups/solutions/contracts before ordinary text. The
bounded packet supplies complete selected groups; never print the entire registry or all decisions.
Save batches/NNNN.targets.json as stable-ID/full-target maps without overlaps. For each save a
NNNN.review.json: locale, targetsSha256, reviewedIds (all IDs), unchangedReasons for each nonempty
source-equal target, findings=[], status=translated-edited only after genuine fidelity/native reads.
Protect engine syntax, IDs, control branches, placeholders/tags and narration/speaker colons. Use
actual database/consumer context. Review special-scene decisions with source/target hashes and
adaptation contracts. Do not expand accepted 80-entry glossaries or guess unknown gender.
{continuation_prompt(locale, context_file, initializing=True)}'''

def parse_events(path):
    ids, usages = [], []
    for line in path.read_text().splitlines():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        if event.get('type') == 'thread.started':
            ids.append(event['thread_id'])
        if event.get('type') == 'turn.completed' and event.get('usage'):
            usages.append(event['usage'])
    return ids, usages

def progress_signature(directory):
    """Only new verified keys permit automatic continuation; metadata rewrites do not."""
    return read(directory / 'progress.json').get('translatedDistinctKeys', 0)

def apply_repair_requests(state, locales):
    """Explicit evidence-bound repairs are consumed by the sole coordinator, never external state edits."""
    inbox = RUN / 'repair-requests'
    if not inbox.exists():
        return
    for file in sorted(inbox.glob('*.json')):
        request = read(file)
        locale = request['locale']
        if locale not in locales:
            raise ValueError('Repair request names an unconfigured locale')
        task = state['tasks'][locale]
        if task['status'] != 'needs-attention':
            continue
        if request['sessionId'] != task.get('sessionId') or request['failedAttempt'] != task.get('activeAttempt'):
            raise ValueError('Stale repair request; existing request outcome must be reconciled')
        if not request.get('reason') or not request.get('evidence'):
            raise ValueError('Repair requires a material new input and reason')
        for path, fingerprint in request['evidence'].items():
            if sha(path) != fingerprint:
                raise ValueError('Repair evidence changed')
        if 'launchOverrides' in request:
            validate_launch_overrides(request['launchOverrides'])
            task['launchOverrides'] = request['launchOverrides']
        task.update(status='queued', repairReason=request['reason'], repairPending=True)
        consumed = RUN / 'consumed-repairs'
        consumed.mkdir(exist_ok=True)
        destination = consumed / file.name
        if destination.exists():
            raise ValueError('Repair receipt already exists')
        file.replace(destination)

def resolve_checkpoint_repairs(state):
    """Only the coordinator releases a repair hold after new verified authored work."""
    from localization_context import committed_targets
    changed = []
    for locale, task in state['tasks'].items():
        checkpoint = task.get('repairCheckpoint')
        if not checkpoint or not task.get('repairPending') or task['status'] != 'running':
            continue
        if checkpoint['sessionId'] != task.get('sessionId'):
            raise ValueError('Repair checkpoint session changed: ' + locale)
        directory = RUN / 'locales' / locale
        progress_file = directory / 'progress.json'
        try:
            before = sha(progress_file)
            progress = read(progress_file)
            if progress.get('translatedDistinctKeys', 0) <= checkpoint['baselineKeys']:
                continue
            launch = read(Path(task['activeAttempt']) / 'launch.json')
            if launch.get('sessionId') != checkpoint['sessionId'] or launch.get('mode') != 'resume':
                raise RuntimeError('Repair launch/session mismatch')
            verified, _ = committed_targets(RUN, locale)
            if sha(progress_file) != before:
                continue  # Author is committing another generation; wait for its manifest.
        except (ValueError, FileNotFoundError):
            continue  # Never release against an incomplete/unverified generation.
        task.update(repairPending=False, repairCheckpointResolved={
            'verifiedAt': now(), 'sessionId': checkpoint['sessionId'],
            'baselineKeys': checkpoint['baselineKeys'],
            'translatedKeys': verified['translatedDistinctKeys'], 'progressSha256': before,
            'scope': 'New hash-verified draft commit; not independent editorial/runtime acceptance'})
        changed.append(locale)
    return changed

def select_locale(locales, tasks, claimed, allow_fresh=True):
    available = [code for code in locales if code not in claimed and tasks[code]['status'] in ['queued', 'dispatch-held']]
    # Adopt live requests before dispatch decisions, including during a hold.
    adopted = next((code for code in available if tasks[code].get('adoptFrom')), None)
    if adopted:
        return adopted
    # A blocker never opens a fresh-language slot. Already-started locales may continue.
    if not allow_fresh or any(task['status'] == 'needs-attention' or task.get('repairPending') for task in tasks.values()):
        available = [code for code in available if tasks[code].get('sessionId') or tasks[code].get('attempts')]
    return min(available, key=lambda code: tasks[code].get('repairPriority', 100)) if available else None

def session_usage(session_id):
    """One exact session's latest cumulative telemetry; never sum snapshots or read other chats."""
    if not session_id:
        return {key: 0 for key in ['input_tokens', 'cached_input_tokens', 'output_tokens', 'reasoning_output_tokens']}
    import uuid
    uuid.UUID(session_id)
    files = list((Path.home() / '.codex/sessions').glob('*/*/*/*' + session_id + '.jsonl'))
    if len(files) != 1:
        return None
    latest = None
    for line in files[0].open():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        if event.get('type') == 'event_msg' and event.get('payload', {}).get('type') == 'token_count':
            info = event['payload'].get('info') or {}
            if info.get('total_token_usage'):
                latest = info['total_token_usage']
    return latest

def usage_delta(before, after):
    keys = ['input_tokens', 'cached_input_tokens', 'output_tokens', 'reasoning_output_tokens']
    if before is None or after is None or any(key not in before or key not in after or after[key] < before[key] for key in keys):
        return None
    delta = {key: after[key] - before[key] for key in keys}
    delta['total_tokens'] = delta['input_tokens'] + delta['output_tokens']
    return delta

def resume_queue():
    config = verify_revision()
    with (RUN / 'execution.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        _resume_queue_locked(config)

def process_command(pid):
    result = subprocess.run(['ps', '-p', str(pid), '-o', 'command='], capture_output=True, text=True)
    if result.returncode not in [0, 1]:
        raise ValueError('Cannot reconcile task-owned process identity')
    return result.stdout.strip()

def reconcile_owned_processes(pids):
    """Restricted process inventory may prove absence, never assume a live identity."""
    try:
        result = subprocess.run(['ps', '-axo', 'pid=,ppid=,command='], capture_output=True, text=True)
    except PermissionError:
        result = None
    if result is not None and result.returncode == 0:
        return {int(parts[0]): parts[2] for line in result.stdout.splitlines()
                if len(parts := line.strip().split(None, 2)) == 3}
    for pid in pids:
        try:
            os.kill(pid, 0)
        except ProcessLookupError:
            continue
        except PermissionError as error:
            raise ValueError('Cannot establish absence of task-owned PID: ' + str(pid)) from error
        raise ValueError('Task-owned PID still exists; full identity reconciliation required: ' + str(pid))
    return {}

def _resume_queue_locked(config):
    from localization_context import packet
    state = read(RUN / 'execution.json')
    if state['status'] not in ['stopped-by-owner', 'workers-finished-review-required', 'handoff-ready']:
        raise ValueError('Existing active/unknown execution must be reconciled, never duplicated')
    handoff = read(RUN / 'coordinator-handoff.json') if state['status'] == 'handoff-ready' else None
    if not handoff and read(RUN / 'stop-process-snapshot.json')['status'] != 'stopped':
        raise ValueError('Missing verified stop receipt')
    # OS-process reconciliation is required even if the observer/JSON says stopped.
    owned_pids = set(map(int, read(RUN / 'stop-process-snapshot.json')['processes']))
    if handoff:
        owned_pids.add(handoff['oldCoordinatorPid'])
        owned_pids.update(worker['pid'] for worker in handoff['workers'].values())
    live = reconcile_owned_processes(owned_pids)
    for pid, old in read(RUN / 'stop-process-snapshot.json')['processes'].items():
        if live.get(int(pid)) == old['command']:
            raise ValueError('Previously stopped process identity still live: ' + pid)
    if handoff:
        if live.get(handoff['oldCoordinatorPid']) == handoff['oldCoordinatorCommand']:
            raise ValueError('Old coordinator still owns the execution')
        for locale, adopted in handoff['workers'].items():
            # Finished-during-handoff workers are reconciled from terminal events below.
            command = live.get(adopted['pid'])
            if command is not None and command != adopted['command']:
                raise ValueError('Adopted process identity changed: ' + locale)
            state['tasks'][locale]['adoptFrom'] = adopted
            state['tasks'][locale]['status'] = 'queued'
    state.update(status='running', pid=os.getpid(), executionVersion=VERSION, resumedAt=now())
    for task in state['tasks'].values():
        if task['status'] in ['stopped-by-owner', 'dispatch-held', 'queued']:
            task['status'] = 'queued'
    write(RUN / 'execution.json', state)
    if not (RUN / 'control.json').exists():
        write(RUN / 'control.json', {'dispatchEnabled': True, 'reason': 'Initial owner-authorized execution', 'updatedAt': now()})
    mutex = threading.Lock()
    def update(locale=None, **values):
        with mutex:
            (state['tasks'][locale] if locale else state).update(values)
            write(RUN / 'execution.json', state)
    def work(locale):
        directory = RUN / 'locales' / locale
        task = state['tasks'][locale]
        if task['status'] != 'queued':
            return
        if not read(RUN / 'control.json')['dispatchEnabled'] and not task.get('adoptFrom'):
            return  # Preserve unstarted queue entries during a checkpoint hold.
        try:
            while read(RUN / 'control.json')['dispatchEnabled'] or task.get('adoptFrom'):
                verify_revision()
                adopted = task.pop('adoptFrom', None)
                before = read(Path(adopted['attempt']) / 'context.json')['progress']['translatedDistinctKeys'] if adopted else progress_signature(directory)
                numbers = [int(p.name) for p in (directory / 'attempts').glob('*') if p.is_dir() and p.name.isdigit()]
                number = int(Path(adopted['attempt']).name) if adopted else max(numbers, default=0) + 1
                attempt = directory / 'attempts' / f'{number:04}'
                if not adopted:
                    runtime_health = preflight_runtime()
                    attempt.mkdir(parents=True, exist_ok=False)
                    write(attempt / 'context.json', packet(RUN, locale))
                session_id = task.get('sessionId')
                baseline = read(attempt / 'launch.json')['sessionUsageBefore'] if adopted else session_usage(session_id)
                if adopted:
                    update(locale, status='running', workerPid=adopted['pid'], adoptedWorker=True, activeAttempt=str(attempt))
                    while True:
                        command = process_command(adopted['pid'])
                        if not command or '<defunct>' in command:
                            break
                        if command != adopted['command']:
                            raise ValueError('Adopted worker identity changed; no duplicate request submitted')
                        import time
                        time.sleep(2)
                    returncode = None  # Not this coordinator's child: never fabricate an exit code.
                else:
                    initializing = not session_id or task.get('requiresInitialization', False)
                    text = bootstrap_prompt(locale, attempt / 'context.json') if initializing else continuation_prompt(locale, attempt / 'context.json', task.get('executionVersion') != VERSION)
                    if task.get('repairReason'):
                        if len(task['repairReason']) > 3000:raise ValueError('Oversized repair delta')
                        text += '\nNew verified repair delta for this exact locale session: '+task['repairReason']+'\n'
                    (attempt / 'prompt.txt').write_text(text)
                    overrides = task.get('launchOverrides', {})
                    command = command_for(attempt, session_id, overrides)
                    write(attempt / 'launch.json', {'command': command, 'sessionId': session_id, 'mode': 'initialize' if session_id and initializing else ('resume' if session_id else 'fresh'), 'model': MODEL, 'reasoning': 'medium', 'launchOverrides': overrides, 'sessionUsageBefore': baseline, 'runtimePreflight': runtime_health, 'technicalContextSha256': sha(RUN / 'technical-context.json') if (RUN / 'technical-context.json').exists() else None})
                    update(locale, status='starting', attempt=number, activeAttempt=str(attempt), executionVersion=VERSION, adoptedWorker=False, requiresInitialization=False)
                    with (attempt / 'events.jsonl').open('xb') as out, (attempt / 'stderr.log').open('xb') as err:
                        process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=out, stderr=err, cwd=ROOT)
                        update(locale, status='running', workerPid=process.pid)
                        process.communicate(text.encode())
                    returncode = process.returncode
                ids, usages = parse_events(attempt / 'events.jsonl')
                if len(ids) != 1 or (session_id and ids[0] != session_id):
                    raise ValueError('Missing/wrong locale session identity; no fresh fallback')
                measured_after = session_usage(ids[0])
                success = returncode == 0 or (adopted and usages and (attempt / 'result.txt').exists())
                record = {'attempt': number, 'threadId': ids[0], 'status': 'completed' if success else 'failed',
                          'exitCode': returncode, 'adoptedWorker': bool(adopted), 'usage': usage_delta(baseline, measured_after),
                          'sessionUsageBefore': baseline, 'sessionUsageAfter': measured_after,
                          'rawTurnCompletedUsage': usages, 'usagePolicy': 'Only nonoverlapping session cumulative deltas are counted; raw event records are not added again.',
                          'events': str(attempt / 'events.jsonl'), 'finishedAt': now()}
                with mutex:
                    task['attempts'].append(record)
                update(locale, sessionId=ids[0], workerPid=None)
                if not success:
                    raise ValueError('CLI failed; preserve partial state; no automatic retry/new session')
                result_file = directory / 'turn-result.json'
                result = read(result_file) if result_file.exists() else {}
                if result.get('status') == 'blocked':
                    # An intentionally unreviewed partial draft is not an assembly defect.
                    # Verify the previous commit without trying to publish partial authored files.
                    from localization_context import committed_targets
                    committed_targets(RUN, locale)
                    raise ValueError('Worker blocker: ' + str(result.get('reason')))
                check = subprocess.run([PYTHON, str(RUN / 'tooling/assemble-locale-draft.py'), '--run', str(RUN), '--locale', locale], capture_output=True, text=True)
                (attempt / 'assembly.log').write_text(check.stdout + check.stderr)
                if check.returncode:
                    raise ValueError('Assembly failed; preserve partial authored files for reconciliation')
                checkpoint_usage(locale)
                after = read(directory / 'progress.json')
                if after['translatedDistinctKeys'] == after['totalTranslatableDistinctKeys']:
                    update(locale, status='draft-finished-awaiting-editorial', repairPending=False, finishedAt=now())
                    return
                result_file = directory / 'turn-result.json'
                result = read(result_file) if result_file.exists() else {}
                if result.get('status') == 'blocked':
                    supplement = RUN / 'technical-context.json'
                    launch = read(attempt / 'launch.json')
                    reason = str(result.get('reason', ''))
                    if (supplement.exists() and launch.get('technicalContextSha256') != sha(supplement)
                            and 'investigation' in reason.lower() and any(word in reason.lower() for word in ['mapping', 'frame', 'resource'])):
                        update(locale, status='queued', repairReason='New exact investigation resource-map supplement resolves a previously unavailable input')
                        continue
                    if (task.get('executionVersion') != VERSION and 'frozen' in reason.lower()
                            and any(word in reason.lower() for word in ['dependency', 'technical-context', 'revision'])):
                        update(locale, status='queued', repairReason='Old helper rejected its changed dependency; resume the same session with the new immutable helper and supplement snapshot')
                        continue
                    raise ValueError('Worker blocker: ' + str(result.get('reason')))
                if progress_signature(directory) <= before:
                    raise ValueError('No new verified translations; metadata-only changes do not trigger another turn')
                if result.get('status') != 'continue' or not result.get('reason') or result.get('contextSha256') != sha(attempt / 'context.json'):
                    raise ValueError('Missing explicit continuation/context-limit checkpoint; no blind loop')
                update(locale, status='queued', repairPending=False, continuationReason=result['reason'])
            update(locale, status='dispatch-held', workerPid=None)
        except Exception as error:
            update(locale, status='needs-attention', workerPid=None, error=str(error), finishedAt=now())
    # Slots remain available during a checkpoint hold; do not consume/skip queued locales.
    claimed = set()
    def lane():
        import time
        while True:
            if not read(RUN / 'control.json')['dispatchEnabled'] and not any(t.get('adoptFrom') for t in state['tasks'].values()):
                time.sleep(1)
                continue
            with mutex:
                apply_repair_requests(state, config['locales'])
                if resolve_checkpoint_repairs(state):
                    write(RUN / 'execution.json', state)
                locale = select_locale(config['locales'], state['tasks'], claimed) if read(RUN / 'control.json').get('allowNewLocales', True) else select_locale(config['locales'], state['tasks'], claimed, allow_fresh=False)
                if locale is None:
                    waiting = any(t['status'] in ['queued', 'dispatch-held'] for t in state['tasks'].values())
                    if not waiting:
                        return
                else:
                    claimed.add(locale)
                    state['tasks'][locale]['status'] = 'queued'
            if locale is None:
                # A pending repair temporarily bars fresh work; retain this slot for later.
                time.sleep(1)
                continue
            try:
                work(locale)
            finally:
                with mutex:
                    claimed.remove(locale)
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        list(pool.map(lambda _: lane(), range(6)))
    write(RUN / 'control.json', {'dispatchEnabled': False, 'reason': 'Coordinator finished', 'updatedAt': now()})
    update(status='workers-finished-review-required', pid=None, finishedAt=now())

def checkpoint_usage(locale):
    """Sample usage at a committed packet boundary, never at an arbitrary live poll."""
    directory = RUN / 'locales' / locale
    state = read(RUN / 'execution.json')
    task = state['tasks'][locale]
    session = task.get('sessionId')
    # A fresh request has a thread ID before the coordinator can ledger its end.
    if not session and task.get('activeAttempt'):
        events = Path(task['activeAttempt']) / 'events.jsonl'
        if events.exists():
            with events.open() as stream:
                for line in stream:
                    if not line.endswith('\n'):break
                    event = json.loads(line)
                    if event.get('type') == 'thread.started':
                        session = event['thread_id'];break
    usage = session_usage(session) if session else None
    if not usage:return
    from localization_context import committed_targets
    progress, _ = committed_targets(RUN, locale)
    records = []
    sources = {r['id']: r['source'] for r in map(json.loads, (RUN / 'source.en.jsonl').read_text().splitlines())}
    categories = {}
    for case in read(RUN / 'special-scenes.json')['cases']:
        for row in case.get('sourceOccurrences', []):
            categories.setdefault(row['id'], set()).add('special/' + case['category'])
    words = 0
    for batch in progress.get('batches', []):
        values = read(batch['path'])
        words += sum(len(sources[key].split()) for key in values)
        groups = set().union(*(categories.get(key, {'ordinary'}) for key in values))
        records.append(next(iter(groups)) if len(groups) == 1 else 'mixed')
    destination = directory / ('usage-boundaries-' + VERSION + '.jsonl')
    point = dict(at=now(), sessionId=session, words=words, batches=len(records),
                 usage=usage, cohort=records[-1] if records else 'empty',
                 progressSha256=sha(directory / 'progress.json'), executionVersion=VERSION)
    previous = None
    if destination.exists():
        lines = destination.read_text().splitlines()
        if lines:previous = json.loads(lines[-1])
    if previous and previous['progressSha256'] == point['progressSha256']:
        return  # A repeated view/request is not another progress or cost sample.
    with destination.open('a') as stream:
        stream.write(json.dumps(point, separators=(',', ':')) + '\n')

def context(locale, case_limit=16, output=None):
    from localization_context import packet, packet_view
    verify_revision()
    value = packet(RUN, locale, case_limit)
    if output:
        output = Path(output).resolve()
        if not output.is_relative_to((RUN / 'locales' / locale).resolve()):
            raise ValueError('Packet output must belong to this locale')
        write(output, value)
        checkpoint_usage(locale)
        print(packet_view(value))
    else:
        # Preserve the machine interface for existing tooling and frozen requests.
        print(json.dumps(value, ensure_ascii=False, separators=(',', ':')))

def view(locale, path):
    from localization_context import packet_view
    verify_revision()
    path = Path(path).resolve()
    if not path.is_relative_to((RUN / 'locales' / locale).resolve()):
        raise ValueError('View must belong to this locale')
    value = read(path)
    if value['locale'] != locale or value['sourceSha256'] != sha(RUN / 'source.en.jsonl'):
        raise ValueError('Wrong locale/source packet')
    checkpoint_usage(locale)
    print(packet_view(value))

def bindings(locale, path, output):
    from localization_context import investigation_bindings
    verify_revision()
    for destination in [path, output]:
        if not Path(destination).resolve().is_relative_to((RUN / 'locales' / locale).resolve()):
            raise ValueError('Bindings paths must belong to this locale')
    value = read(path)
    if value['locale'] != locale:raise ValueError('Wrong bindings locale')
    result = investigation_bindings(value)
    write(output, result)
    print(json.dumps(dict(file=str(output), investigations=len(result), images=sum(len(x['images']) for x in result.values()))))

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('command', choices=['prepare', 'status', 'prepare-resume', 'resume', 'context', 'view', 'bindings'])
    parser.add_argument('--locale')
    parser.add_argument('--case-limit', type=int, default=16)
    parser.add_argument('--output', type=Path)
    parser.add_argument('--packet', type=Path)
    args = parser.parse_args()
    if args.command == 'context':
        if not args.locale:
            parser.error('context requires --locale')
        context(args.locale, args.case_limit, args.output)
    elif args.command == 'view':
        if not args.locale or not args.packet:parser.error('view requires --locale and --packet')
        view(args.locale, args.packet)
    elif args.command == 'bindings':
        if not args.locale or not args.packet or not args.output:parser.error('bindings requires --locale, --packet and --output')
        bindings(args.locale,args.packet,args.output)
    else:
        {'prepare': prepare, 'status': status, 'prepare-resume': prepare_resume, 'resume': resume_queue}[args.command]()

if __name__ == '__main__':
    main()
