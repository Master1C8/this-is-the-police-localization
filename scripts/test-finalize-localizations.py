#!/usr/bin/env python3
"""Offline runner-boundary regressions; fake children do not establish real model quality."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

SPEC = importlib.util.spec_from_file_location('finalizer', Path(__file__).with_name('finalize-localizations.py'))
M = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(M)


class FinalizationTests(unittest.TestCase):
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


if __name__ == '__main__':
    unittest.main()
