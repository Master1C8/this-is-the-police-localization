#!/usr/bin/env python3
"""Local, inference-free supervision of the existing six-lane localization queue."""
import argparse
import ast
import datetime
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shlex
import subprocess
import time

RUN = Path('/Users/antonkrutov/Desktop/This is police/localization/multilingual')
POLICY = {'pollSeconds': 30, 'windowSourceWords': 3000, 'minimumBatches': 3,
          'sustainedWindows': 3, 'totalTokenGrowthFactor': 1.5,
          'uncachedInputGrowthFactor': 1.35,
          'action': 'Disable further dispatch at a turn boundary; preserve current work. No model calls, process kills or automatic restart.'}
DOCS = re.compile(r'(?:sitefor-mods|game-localization-prompt|game-localization-audit-workflow|SKILL|COMMON|WORKFLOW|CHECKPOINT|SPECIAL-SCENES|CHARACTERS|GLOSSARY-WORKFLOW|GLOSSARY-REVIEW)\.md')
GLOSSARIES = re.compile(r'(?:glossary(?:\.en)?|glossary-decisions)\.json|glossaries/[a-zA-Z-]+\.json')

def now():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()

def read(path):
    return json.loads(Path(path).read_text())

def write(path, value):
    path = Path(path)
    temporary = path.with_suffix(path.suffix + '.tmp')
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')
    temporary.replace(path)

def full_read(command):
    # Hashing a file locally does not load its text into model context.
    return bool(shell_cat(command) or re.search(r'\.read_text\(|\bopen\(', command)) and not (
        'hashlib' in command and 'print(' not in command and not shell_cat(command))

def shell_cat(command):
    """Recognize the shell command, excluding prose, quoted Python and here-doc bodies."""
    try:
        outer = shlex.split(command)
    except ValueError:
        return False
    body = command
    if outer and Path(outer[0]).name in ['sh', 'bash', 'zsh']:
        for index, part in enumerate(outer[:-1]):
            if part in ['-c', '-lc']:
                body = outer[index + 1]
                break
    delimiter = None
    for line in body.splitlines():
        if delimiter:
            if line.strip() == delimiter:
                delimiter = None
            continue
        match = re.search(r'<<-?\s*[\'"]?([A-Za-z_][A-Za-z_0-9]*)', line)
        if match:
            delimiter = match.group(1)
            line = line[:match.start()]
        try:
            lexer = shlex.shlex(line, posix=True, punctuation_chars=';&|<>')
            lexer.whitespace_split = True
            tokens = list(lexer)
        except ValueError:
            continue
        command_position = True
        for index, token in enumerate(tokens):
            if token and all(char in ';&|' for char in token):
                command_position = True
            else:
                if command_position and Path(token).name == 'cat':
                    rest = tokens[index + 1:]
                    end = next((i for i, value in enumerate(rest) if value and all(c in ';&|' for c in value)), len(rest))
                    # cat > helper.py <<EOF writes authored bytes; it does not read context.
                    if not any('>' in value for value in rest[:end]):
                        return True
                command_position = False
    return False

def string_values(value, semantic=False):
    result=set()
    if isinstance(value,dict):
        if semantic and isinstance(value.get('term'),str) and isinstance(value.get('meaning'),str):
            result.update([value['term'],value['meaning']])
        for key,item in value.items():
            if not semantic or key not in ['term','meaning']:
                result.update(string_values(item,semantic))
    elif isinstance(value,list):
        for item in value:result.update(string_values(item,semantic))
    elif isinstance(value,str) and not semantic and value:
        result.add(value)
    return result

