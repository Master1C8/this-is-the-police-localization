#!/usr/bin/env python3
"""Offline launcher/repair-inbox boundaries; never makes a model request."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('queue', Path(__file__).with_name('localization-cli.py'))
queue = importlib.util.module_from_spec(spec)
spec.loader.exec_module(queue)

class LaunchOverrides(unittest.TestCase):
    def test_default_and_scoped_override_keep_session_model_reasoning(self):
        attempt = Path('/tmp/locale/attempts/0008')
        original = queue.command_for(attempt, 'existing-session')
        scoped = queue.command_for(attempt, 'existing-session', {'autoCompactTokenLimit': 90000})
        self.assertIn('model_auto_compact_token_limit=60000', original)
        self.assertEqual([x.replace('90000', '60000') for x in scoped], original)
        self.assertIn('existing-session', scoped)
        self.assertEqual(scoped[scoped.index('--model')+1], 'gpt-6.1-sol')

    def test_unknown_override_cannot_change_model_or_session(self):
        for key in ['model', 'sessionId', 'reasoning']:
            with self.assertRaisesRegex(ValueError, 'Unsupported launch override'):
                queue.validate_launch_overrides({key: 'other'})

    def test_invalid_limits_fail_at_limit_guard(self):
        for value in [False, 59999, 100001, '90000', 90000.0]:
            with self.assertRaisesRegex(ValueError, '60000..100000'):
                queue.validate_launch_overrides({'autoCompactTokenLimit': value})

    def test_repair_inbox_consumes_only_valid_bound_override(self):
        saved_run = queue.RUN
        try:
            with tempfile.TemporaryDirectory() as folder:
                queue.RUN = Path(folder)
                inbox = queue.RUN/'repair-requests'; inbox.mkdir()
                evidence = queue.RUN/'terminal.json'; evidence.write_text('{}\n')
                state = {'tasks': {'ro': {'status':'needs-attention','sessionId':'same', 'activeAttempt':'failed'}}}
                request = dict(locale='ro', sessionId='same', failedAttempt='failed', reason='Diagnosed compaction failure',
                               evidence={str(evidence):queue.sha(evidence)}, launchOverrides={'model':'other'})
                file = inbox/'repair.json'; file.write_text(json.dumps(request))
                with self.assertRaisesRegex(ValueError, 'Unsupported launch override'):
                    queue.apply_repair_requests(state, ['ro'])
                self.assertTrue(file.exists())
                self.assertEqual(state['tasks']['ro']['status'], 'needs-attention')
                self.assertNotIn('launchOverrides', state['tasks']['ro'])
                request['launchOverrides'] = {'autoCompactTokenLimit':90000}
                file.write_text(json.dumps(request))
                queue.apply_repair_requests(state, ['ro'])
                self.assertFalse(file.exists())
                self.assertTrue((queue.RUN/'consumed-repairs/repair.json').exists())
                self.assertEqual(state['tasks']['ro']['launchOverrides'], request['launchOverrides'])
                self.assertTrue(state['tasks']['ro']['repairPending'])
        finally:
            queue.RUN = saved_run

if __name__ == '__main__':
    unittest.main()
