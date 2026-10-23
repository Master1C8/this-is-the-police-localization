#!/usr/bin/env python3
"""Deterministic reconciliation guards; no model-quality or runtime claim."""
import copy
import importlib.util
from pathlib import Path
import unittest
import contextlib
import io
import json
import tempfile
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('reconciliation', Path(__file__).with_name('reconcile-editorial-rejections.py'))
M = importlib.util.module_from_spec(spec)
spec.loader.exec_module(M)


class ReconciliationTests(unittest.TestCase):
    def setUp(self):
        self.original = {'status': 'findings', 'findings': [
            {'id': 'a', 'before': 'old', 'after': 'new', 'reason': 'claimed mandatory rule'},
            {'id': 'b', 'before': 'x', 'after': 'y', 'reason': 'unrelated objective error'}],
            'reviewedUids': ['t/1', 't/2'], 'regressionChecks': {'R01': {'result': 'passed'}}}
        self.adjudication = {'findings': [dict(self.original['findings'][0], decision='proposed-reject')]}
        self.decision = {'decisions': [{'id': 'a', 'decision': 'withdraw', 'reason': 'Both forms permitted', 'evidence': ['official grammar section']}],
                         'reviewedUids': ['t/1']}

    def test_withdraw_only_disputed_finding_and_preserve_original_evidence(self):
        before = copy.deepcopy(self.original)
        result = M.reconciled_review(self.original, self.adjudication, self.decision, ['t/1'])
        self.assertEqual(result['findings'], [self.original['findings'][1]])
        self.assertEqual(result['reviewedUids'], before['reviewedUids'])
        self.assertEqual(result['regressionChecks'], before['regressionChecks'])
        self.assertEqual(self.original, before)

    def test_retain_is_supported_without_silently_clearing_finding(self):
        self.decision['decisions'][0]['decision'] = 'retain'
        self.assertEqual(M.reconciled_review(self.original, self.adjudication, self.decision, ['t/1']), self.original)

    def test_author_cannot_substitute_finding_text(self):
        self.adjudication['findings'][0]['after'] = 'different'
        with self.assertRaisesRegex(ValueError, 'substituted'):
            M.reconciled_review(self.original, self.adjudication, self.decision, ['t/1'])

    def test_missing_or_extra_or_duplicate_reads_rejected_at_exact_scope_boundary(self):
        for reads in [[], ['t/1', 't/2'], ['t/1', 't/1']]:
            with self.subTest(reads=reads):
                self.decision['reviewedUids'] = reads
                with self.assertRaisesRegex(ValueError, 'every exact disputed occurrence'):
                    M.reconciled_review(self.original, self.adjudication, self.decision, ['t/1'])

    def test_unrelated_or_missing_or_duplicate_decision_rejected(self):
        for choices in [[], [dict(self.decision['decisions'][0], id='b')], self.decision['decisions'] * 2]:
            with self.subTest(choices=choices):
                decision = dict(self.decision, decisions=choices)
                with self.assertRaisesRegex(ValueError, 'every exact disputed occurrence'):
                    M.reconciled_review(self.original, self.adjudication, decision, ['t/1'])

    def test_decision_requires_evidence_reason_and_explicit_disposition(self):
        for key, value in [('evidence', []), ('reason', ''), ('decision', 'accept-author')]:
            with self.subTest(key=key):
                decision = copy.deepcopy(self.decision)
                decision['decisions'][0][key] = value
                with self.assertRaisesRegex(ValueError, 'explicit evidence'):
                    M.reconciled_review(self.original, self.adjudication, decision, ['t/1'])

    def finish_fixture(self, base):
        directory = base / 'locales/uk'
        attempt = directory / 'reconciliations/0001'
        attempt.mkdir(parents=True)
        write = M.M.write
        review = directory / 'independent-review.json'
        adjudication = directory / 'adjudication.json'
        current = directory / 'independent-input.json'
        request = directory / 'repair-request.json'
        write(review, self.original)
        write(adjudication, self.adjudication)
        write(current, {'files': {}, 'candidate': 'untouched'})
        write(request, {'oldRequest': True})
        checkpoint = directory / 'checkpoint.json'
        files = {str(p): M.M.sha(p) for p in [review, adjudication, current, request]}
        write(checkpoint, {'files': files})
        write(attempt / 'inputs.json', {'originalReview': str(review), 'adjudication': str(adjudication),
            'reviewedUids': ['t/1'], 'files': files, 'checkpointManifest': str(checkpoint), 'checkpointManifestSha256': M.M.sha(checkpoint)})
        write(attempt / 'decision.json', self.decision)
        usage = {k: 0 for k in ['input_tokens', 'cached_input_tokens', 'output_tokens', 'reasoning_output_tokens']}
        write(attempt / 'launch.json', {'sessionId': 'reviewer', 'usageBefore': usage, 'inputsSha256': M.M.sha(attempt / 'inputs.json')})
        write(attempt / 'process.json', {'pid': 123})
        (attempt / 'events.jsonl').write_text(json.dumps({'type': 'thread.started', 'thread_id': 'reviewer'}) + '\n' + json.dumps({'type': 'turn.completed'}) + '\n')
        write(base / 'state.json', {'pid': None, 'globalActive': 0, 'tasks': {'uk': {
            'locale': 'uk', 'phase': 'correction', 'status': 'needs-attention', 'error': 'dispute',
            'sessions': {'semantic': 'author', 'independent': 'reviewer'}}}, 'attempts': [],
            'alerts': [{'locale': 'uk', 'reason': 'dispute'}]})
        return attempt, request, review, usage

    def test_finish_queues_only_narrowed_findings_and_accounts_once(self):
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            attempt, request, review, usage = self.finish_fixture(base)
            with patch.object(M, 'BASE', base), patch.object(M.M, 'BASE', base), \
                 patch.object(M.M, 'process_exited', return_value=True), \
                 patch.object(M.M, 'audit_events', return_value=[]), patch.object(M.M, 'usage', return_value=usage), \
                 contextlib.redirect_stdout(io.StringIO()):
                M.finish('uk')
            state = M.M.read(base / 'state.json')
            self.assertEqual(state['tasks']['uk']['status'], 'queued')
            self.assertEqual(state['tasks']['uk']['repairFindingCount'], 1)
            self.assertEqual(state['alerts'], [])
            self.assertEqual(len(state['attempts']), 1)
            self.assertEqual(M.M.read(review), self.original)
            self.assertEqual(M.M.read(attempt / 'repair-request.before.json'), {'oldRequest': True})

    def test_failure_between_request_and_state_is_explicit_and_retry_rejects_changed_input(self):
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            attempt, request, review, usage = self.finish_fixture(base)
            original_state = (base / 'state.json').read_bytes()
            real_write = M.M.write
            def fail_state(path, value):
                if Path(path) == base / 'state.json':
                    raise OSError('injected state publication failure')
                real_write(path, value)
            with patch.object(M, 'BASE', base), patch.object(M.M, 'BASE', base), \
                 patch.object(M.M, 'process_exited', return_value=True), \
                 patch.object(M.M, 'audit_events', return_value=[]), patch.object(M.M, 'usage', return_value=usage):
                with patch.object(M.M, 'write', side_effect=fail_state):
                    with self.assertRaisesRegex(OSError, 'injected state publication'):
                        M.finish('uk')
                self.assertEqual((base / 'state.json').read_bytes(), original_state)
                self.assertTrue((attempt / 'superseding-review.json').exists())
                self.assertNotEqual(M.M.read(request), {'oldRequest': True})
                self.assertFalse((attempt / 'receipt.json').exists())
                self.assertEqual(M.M.read(review), self.original)
                with self.assertRaisesRegex(ValueError, 'Reconciliation input changed'):
                    M.finish('uk')


if __name__ == '__main__':
    unittest.main()