def dump_coverage(path, output):
    path=Path(path)
    if not path.exists():return 0.0
    text=path.read_text()
    if text in output:return 1.0
    quoted=set()
    for token in re.findall(r'"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'',output):
        try:
            value=ast.literal_eval(token)
            if isinstance(value,str):quoted.add(value)
        except (ValueError,SyntaxError):pass
    if text in quoted:return 1.0
    if path.suffix!='.json':return 0.0
    data=json.loads(text);values=string_values(data,semantic=True) or string_values(data)
    values.discard('')
    return sum(value in quoted or value in output for value in values)/len(values) if values else 0.0

def reference_paths(run, directory, names):
    result={}
    home=Path('/Users/antonkrutov/.codex')
    for name in names:
        if name.endswith('.json'):
            matches=sorted((run/'revisions').glob('*/'+name)) if name.startswith('glossaries/') else [directory/name,run/name]
        else:
            matches=[home/'instructions'/name, home/'skills/vn-game-localize/references'/name]
            if name=='SKILL.md':matches=[home/'skills/vn-game-localize/SKILL.md']
        existing=[path for path in matches if path.exists()]
        if existing:result[name]=existing[-1]
    return result

def rereads(command, mode, initial_seen, output_size=0, output_text=None, references=None, registry_path=None):
    names = DOCS.findall(command) + GLOSSARIES.findall(command)
    violations = []
    if names and (full_read(command) or output_text is not None) and (shell_cat(command) or output_size > 5000):
        for name in set(names):
            # Loading/filtering locally is not full context exposure. Require proof from output.
            if output_text is not None and dump_coverage((references or {}).get(name,Path('/nonexistent-context-reference')),output_text)<.95:
                continue
            if mode == 'resume' or name in initial_seen:
                violations.append('Repeated full instruction/glossary read: ' + name)
            initial_seen.add(name)
    if ('special-scenes.json' in command and (shell_cat(command) or output_size > 100000)
            and (output_text is None or (registry_path and dump_coverage(registry_path,output_text)>=.95))):
        violations.append('Full special-scene registry output')
    return violations

def batch_cohort(keys, categories):
    groups = set()
    for key in keys:
        groups.update(categories.get(key, {'ordinary'}))
    if len(groups) == 1:
        return next(iter(groups))
    return 'mixed'

def cost_window(previous, current, reference=None):
    """Nonoverlapping windows; cache/reasoning are subsets and never added twice."""
    if previous.get('cohort') != current.get('cohort'):
        return None
    words = current['words'] - previous['words']
    batches = current['batches'] - previous['batches']
    if words < POLICY['windowSourceWords'] or batches < POLICY['minimumBatches']:
        return None
    keys = ['input_tokens', 'cached_input_tokens', 'output_tokens']
    delta = {key: current['usage'][key] - previous['usage'][key] for key in keys}
    if any(value < 0 for value in delta.values()) or delta['cached_input_tokens'] > delta['input_tokens']:
        raise ValueError('Non-monotonic or inconsistent session telemetry')
    total = (delta['input_tokens'] + delta['output_tokens']) / words * 1000
    uncached = (delta['input_tokens'] - delta['cached_input_tokens']) / words * 1000
    result = {'sourceWords': words, 'batches': batches, 'usage': delta,
              'tokensPer1000SourceWords': total, 'uncachedInputPer1000SourceWords': uncached,
              'aboveReference': False}
    if reference:
        result['aboveReference'] = (total > reference['tokensPer1000SourceWords'] * POLICY['totalTokenGrowthFactor']
                                   or uncached > reference['uncachedInputPer1000SourceWords'] * POLICY['uncachedInputGrowthFactor'])
    return result

def latest_usage(session_id, sessions):
    if session_id not in sessions:
        hits = list((Path.home() / '.codex/sessions').glob('*/*/*/*' + session_id + '.jsonl'))
        sessions[session_id] = hits[0] if len(hits) == 1 else None
    path = sessions[session_id]
    if path is None:
        return None
    result = None
    with path.open('rb') as stream:
        length = stream.seek(0, 2)
        stream.seek(max(0, length - 524288))
        for line in stream:
            try:
                event = json.loads(line)
            except ValueError:
                continue
            if event.get('type') == 'event_msg' and event.get('payload', {}).get('type') == 'token_count':
                info = event['payload'].get('info') or {}
                if info.get('total_token_usage'):
                    result = info['total_token_usage']
    return result

def truncated_startup_documents(session_id):
    """Identify unread startup material from actual model-visible truncation receipts."""
    files = list((Path.home() / '.codex/sessions').glob('*/*/*/*' + session_id + '.jsonl'))
    if len(files) != 1:
        return set()
    calls, recoverable = {}, set()
    for line in files[0].open():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        payload = event.get('payload', {})
        if event.get('type') != 'response_item':
            continue
        if payload.get('type') == 'custom_tool_call':
            text = payload.get('input', '')
            calls[payload.get('call_id')] = set(DOCS.findall(text) + GLOSSARIES.findall(text))
        elif payload.get('type') == 'custom_tool_call_output' and payload.get('call_id') in calls:
            output = payload.get('output', '')
            visible = output if isinstance(output, str) else '\n'.join(item.get('text', '') for item in output if isinstance(item, dict))
            if 'truncated output' in visible or 'tokens truncated' in visible:
                recoverable.update(calls[payload['call_id']])
    return recoverable

def classify_recoveries(violations, mode, recoverable, already_recovered):
    genuine, recovered = [], []
    for violation in violations:
        name = violation.split(': ', 1)[-1]
        if mode == 'fresh' and name in recoverable and name not in already_recovered:
            already_recovered.add(name)
            recovered.append(name)
        else:
            genuine.append(violation)
    return genuine, recovered

def checkpoint_hold(run, reasons):
    """A hold is not an owner Stop or server lifecycle action; no active process is killed."""
    control = read(run / 'control.json')
    if control.get('dispatchEnabled'):
        write(run / 'control.json', {'dispatchEnabled': False, 'reason': 'Supervisor guard: ' + '; '.join(reasons), 'updatedAt': now()})
    receipt = run / 'monitor-hold.json'
    if not receipt.exists():
        write(receipt, {'heldAt': now(), 'reasons': reasons, 'currentTurnPolicy': 'Let active turns checkpoint naturally; do not kill or restart.',
                        'stateLabels': 'A legacy worker may report stopped-by-owner for any disabled dispatch. This receipt records the actual supervisor cause.'})

def live_slots(run, state):
    active = [task for task in state['tasks'].values() if task['status'] in ['running', 'starting']]
    pids = [state.get('pid')] + [task.get('workerPid') for task in active]
    pids = [pid for pid in pids if isinstance(pid, int)]
    if not pids:
        return False, 0
    result = subprocess.run(['ps', '-p', ','.join(map(str, pids)), '-o', 'pid=,ppid=,command='], capture_output=True, text=True)
    if result.returncode not in [0, 1]:
        raise RuntimeError('Cannot verify worker process inventory: ' + result.stderr.strip())
    processes = {}
    for line in result.stdout.splitlines():
        parts = line.strip().split(None, 2)
        if len(parts) == 3:
            processes[int(parts[0])] = (int(parts[1]), parts[2])
    coordinator = processes.get(state.get('pid'))
    coordinator_live = bool(coordinator and str(run) in coordinator[1] and 'localization-cli.py resume' in coordinator[1])
    verified = 0
    for task in active:
        process = processes.get(task.get('workerPid'))
        expected = str(Path(task['activeAttempt']) / 'result.txt') if task.get('activeAttempt') else None
        owned = bool(process and process[0] == state.get('pid'))
        if process and task.get('adoptedWorker') and (run / 'coordinator-handoff.json').exists():
            adopted = read(run / 'coordinator-handoff.json')['workers'].values()
            owned = any(record['pid'] == task.get('workerPid') and record['command'] == process[1] for record in adopted)
        if process and owned and expected and expected in process[1] and 'codex exec ' in process[1]:
            verified += 1
    return coordinator_live, verified

def expected_slots(tasks, allow_fresh=True):
    blocked = not allow_fresh or any(t['status'] == 'needs-attention' or t.get('repairPending') for t in tasks.values())
    active = sum(t['status'] in ['running', 'starting'] for t in tasks.values())
    eligible = sum(t['status'] == 'queued' and (not blocked or bool(t.get('sessionId') or t.get('attempts'))) for t in tasks.values())
    return min(6, active + eligible)

def consume_boundary(item, point):
    """Only committed work and usage sampled at its next packet boundary are comparable."""
    cohort = point['cohort']
    if item['previous'] is None or item['previous'].get('cohort') != cohort:
        item['cohortTransitions'].append({'at': point['at'], 'from': item['previous'].get('cohort') if item['previous'] else None, 'to': cohort})
        item['previous'] = point
        item['reference'] = item['referencesByCohort'].get(cohort)
        item['consecutiveHighWindows'] = 0
        return None
    window = cost_window(item['previous'], point, item['reference'])
    if window:
        window.update(at=point['at'], cohort=cohort)
        item['windows'].append(window)
        item['previous'] = point
        if item['reference'] is None:
            item['reference'] = window
            item['referencesByCohort'][cohort] = window
        item['consecutiveHighWindows'] = item['consecutiveHighWindows'] + 1 if window['aboveReference'] else 0
        if item['consecutiveHighWindows'] == POLICY['sustainedWindows']:
            return {'at': point['at'], 'reason': 'Sustained normalized token growth over three nonoverlapping windows', 'window': window, 'reference': item['reference']}
    return None

def supervise(run=RUN, once=False):
    with (run / 'monitor.lock').open('a+') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        initial = read(run / 'manifest.json')
        sources = {row['id']: row['source'] for row in map(json.loads, (run / 'source.en.jsonl').read_text().splitlines())}
        cache, sessions, offsets, seen, locale_state = {}, {}, {}, {}, {}
        categories = {}
        for case in read(run / 'special-scenes.json')['cases']:
            for row in case.get('sourceOccurrences', []):
                categories.setdefault(row['id'], set()).add('special/' + case['category'])
        alerts = []
        deficit_polls = 0
        report = {'startedAt': now(), 'pid': os.getpid(), 'policy': POLICY, 'locales': {}, 'alerts': alerts,
                  'measurementLimits': 'Cost decisions use committed packet-boundary samples from the current execution revision only, not live usage divided by lagging committed words. Cohorts retain separate baselines; transitions reset windows. Live measuredUsage is diagnostic only and includes unfinished work. Short cohorts may have no eligible cost window. Numeric guard thresholds unchanged. Historical usage remains in the attempt ledger.',
                  'coordinatorUsage': 'This supervisor uses no model/API requests. Parent orchestration tokens remain mixed/unknown; reporting tail/platform overhead unmeasured.'}
        # Calibrate each actual cohort independently; old unlabelled warm references are not comparable.
        while True:
            state = read(run / 'execution.json')
            for locale in initial['locales']:
                directory = run / 'locales' / locale
                task = state['tasks'][locale]
                item = locale_state.setdefault(locale, {'sessionId': None, 'reference': None, 'previous': None, 'consecutiveHighWindows': 0, 'windows': [], 'fullReadViolations': 0, 'truncatedStartupRecoveries': [], 'referencesByCohort': {}, 'cohortTransitions': []})
                launches = sorted(path for path in (directory / 'attempts').glob('*/launch.json') if path.parent.name.isdigit())
                for launch_file in launches:
                    launch = read(launch_file)
                    event_file = launch_file.with_name('events.jsonl')
                    if not event_file.exists():
                        continue
                    position = offsets.get(str(event_file), 0)
                    with event_file.open() as events:
                        events.seek(position)
                        while True:
                            start = events.tell();line = events.readline()
                            if not line or not line.endswith('\n'):
                                events.seek(start);break
                            try:
                                event = json.loads(line)
                            except ValueError:
                                continue
                            if event.get('type') == 'thread.started':
                                session = event['thread_id']
                                if (launch.get('sessionId') and session != launch['sessionId']) or (item['sessionId'] and session != item['sessionId']):
                                    alerts.append({'locale': locale, 'at': now(), 'reason': 'Locale session identity changed', 'eventFile': str(event_file)})
                                item['sessionId'] = session
                            event_item = event.get('item', {})
                            if event.get('type') == 'item.completed' and event_item.get('type') == 'command_execution':
                                command = event_item.get('command', '')
                                mode = 'fresh' if launch['mode'] == 'initialize' else launch['mode']
                                output=event_item.get('aggregated_output','')
                                names=DOCS.findall(command)+GLOSSARIES.findall(command)
                                violations = rereads(command, mode, seen.setdefault(str(event_file), set()), len(output),output,reference_paths(run,directory,names),run/'special-scenes.json')
                                if violations and mode == 'fresh' and item['sessionId']:
                                    recovered_set = set(item['truncatedStartupRecoveries'])
                                    violations, _ = classify_recoveries(violations, mode, truncated_startup_documents(item['sessionId']), recovered_set)
                                    item['truncatedStartupRecoveries'] = sorted(recovered_set)
                                for violation in violations:
                                    item['fullReadViolations'] += 1
                                    alerts.append({'locale': locale, 'at': now(), 'reason': violation, 'eventFile': str(event_file), 'command': command[:2000]})
                        offsets[str(event_file)] = events.tell()
                progress = read(directory / 'progress.json')
                words = 0
                cohort = 'empty'
                for batch in progress.get('batches', []):
                    identity = (batch['path'], batch['sha256'])
                    if identity not in cache:
                        path = Path(batch['path'])
                        if hashlib.sha256(path.read_bytes()).hexdigest() != batch['sha256']:
                            raise ValueError('Committed batch fingerprint changed')
                        values = read(path)
                        cache[identity] = (sum(len(sources[key].split()) for key in values), batch_cohort(values, categories))
                    words += cache[identity][0]
                    cohort = cache[identity][1]
                usage = latest_usage(item['sessionId'], sessions) if item['sessionId'] else None
                boundary_file = directory / ('usage-boundaries-' + state['executionVersion'] + '.jsonl')
                if boundary_file.exists():
                    with boundary_file.open() as stream:
                        stream.seek(offsets.get(str(boundary_file), 0))
                        while True:
                            start = stream.tell();line = stream.readline()
                            if not line or not line.endswith('\n'):
                                stream.seek(start);break
                            point = json.loads(line)
                            if point['sessionId'] != item['sessionId'] or point['executionVersion'] != state['executionVersion']:
                                raise ValueError('Wrong boundary session/version')
                            alert = consume_boundary(item, point)
                            if alert:alerts.append(dict(locale=locale, **alert))
                        offsets[str(boundary_file)] = stream.tell()
                item.update(costCohort=cohort, status=task['status'], translatedKeys=progress.get('translatedDistinctKeys', 0), sourceWords=words,
                            measuredUsage=usage, workerPid=task.get('workerPid'))
                report['locales'][locale] = item
            reported_active = sum(task['status'] in ['running', 'starting'] for task in state['tasks'].values())
            pending = sum(task['status'] == 'queued' for task in state['tasks'].values())
            coordinator_live, active = live_slots(run, state)
            if state['status'] == 'running' and not coordinator_live:
                alerts.append({'locale': 'queue', 'at': now(), 'reason': 'Coordinator process identity is absent; no blind replacement launched'})
            # Fresh queued locales are deliberately ineligible while a locale is blocked.
            expected = expected_slots(state['tasks'], read(run / 'control.json').get('allowNewLocales', True))
            deficit_polls = deficit_polls + 1 if state['status'] == 'running' and active < expected and read(run / 'control.json').get('dispatchEnabled') else 0
            if deficit_polls == 3:
                alerts.append({'locale': 'queue', 'at': now(), 'reason': 'Fewer than six verified active slots despite queued work for three checks', 'verified': active, 'expected': expected})
            report.update(updatedAt=now(), coordinatorStatus=state['status'], activeWorkers=active, pendingLocales=pending,
                          status='guard-held' if alerts else 'watching', dispatchEnabled=read(run / 'control.json').get('dispatchEnabled'))
            if alerts:
                checkpoint_hold(run, [str(alert['locale']) + ': ' + alert['reason'] for alert in alerts])
                report['dispatchEnabled'] = False
            write(run / 'monitor.json', report)
            if once or state['status'] != 'running':
                return report
            time.sleep(POLICY['pollSeconds'])

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--once', action='store_true')
    args = parser.parse_args()
    result = supervise(once=args.once)
    print(json.dumps({'status': result['status'], 'activeWorkers': result['activeWorkers'], 'alerts': len(result['alerts'])}))
