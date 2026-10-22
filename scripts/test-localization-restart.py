#!/usr/bin/env python3
"""Recovery-boundary controls; no inference, process termination or server actions."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location('restart', Path(__file__).with_name('recover-localization-restart.py'))
M = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(M)


class RestartTests(unittest.TestCase):
    def test_surviving_child_blocks_even_without_original_parent(self):
        run = Path('/fixture/run')
        command = 'codex exec resume session --json -o /fixture/run/locales/x/attempts/1/result.txt -'
        with self.assertRaisesRegex(ValueError, 'Task-owned process survives'):
            M.require_absent({12: (1, command)}, run)
        # Reused old PID with an unrelated command is not a surviving task.
        M.require_absent({12: (1, '/System/unrelated-service')}, run)

    def test_terminal_outcome_is_not_replayed_and_partial_session_stays_exact(self):
        with tempfile.TemporaryDirectory() as temporary:
            attempt = Path(temporary) / '0005'
            attempt.mkdir()
            task = {'activeAttempt': str(attempt), 'sessionId': 'own-session'}
            M.write(attempt / 'launch.json', {'sessionId': 'own-session', 'sessionUsageBefore': {'input_tokens': 100}})
            events = attempt / 'events.jsonl'
            events.write_text(json.dumps({'type': 'thread.started', 'thread_id': 'own-session'}) + '\n')
            record = M.interrupted_record(task, lambda _: {'input_tokens': 150},
                                          lambda before, after: {'input_tokens': after['input_tokens']-before['input_tokens']}, 'cutoff')
            self.assertEqual(record['sessionId'], 'own-session')
            self.assertIsNone(record['exitCode'])
            self.assertEqual(record['usage'], {'input_tokens': 50})
            with events.open('a') as out:
                out.write(json.dumps({'type': 'turn.completed', 'usage': {}}) + '\n')
            with self.assertRaisesRegex(ValueError, 'Terminal request needs result reconciliation'):
                M.interrupted_record(task, lambda _: {}, lambda a,b: {}, 'cutoff')

    def test_wrong_session_rejected_before_resume(self):
        with tempfile.TemporaryDirectory() as temporary:
            attempt = Path(temporary) / '0005'
            attempt.mkdir()
            M.write(attempt / 'launch.json', {'sessionId': 'expected', 'sessionUsageBefore': {}})
            (attempt / 'events.jsonl').write_text(json.dumps({'type': 'thread.started', 'thread_id': 'other'}) + '\n')
            with self.assertRaisesRegex(ValueError, 'conflicting exact session'):
                M.interrupted_record({'activeAttempt': str(attempt), 'sessionId': 'expected'}, lambda _: {}, lambda a,b: {}, 'cutoff')


if __name__ == '__main__':
    unittest.main()
