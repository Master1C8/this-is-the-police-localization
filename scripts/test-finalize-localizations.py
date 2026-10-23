#!/usr/bin/env python3
"""Offline runner-boundary regressions; fake children do not establish real model quality."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
import contextlib
import io
from types import SimpleNamespace
from unittest.mock import patch

SPEC = importlib.util.spec_from_file_location('finalizer', Path(__file__).with_name('finalize-localizations.py'))
M = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(M)


class FinalizationTests(unittest.TestCase):
    def test_legacy_untyped_dependency_requires_original_structured_evidence_and_unchanged_anchor(self):
        import copy
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            old = [{'uid': 'u1', 'id': 'A', 'target': 'Approved target'}, {'uid': 'u2', 'id': 'B', 'target': 'Related target'}]
            candidate = base / 'previous.jsonl'
            candidate.write_text(''.join(json.dumps(r)+'\n' for r in old))
            previous = base / 'previous-input.json'
            M.write(previous, {'candidate': str(candidate)})
            finding = {'id': 'A', 'before': 'Selector has no reverse joins', 'after': 'Expand the reverse joins', 'reason': 'Missing dependency'}
            original = {'findings': [finding], 'contextEvidence': {'missingDependencies': [{'uid': 'u2', 'id': 'B'}]}}
            entry = dict(finding, decision='accept', resolutionKind='closure', resolution='Add exact dependency', closureUids=['u2'])
            review = base / 'review.json'
            adjudication = base / 'adjudication.json'
            def run(record, proposal, rows, source_finding=None):
                M.write(review, record)
                M.write(adjudication, {'previousReview': str(review), 'findings': [proposal]})
                value = {'adjudication': str(adjudication), 'files': {str(adjudication): M.sha(adjudication)},
                         'delta': {'previousInput': str(previous)}}
                return M.closure_resolution(source_finding or record['findings'][0], value, str(review), {r['uid']: r for r in rows})
            self.assertEqual(run(original, entry, old), ['u2'])
            for case in ['real-text-before', 'real-text-after', 'changed-anchor', 'missing-evidence', 'wrong-uid-id', 'explicit-text-kind', 'ambiguous-owner', 'extra-dependency']:
                with self.subTest(case=case):
                    record, proposal, rows = copy.deepcopy(original), copy.deepcopy(entry), copy.deepcopy(old)
                    if case == 'real-text-before':
                        record['findings'][0]['before'] = proposal['before'] = 'Approved target'
                    elif case == 'real-text-after':
                        record['findings'][0]['after'] = proposal['after'] = 'Approved target'
                    elif case == 'changed-anchor':
                        rows[0]['target'] = 'Changed wording'
                    elif case == 'missing-evidence':
                        record['contextEvidence'] = {}
                    elif case == 'wrong-uid-id':
                        record['contextEvidence']['missingDependencies'][0]['id'] = 'A'
                    elif case == 'explicit-text-kind':
                        record['findings'][0]['kind'] = proposal['kind'] = 'text'
                    elif case == 'ambiguous-owner':
                        record['findings'].append(dict(finding, id='B'))
                    elif case == 'extra-dependency':
                        proposal['closureUids'] = ['u1', 'u2']
                    with self.assertRaisesRegex(ValueError, 'text finding cannot be relabeled'):
                        run(record, proposal, rows)
            changed = dict(entry, before='Substituted finding')
            with self.assertRaisesRegex(ValueError, 'substituted the exact independent finding'):
                run(original, changed, old)

    def test_request_archive_preserves_historical_bytes_without_waiving_candidate_hash(self):
        with tempfile.TemporaryDirectory() as temp, patch.object(M, 'BASE', Path(temp)):
            directory = Path(temp) / 'locales/x'
            request = directory / 'repair-request.json'
            M.write(request, {'original': True})
            old_bytes = request.read_bytes()
            old_hash = M.sha(request)
            snapshot = M.archive_request(request)
            M.write(request, {'new': True})
            self.assertEqual(M.verify_bound_file(request, old_hash), snapshot)
            self.assertEqual(snapshot.read_bytes(), old_bytes)
            candidate = directory / 'candidate.jsonl'
            candidate.write_bytes(b'changed target')
            with self.assertRaisesRegex(ValueError, 'Bound input hash mismatch'):
                M.verify_bound_file(candidate, old_hash)
            nested = directory / 'context/repair-request.json'
            nested.parent.mkdir()
            nested.write_bytes(b'other')
            with self.assertRaisesRegex(ValueError, 'Bound input hash mismatch'):
                M.verify_bound_file(nested, old_hash)
            snapshot.write_bytes(b'corrupted archive')
            with self.assertRaisesRegex(ValueError, 'snapshot missing or changed'):
                M.verify_bound_file(request, old_hash)

    def test_normal_correction_archives_request_before_next_cycle_replaces_pointer(self):
        with tempfile.TemporaryDirectory() as temp, patch.object(M, 'BASE', Path(temp)):
            directory = Path(temp) / 'locales/x'
            directory.mkdir(parents=True)
            review = directory / 'review-1.json'
            M.write(review, {'findings': [{'id': 'a', 'reason': 'objective'}]})
            task = {'sessions': {'semantic': 'author', 'independent': 'reviewer'}}
            value = {'candidate': 'unchanged', 'files': {}}
            M.queue_correction('x', task, value, review)
            request = directory / 'repair-request.json'
            before = request.read_bytes()
            digest = M.sha(request)
            second = directory / 'review-2.json'
            M.write(second, {'findings': [{'id': 'b', 'reason': 'dependency'}]})
            M.queue_correction('x', task, value, second)
            self.assertNotEqual(request.read_bytes(), before)
            self.assertEqual(M.verify_bound_file(request, digest).read_bytes(), before)
            self.assertEqual(len(list((directory / 'repair-request-history').glob('*/repair-request.json'))), 2)

    def test_historical_request_reconstruction_requires_exact_original_hash(self):
        with tempfile.TemporaryDirectory() as temp, patch.object(M, 'BASE', Path(temp)):
            directory = Path(temp) / 'locales/x'
            attempt = directory / 'attempts/correction/0001'
            attempt.mkdir(parents=True)
            request = directory / 'repair-request.json'
            M.write(request, {'locale': 'x', 'previousInputSha256': 'original', 'at': 'timestamp'})
            original = request.read_bytes()
            digest = M.sha(request)
            (attempt / 'events.jsonl').write_text(json.dumps({'type': 'item.completed', 'item': {
                'id': 'original-command', 'type': 'command_execution', 'command': 'cat repair-request.json',
                'aggregated_output': original.decode()}})+'\n')
            M.write(request, {'later': True})
            proof = M.restore_request_snapshot('x', digest)
            self.assertEqual(Path(proof['snapshot']).read_bytes(), original)
            self.assertEqual(proof['itemId'], 'original-command')
            self.assertEqual(M.read(request), {'later': True})
            with self.assertRaisesRegex(ValueError, 'cannot be reconstructed byte-exactly'):
                M.restore_request_snapshot('x', '0' * 64)

    def test_reserve_between_legacy_requests_and_surviving_children(self):
        run = str(M.RUN)
        state = {'pid': 10, 'tasks': {
            'a': {'status': 'queued'}, 'b': {'status': 'running', 'workerPid': 20, 'activeAttempt': run + '/b/0001'},
            'c': {'status': 'draft-finished-awaiting-editorial'}}}
        processes = {10: (1, 'python3 ' + run + '/revisions/v/localization-cli.py resume'),
                     20: (10, 'codex exec -o ' + run + '/b/0001/result.txt -')}
        self.assertEqual(M.draft_reservations(state, processes), (2, ['b']))
        state['tasks']['b']['status'] = 'draft-finished-awaiting-editorial'
        self.assertEqual(M.draft_reservations(state, processes), (1, ['b']))
        state['tasks']['a']['status'] = 'draft-finished-awaiting-editorial'
        self.assertEqual(M.draft_reservations(state, processes), (1, ['b']))
        del processes[20]
        self.assertEqual(M.draft_reservations(state, processes), (0, []))

    def test_six_actual_fake_children_overlap_without_inherited_resume(self):
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            fake = base / 'fake-codex'
            fake.write_text('''#!/usr/bin/env python3
import sys,json,os,time,uuid
from pathlib import Path
a=sys.argv[1:]; prompt=sys.stdin.read(); attempt=Path(a[a.index('-o')+1]).parent
base=attempt.parents[4]; slots=base/'slots'; slots.mkdir(exist_ok=True)
(slots/str(os.getpid())).write_text('live')
assert 'resume' not in a
print(json.dumps({'type':'thread.started','thread_id':str(uuid.uuid4())}),flush=True)
for _ in range(200):
 if len(list(slots.iterdir()))==6:(base/'six-overlapped').write_text('six')
 if (base/'six-overlapped').exists():break
 time.sleep(.01)
assert (base/'six-overlapped').exists()
''')
            fake.chmod(0o755)
            state = {'tasks': {}}
            children = []
            with patch.object(M, 'BASE', base), patch.object(M, 'CODEX', str(fake)), patch.object(M, 'ROOT', base), \
                 patch.object(M, 'packet', return_value={'reviewed': 0}), patch.object(M, 'usage', return_value=None):
                for n in range(6):
                    locale = 'l' + str(n)
                    children.append(M.launch(locale, {'locale': locale, 'phase': 'semantic', 'sessions': {}}, state))
                for child in children:
                    self.assertEqual(child.wait(timeout=10), 0)
                self.assertTrue((base / 'six-overlapped').exists())
                for task in state['tasks'].values():
                    launch = M.read(Path(task['activeAttempt']) / 'launch.json')
                    self.assertIsNone(launch['sessionId'])
                    self.assertNotIn('resume', launch['command'])

    def test_capacity_failure_requires_exact_session_terminal_ledger_and_saved_prefix(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp).resolve()
            attempt = directory / 'attempts/semantic/0001'
            attempt.mkdir(parents=True)
            (directory / 'packets').mkdir()
            (directory / 'coverage').mkdir()
            M.write(directory / 'inputs.json', {'fixture': True})
            row = {'uid': 'u1', 'id': 'A', 'source': 'Original', 'target': 'Existing target'}
            packet = directory / 'packets/first.json'
            M.write(packet, {'candidateSha256': 'candidate', 'rows': [row]})
            receipt = directory / 'coverage/00000.json'
            value = {'candidateSha256': 'candidate', 'reviewerSession': 'own-session', 'packetSha256': M.sha(packet),
                     'sourceTargetPacket': str(packet), 'reviewedIds': ['A'], 'status': 'semantically-read', 'contextChecks': ['read']}
            M.write(receipt, value)
            M.write(attempt / 'launch.json', {'sessionId': None})
            failure = {'type': 'turn.failed', 'error': {'message': 'Selected model is at capacity. Please try a different model.'}}
            def events(terminal):
                (attempt / 'events.jsonl').write_text(json.dumps({'type': 'thread.started', 'thread_id': 'own-session'})+'\n'+json.dumps(terminal)+'\n')
            events(failure)
            task = {'status': 'needs-attention', 'phase': 'semantic', 'workerPid': None, 'activeAttempt': str(attempt),
                    'error': 'Failed/unknown CLI result or wrong session; no automatic replacement', 'sessions': {'semantic': 'own-session'}}
            record = {'attempt': str(attempt), 'sessionId': 'own-session', 'exitCode': 1, 'outcome': 'CLI exited; checkpoint validation pending'}
            state = {'attempts': [record]}
            api = SimpleNamespace(audit_events=lambda *args: [], selected_rows=lambda _: (directory, {'candidateSha256': 'candidate'}, [row]))
            proof = M.validate_capacity_checkpoint('x', task, state, api)
            self.assertEqual(proof['reviewedBefore'], 1)
            self.assertEqual(proof['sessionId'], 'own-session')
            events({'type': 'turn.failed', 'error': {'message': 'Network error'}})
            with self.assertRaisesRegex(ValueError, 'explicit terminal model-capacity'):
                M.validate_capacity_checkpoint('x', task, state, api)
            events(failure)
            task['sessions']['semantic'] = 'other-session'
            with self.assertRaisesRegex(ValueError, 'session identity differs'):
                M.validate_capacity_checkpoint('x', task, state, api)
            task['sessions']['semantic'] = 'own-session'
            state['attempts'].append(dict(record))
            with self.assertRaisesRegex(ValueError, 'ledger absent, ambiguous'):
                M.validate_capacity_checkpoint('x', task, state, api)
            state['attempts'].pop()
            wrong = dict(value, reviewedIds=['unread'])
            M.write(receipt, wrong)
            with self.assertRaisesRegex(ValueError, 'actually reviewed packets'):
                M.validate_capacity_checkpoint('x', task, state, api)
            M.write(receipt, value)
            row['target'] = 'Changed target'
            with self.assertRaisesRegex(ValueError, 'exact canonical source/target prefix'):
                M.validate_capacity_checkpoint('x', task, state, api)

    def test_capacity_recovery_blocks_fresh_locales_until_real_progress_or_valid_handoff(self):
        task = {'phase': 'semantic', 'sessions': {'semantic': 'same'},
                'capacityRecovery': {'pending': True, 'sessionId': 'same', 'reviewedBefore': 2}}
        state = {'tasks': {'x': task}, 'alerts': []}
        self.assertFalse(M.fresh_locale_allowed(state))
        with patch.object(M, 'packet', return_value={'reviewed': 2}):
            M.confirm_capacity_progress('x', task)
        self.assertTrue(task['capacityRecovery']['pending'])
        with tempfile.TemporaryDirectory() as temp, patch.object(M, 'BASE', Path(temp)), patch.object(M, 'packet', return_value={'reviewed': 3}):
            coverage = Path(temp) / 'locales/x/coverage'
            coverage.mkdir(parents=True)
            M.write(coverage / '0.json', {'reviewerSession': 'same'})
            M.confirm_capacity_progress('x', task)
        self.assertFalse(task['capacityRecovery']['pending'])
        self.assertTrue(M.fresh_locale_allowed(state))
        task['capacityRecovery']['pending'] = True
        task['phase'] = 'independent'
        M.confirm_capacity_progress('x', task)
        self.assertFalse(task['capacityRecovery']['pending'])
        task['repairPending'] = True
        self.assertFalse(M.fresh_locale_allowed(state))

    def test_capacity_observer_handoff_adopts_survivor_and_failure_before_state_never_dispatches(self):
        for fail_publication in (False, True):
            with self.subTest(fail_publication=fail_publication), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                base = root / 'finalization'
                (base / 'old').mkdir(parents=True)
                (root / 'scripts').mkdir()
                for name in ('finalize-localizations.py', 'monitor-localization.py', 'validate-localization-assets.py', 'localization_inventory.py'):
                    (root / 'scripts' / name).write_text('# frozen fixture\n')
                M.write(base / 'old/manifest.json', {'files': {}, 'locales': ['x', 'y']})
                attempt = base / 'locales/y/attempts/semantic/0001'
                attempt.mkdir(parents=True)
                M.write(attempt / 'launch.json', {'sessionId': 'live-session', 'command': [M.CODEX, 'exec', 'resume', 'live-session', '-o', str(attempt / 'result.txt')]})
                command = M.CODEX + ' exec resume live-session -o ' + str(attempt / 'result.txt')
                error = 'Failed/unknown CLI result or wrong session; no automatic replacement'
                state = {'executionVersion': 'old', 'pid': None, 'alerts': [{'locale': 'x', 'reason': error}],
                    'attempts': [{'attempt': 'failed', 'usage': {'input_tokens': 123}}], 'tasks': {
                        'x': {'status': 'needs-attention', 'phase': 'semantic', 'error': error},
                        'y': {'status': 'running', 'phase': 'semantic', 'workerPid': 999, 'activeAttempt': str(attempt)}}}
                M.write(base / 'state.json', state)
                before = (base / 'state.json').read_bytes()
                real_write = M.write
                def guarded_write(path, value):
                    if fail_publication and Path(path) == base / 'state.json':
                        raise OSError('injected final state failure')
                    real_write(path, value)
                with patch.object(M, 'BASE', base), patch.object(M, 'ROOT', root), patch.object(M, 'VERSION', 'new'), \
                     patch.object(M, 'TOOL', base / 'new/finalize-localizations.py'), \
                     patch.object(M, 'module', return_value=SimpleNamespace(preflight_runtime=lambda: None)), \
                     patch.object(M, 'validate_capacity_checkpoint', return_value={'sessionId': 'saved', 'reviewedBefore': 1, 'total': 2}), \
                     patch.object(M, 'process_inventory', return_value={999: (1, command)}), \
                     patch.object(M, 'write', side_effect=guarded_write), patch.object(M.subprocess, 'Popen') as dispatch, \
                     patch.object(M.os, 'kill') as kill, contextlib.redirect_stdout(io.StringIO()):
                    if fail_publication:
                        with self.assertRaisesRegex(OSError, 'injected final state'):
                            M.resume_capacity_failures()
                        self.assertEqual((base / 'state.json').read_bytes(), before)
                        self.assertTrue((base / 'new/manifest.json').exists())
                        self.assertEqual(len(list(base.glob('capacity-recovery-*/receipt.json'))), 1)
                        with self.assertRaisesRegex(ValueError, 'Recovery version already exists'):
                            M.resume_capacity_failures()
                    else:
                        M.resume_capacity_failures()
                        result = M.read(base / 'state.json')
                        self.assertEqual(result['tasks']['y']['adoptFrom']['pid'], 999)
                        self.assertEqual(result['tasks']['y']['adoptFrom']['command'], command)
                        self.assertEqual(result['tasks']['x']['status'], 'queued')
                        self.assertTrue(result['tasks']['x']['capacityRecovery']['pending'])
                        self.assertEqual(result['attempts'], state['attempts'])
                    dispatch.assert_not_called()
                    kill.assert_not_called()

    def test_unknown_session_and_usage_are_not_zero_or_repeated(self):
        self.assertIsNone(M.usage_delta(None, {'input_tokens': 1}))
        start = {'input_tokens': 100, 'cached_input_tokens': 50, 'output_tokens': 10, 'reasoning_output_tokens': 2}
        end = {'input_tokens': 180, 'cached_input_tokens': 110, 'output_tokens': 30, 'reasoning_output_tokens': 5}
        self.assertEqual(M.usage_delta(start, end), {'input_tokens': 80, 'cached_input_tokens': 60,
            'output_tokens': 20, 'reasoning_output_tokens': 3, 'total_tokens': 100})

    def test_stale_or_fabricated_read_receipt_rejected_at_intended_guard(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp).resolve()
            packets = directory / 'packets'
            packets.mkdir()
            p = packets / 'packet.json'
            value = {'rows': [{'id': 'A', 'source': 'Source', 'target': 'Target', 'uid': 'u'}], 'reviewed': 0}
            M.write(p, value)
            r = directory / 'review.json'
            M.write(r, {'reviewedIds': [], 'packetSha256': M.sha(p), 'status': 'semantically-read', 'contextChecks': ['actual context']})
            with patch.object(M, 'selected_rows', return_value=(directory, {'candidateSha256': 'fixture'}, value['rows'])), patch.object(M, 'packet', return_value=value):
                with self.assertRaisesRegex(ValueError, 'every actually read'):
                    M.record('x', p, r)
                M.write(r, {'reviewedIds': ['A'], 'packetSha256': M.sha(p), 'status': 'semantically-read', 'contextChecks': ['actual context']})
                M.write(directory / 'active-attempt.json', {'events': str(directory / 'events.jsonl')})
                with self.assertRaisesRegex(ValueError, 'session identity unavailable'):
                    M.record('x', p, r)
                with patch.object(M, 'session_from_events', return_value='fixture-session'), patch.object(M, 'usage', return_value=None):
                    M.record('x', p, r)
                receipt = M.read(directory / 'coverage/00000.json')
                self.assertEqual(receipt['reviewedIds'], ['A'])
                self.assertEqual(receipt['reviewerSession'], 'fixture-session')
                self.assertIsNone(receipt['measuredUsageAtBoundary'])

    def test_cohorts_do_not_compare_story_and_image_work(self):
        self.assertEqual(M.cohort([{'id': 'SCENE0010'}, {'id': 'SCENE0011'}]), 'story')
        self.assertEqual(M.cohort([{'id': 'INVEST0010_CLUE1'}]), 'investigation')
        self.assertEqual(M.cohort([{'id': 'SCENE0010'}, {'id': 'From'}]), 'mixed')

    def test_independent_finding_queues_own_author_and_blocks_only_fresh_locales(self):
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp).resolve()
            directory = base / 'locales/x'
            attempt = directory / 'attempts/independent/0001'
            attempt.mkdir(parents=True)
            M.write(attempt / 'launch.json', {'sessionId': 'reviewer', 'usageBefore': None})
            candidate = directory / 'candidate.jsonl'
            candidate.write_text('{}\n')
            closure = directory / 'closure.txt'
            closure.write_text('a\n')
            M.write(directory / 'turn-result.json', {'status': 'independent-ready'})
            M.write(directory / 'independent-review.json', {'status': 'findings',
                'candidateSha256': M.sha(candidate), 'closureIdsSha256': M.sha(closure),
                'reviewedUids': ['a'], 'regressionChecks': {'R01': {'result': 'finding'}},
                'findings': [{'id': 'A', 'before': 'old', 'after': 'new', 'reason': 'fixture objective defect'}]})
            catalog = base / 'localization/review/mandatory-regressions.json'
            M.write(catalog, {'rules': [{'id': 'R01'}]})
            task = {'phase': 'independent', 'activeAttempt': str(attempt),
                    'sessions': {'semantic': 'author', 'independent': 'reviewer'}}
            state = {'tasks': {'x': task}, 'attempts': [], 'alerts': []}
            value = {'candidate': str(candidate), 'closureIds': str(closure)}
            with patch.object(M, 'BASE', base), patch.object(M, 'ROOT', base), \
                 patch.object(M, 'validate_independent_input', return_value=value), \
                 patch.object(M, 'session_from_events', return_value='reviewer'), patch.object(M, 'usage', return_value=None):
                M.finish('x', task, SimpleNamespace(returncode=0), state)
                # Crash after queue files were written but before state publication:
                # reuse the completed request and exact prepared handoff, not inference.
                first_request=(directory/'repair-request.json').read_bytes()
                (attempt/'events.jsonl').write_text(json.dumps({'type':'turn.completed'})+'\n')
                (attempt/'result.txt').write_text('completed')
                recovered={'phase':'independent','activeAttempt':str(attempt),
                           'sessions':{'semantic':'author','independent':'reviewer'}}
                pending=dict(state['attempts'][0],outcome='CLI exited; checkpoint validation pending')
                recovered_state={'tasks':{'x':recovered},'attempts':[pending],'alerts':[]}
                M.accept_recorded_checkpoint('x',recovered,recovered_state)
                self.assertEqual((directory/'repair-request.json').read_bytes(),first_request)
                self.assertEqual(len(list((directory/'repair-requests').glob('*.json'))),1)
                self.assertEqual(len(recovered_state['attempts']),1)
                self.assertEqual(recovered['phase'],'correction')
            self.assertEqual(task['phase'], 'correction')
            self.assertEqual(task['status'], 'queued')
            self.assertEqual(task['sessions']['correction'], 'author')
            self.assertEqual(task['sessions']['independent-delta'], 'reviewer')
            self.assertTrue(task['repairPending'])
            self.assertFalse(M.fresh_locale_allowed(state))
            self.assertEqual(state['alerts'], [])
            self.assertEqual(state['attempts'][0]['outcome'], 'queued')

    def test_exact_delta_positive_control_and_overread_rejection(self):
        with tempfile.TemporaryDirectory() as temp:
            b = Path(temp).resolve()
            old = [{'uid': c, 'id': c.upper(), 'target': 'old'} for c in 'abc']
            current = [dict(r, target='new' if r['uid']=='a' else 'old') for r in old]
            def putlines(name, values):
                p=b/name;p.write_text(''.join(json.dumps(v)+'\n' for v in values));return str(p)
            def putids(name, values):
                p=b/name;p.write_text(''.join(v+'\n' for v in values));return str(p)
            oldp=putlines('old.jsonl',old); newp=putlines('new.jsonl',current)
            oldclosure=putids('old-closure.txt',['a','b']); closure=putids('closure.txt',['a','b','c'])
            previous=b/'previous.json'; M.write(previous, {'candidate':oldp,'closureIds':oldclosure,
                'files':{oldp:M.sha(oldp),oldclosure:M.sha(oldclosure)}})
            review=b/'review.json';M.write(review, {'reviewedUids':['a','b'],'findings':[{'id':'A'}]})
            delta={'previousInput':str(previous),'previousReview':str(review),
                'correctedIds':putids('corrected.txt',['a']),'invalidatedIds':putids('invalidated.txt',[]),
                'reviewIds':putids('delta.txt',['a','c']),'reviewRows':putlines('delta.jsonl',[current[0],current[2]])}
            value={'candidate':newp,'closureIds':closure,'delta':delta,
                   'files':{p:M.sha(p) for p in delta.values()}}
            request={'previousInput':str(previous),'previousReview':str(review)}
            self.assertEqual(M.validate_delta(value,request),['a','c'])
            # An unchanged new dependency is a closure repair, not a wording edit.
            finding={'id':'closure:R10:Actions','kind':'closure','before':'Missing occurrence c',
                     'after':'Include complete c with consumer context','reason':'Bounded dependency omission'}
            original_review=review.read_bytes()
            M.write(review,{'reviewedUids':['a','b'],'findings':[{'id':'A'},finding]})
            adjudication=b/'adjudication.json';selector=b/'selector.py';selector.write_text('# fixture selector; real topology tested separately\n')
            spec=b/'spec.json';M.write(spec,{'selectorCode':str(selector),'selectorSha256':M.sha(selector)})
            entry=dict(finding,decision='accept',resolution='Retain unchanged c as a new dependency',closureUids=['c'])
            def bind_resolution():
                M.write(adjudication,{'previousReview':str(review),'findings':[entry]})
                value.update(adjudication=str(adjudication),closureSpec=str(spec))
                value['files'].update({str(p):M.sha(p) for p in [review,adjudication,spec,selector]})
            bind_resolution()
            self.assertEqual(M.validate_delta(value,request),['a','c'])
            legacy=dict(finding,id='PL-IND-01',missingDependencies=[{'uid':'c','id':'C'}]);legacy.pop('kind')
            M.write(review,{'reviewedUids':['a','b'],'findings':[{'id':'A'},legacy]})
            entry=dict(legacy,kind='closure',decision='accept',resolution='Accepted exact dependency',closureUids=['c'])
            bind_resolution();self.assertEqual(M.validate_delta(value,request),['a','c'])
            entry.pop('kind');bind_resolution()
            with self.assertRaisesRegex(ValueError,'explicit closure classification'):M.validate_delta(value,request)
            legacy['id']='B';entry=dict(legacy,kind='closure',decision='accept',resolution='Cannot waive a text finding',closureUids=['c'])
            M.write(review,{'reviewedUids':['a','b'],'findings':[{'id':'A'},legacy]});bind_resolution()
            with self.assertRaisesRegex(ValueError,'text finding cannot be relabeled'):M.validate_delta(value,request)
            # An ORIGINAL evidence finding may use a text ID; its fields cannot be relabeled.
            for kind in ['dependency-closure','context-evidence']:
                original=dict(legacy,kind=kind)
                M.write(review,{'reviewedUids':['a','b'],'findings':[{'id':'A'},original]})
                entry=dict(original,resolutionKind='closure',decision='accept',resolution='Repair evidence only',closureUids=['c'])
                bind_resolution();self.assertEqual(M.validate_delta(value,request),['a','c'])
                # Both supported selector digest names remain binding, including conflicting aliases.
                M.write(spec,{'selectorCode':str(selector),'selectorCodeSha256':M.sha(selector)})
                bind_resolution();self.assertEqual(M.validate_delta(value,request),['a','c'])
                M.write(spec,{'selectorCode':str(selector),'selectorSha256':'0'*64,'selectorCodeSha256':M.sha(selector)})
                bind_resolution()
                with self.assertRaisesRegex(ValueError,'bound selector code'):M.validate_delta(value,request)
                M.write(spec,{'selectorCode':str(selector),'selectorSha256':M.sha(selector)})
                # A text finding cannot be laundered through the resolutionKind alias.
                original['kind']='text';M.write(review,{'reviewedUids':['a','b'],'findings':[{'id':'A'},original]})
                entry=dict(original,resolutionKind='closure',decision='accept',resolution='Not allowed',closureUids=['c'])
                bind_resolution()
                with self.assertRaisesRegex(ValueError,'text finding cannot be relabeled'):M.validate_delta(value,request)
            M.write(review,{'reviewedUids':['a','b'],'findings':[{'id':'A'},finding]})
            entry=dict(finding,decision='accept',resolution='Retain unchanged c as a new dependency',closureUids=['c'])
            bind_resolution()
            del value['files'][str(adjudication)]
            with self.assertRaisesRegex(ValueError,'hash-bound accepted adjudication'):M.validate_delta(value,request)
            bind_resolution();entry['decision']='reject';bind_resolution()
            with self.assertRaisesRegex(ValueError,'no accepted resolution'):M.validate_delta(value,request)
            entry['decision']='accept';entry['closureUids']=['b'];bind_resolution()
            with self.assertRaisesRegex(ValueError,'required dependency from exact delta'):M.validate_delta(value,request)
            entry['closureUids']=['unknown'];bind_resolution()
            with self.assertRaisesRegex(ValueError,'exact known occurrence UIDs'):M.validate_delta(value,request)
            entry['closureUids']=['c'];bind_resolution();value['files'].pop(str(selector))
            with self.assertRaisesRegex(ValueError,'bound selector code'):M.validate_delta(value,request)
            bind_resolution();entry['after']='Substituted finding';bind_resolution()
            with self.assertRaisesRegex(ValueError,'substituted the exact independent finding'):M.validate_delta(value,request)
            review.write_bytes(original_review);value['files'][str(review)]=M.sha(review)
            equivalent=b/'byte-exact-previous-copy.json'
            equivalent.write_bytes(previous.read_bytes())
            delta['previousInput']=str(equivalent)
            value['files'][str(equivalent)]=M.sha(equivalent)
            self.assertEqual(M.validate_delta(value,request),['a','c'])
            original=equivalent.read_bytes()
            M.write(equivalent,{'different':'content'})
            with self.assertRaisesRegex(ValueError,'previous handoff/reviewer content'):
                M.validate_delta(value,request)
            equivalent.write_bytes(original)
            Path(delta['reviewIds']).write_text('a\nb\nc\n')
            value['files'][delta['reviewIds']]=M.sha(delta['reviewIds'])
            with self.assertRaisesRegex(ValueError,'corrected/new/invalidated formula'):
                M.validate_delta(value,request)

    def test_adoption_preserves_live_request_and_unknown_native_exit_code(self):
        with tempfile.TemporaryDirectory() as temp:
            attempt=Path(temp)
            (attempt/'events.jsonl').write_text(json.dumps({'type':'turn.completed','usage':{}})+'\n')
            (attempt/'result.txt').write_text('complete')
            request=M.AdoptedRequest({'pid':12,'command':'exact request','attempt':str(attempt)})
            with patch.object(M,'process_inventory',return_value={12:(1,'exact request')}):
                self.assertIsNone(request.poll())
            with patch.object(M,'process_inventory',return_value={12:(1,'unrelated reused PID')}):
                with self.assertRaisesRegex(ValueError,'PID was reused'):request.poll()
            with patch.object(M,'process_inventory',return_value={}):
                self.assertEqual(request.poll(),0)
            self.assertTrue(request.succeeded)
            self.assertIsNone(request.returncode)

    def test_regression_record_shapes_preserve_unique_complete_ids(self):
        self.assertEqual(M.regression_check_ids({'R01':{'result':'finding'}}),{'R01'})
        self.assertEqual(M.regression_check_ids([{'id':'R01','status':'findings','result':'actual evidence'}]),{'R01'})
        with self.assertRaisesRegex(ValueError,'Duplicate or missing'):
            M.regression_check_ids([{'id':'R01','result':'pass'},{'id':'R01','result':'pass'}])
        with self.assertRaisesRegex(ValueError,'no result'):M.regression_check_ids([{'id':'R01'}])
        with self.assertRaisesRegex(ValueError,'Malformed'):M.regression_check_ids('R01')

    def test_live_handoff_marker_is_frozen_byte_exactly_without_waiving_other_hashes(self):
        with tempfile.TemporaryDirectory() as temp:
            base=Path(temp).resolve();directory=base/'locales/x';launch=directory/'attempts/semantic/0001/launch.json'
            M.write(launch,{'sessionId':'author'})
            marker=directory/'active-attempt.json'
            M.write(marker,{'events':str(launch.parent/'events.jsonl'),'phase':'semantic'})
            original=marker.read_bytes();expected=M.sha(marker)
            candidate=directory/'candidate.jsonl';candidate.write_text('original')
            value={'status':'ready-for-independent-diff','fullSemanticCoverage':8229,'files':{str(marker):expected,str(candidate):M.sha(candidate)}}
            for key in ['candidate','changedIds','closureIds','reviewRows','closureSpec','regressionReport']:
                f=candidate if key=='candidate' else directory/(key+'.json');f.write_text('original')
                value[key]=str(f);value['files'][str(f)]=M.sha(f)
            M.write(directory/'independent-input.json',value)
            M.write(marker,{'events':str(directory/'attempts/independent/0001/events.jsonl'),'phase':'independent'})
            live=marker.read_bytes()
            with patch.object(M,'BASE',base):
                proof=M.freeze_handoff_marker('x');new=M.read(directory/'independent-input.json')
                self.assertEqual(Path(proof['snapshot']).read_bytes(),original)
                self.assertEqual(marker.read_bytes(),live)
                self.assertNotIn(str(marker),new['files'])
                self.assertEqual(new['files'][str(candidate)],value['files'][str(candidate)])
                self.assertIsNone(M.freeze_handoff_marker('x'))
                candidate.write_text('corrupt semantic input')
                with patch.object(M,'load_locale',return_value=(directory,{},[])),patch.object(M,'packet',return_value={'reviewed':8229}):
                    with self.assertRaisesRegex(ValueError,'Bound input hash mismatch'):M.validate_independent_input('x')
                bad=dict(value,files={str(marker):'0'*64})
                M.write(directory/'independent-input.json',bad);before=(directory/'independent-input.json').read_bytes()
                with self.assertRaisesRegex(ValueError,'cannot be reconstructed'):M.freeze_handoff_marker('x')
                self.assertEqual((directory/'independent-input.json').read_bytes(),before)
                self.assertEqual(marker.read_bytes(),live)



    def test_cost_cycles_keep_genuine_growth_guard_and_reject_one_cache_miss(self):
        monitor=M.module('cycle_monitor_test',Path(__file__).with_name('monitor-localization.py'))
        receipts=[]
        for minute in range(1,6):
            for second in [10,20,30]:receipts.append({'at':f'2026-10-22T00:{minute-1:02d}:{second:02d}+00:00','cohort':'story','sourceWords':1200})
        def run(high,epoch=None):
            item={'epochAt':epoch};u={'input_tokens':0,'cached_input_tokens':0,'output_tokens':0};alerts=[]
            M.consume_compaction_cycle(item,{'at':'2026-10-22T00:00:00Z','usage':dict(u)},receipts,monitor)
            for n in range(1,6):
                u['input_tokens']+=24000 if n in high else 12000
                u['cached_input_tokens']+=10000;u['output_tokens']+=1000
                alert=M.consume_compaction_cycle(item,{'at':f'2026-10-22T00:{n:02d}:00Z','usage':dict(u)},receipts,monitor)
                if alert:alerts.append(alert)
            return item,alerts
        item,alerts=run({2});self.assertEqual(alerts,[]);self.assertEqual(len(item['windows']),5)
        item,alerts=run({2,3,4});self.assertEqual(len(alerts),1)
        self.assertIn('three complete comparable',alerts[0]['reason'])
        self.assertEqual(alerts[0]['window']['sourceWords'],3600)
        item,alerts=run({2,3,4},'2026-10-22T00:02:30Z')
        self.assertEqual(alerts,[]);self.assertEqual(len(item['excludedCycles']),1)
        self.assertEqual(item['excludedCycles'][0]['usage']['input_tokens'],24000)
        self.assertEqual(len(item['windows']),4)

    def test_compaction_cursor_preserves_partial_records_without_recount(self):
        with tempfile.TemporaryDirectory() as temp:
            p=Path(temp)/'journal.jsonl';cursor={}
            p.write_text(json.dumps({'type':'compacted','timestamp':'2026-10-22T00:00:00Z'})+'\n')
            self.assertEqual(M.read_compaction_points(p,cursor),[])
            value={'type':'event_msg','payload':{'type':'token_count','info':{'total_token_usage':{'input_tokens':100,'cached_input_tokens':80,'output_tokens':3}}}}
            raw=json.dumps(value)
            with p.open('a') as f:f.write(raw[:20])
            self.assertEqual(M.read_compaction_points(p,cursor),[])
            with p.open('a') as f:f.write(raw[20:]+'\n')
            points=M.read_compaction_points(p,cursor);self.assertEqual(len(points),1)
            self.assertEqual(points[0]['usage']['input_tokens'],100)
            self.assertEqual(M.read_compaction_points(p,cursor),[])
            cursor['inode']+=1
            with self.assertRaisesRegex(ValueError,'identity/length changed'):M.read_compaction_points(p,cursor)

    def test_coordinator_exit_uses_process_state_instead_of_zombie_command(self):
        with patch.object(M.subprocess,'run',return_value=SimpleNamespace(returncode=0,stdout='Z+\n')):
            self.assertTrue(M.process_exited(12))
        with patch.object(M.subprocess,'run',return_value=SimpleNamespace(returncode=1,stdout='')):
            self.assertTrue(M.process_exited(12))
        with patch.object(M.subprocess,'run',return_value=SimpleNamespace(returncode=0,stdout='S\n')):
            self.assertFalse(M.process_exited(12))

    def test_runtime_preflight_fails_before_state_or_inference(self):
        with patch.object(M,'verified_manifest',return_value={}), \
             patch.object(M,'frozen_module',side_effect=ModuleNotFoundError("No module named 'UnityPy'")), \
             patch.object(M,'read') as read, patch.object(M.subprocess,'Popen') as spawn:
            with self.assertRaisesRegex(ModuleNotFoundError,'UnityPy'):M.supervise()
            read.assert_not_called();spawn.assert_not_called()
        with patch.object(M,'frozen_module',return_value=object()) as load:
            M.preflight_runtime();self.assertEqual(load.call_args.args[1],'validate-localization-assets.py')

    def test_terminal_checkpoint_reconciliation_does_not_repeat_usage(self):
        with tempfile.TemporaryDirectory() as temp:
            b=Path(temp);directory=b/'locales/x';a=directory/'attempts/semantic/0001';a.mkdir(parents=True)
            M.write(a/'launch.json',{'sessionId':'same-session','reviewedBefore':1})
            (a/'events.jsonl').write_text(json.dumps({'type':'turn.completed'})+'\n')
            (a/'result.txt').write_text('completed')
            M.write(directory/'turn-result.json',{'status':'continue','reason':'actual new read coverage'})
            record={'locale':'x','phase':'semantic','attempt':str(a),'exitCode':0,'sessionId':'same-session',
                    'outcome':'CLI exited; checkpoint validation pending','usage':{'input_tokens':123,'cached_input_tokens':100,'output_tokens':7,'total_tokens':130}}
            task={'phase':'semantic','activeAttempt':str(a),'status':'needs-attention'}
            state={'attempts':[record]}
            with patch.object(M,'BASE',b),patch.object(M,'session_from_events',return_value='same-session'), \
                 patch.object(M,'packet',return_value={'reviewed':2}):
                M.accept_recorded_checkpoint('x',task,state)
                self.assertEqual(task['status'],'queued');self.assertEqual(len(state['attempts']),1)
                self.assertEqual(record['usage']['total_tokens'],130)
                with self.assertRaisesRegex(ValueError,'unique successfully exited pending checkpoint'):
                    M.accept_recorded_checkpoint('x',task,state)

    def test_unrelated_active_locale_can_read_during_local_guard(self):
        with tempfile.TemporaryDirectory() as temp:
            base=Path(temp)
            M.write(base/'state.json',{'alerts':[{'locale':'tr','reason':'local actual failure'}]})
            with patch.object(M,'BASE',base),patch.object(M,'packet',return_value={'locale':'ko','rows':[]}):
                out=io.StringIO()
                with contextlib.redirect_stdout(out):M.next_packet('ko')
                self.assertNotIn('dispatch-held',out.getvalue())
                out=io.StringIO()
                with contextlib.redirect_stdout(out):M.next_packet('tr')
                self.assertIn('dispatch-held',out.getvalue())


if __name__ == '__main__':
    unittest.main()
