#!/usr/bin/env python3
"""Mechanical fixture tests; no linguistic translation or runtime claim."""
import hashlib
import importlib.util
import json
from pathlib import Path
import shutil
import sys
import tempfile
import unittest

SCRIPTS = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPTS))
spec = importlib.util.spec_from_file_location('assembler', SCRIPTS / 'assemble-locale-draft.py')
assembler = importlib.util.module_from_spec(spec)
spec.loader.exec_module(assembler)

class DraftTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix='police-locale-test-')
        self.run = Path(self.temp.name)
        self.directory = self.run / 'locales/ko'
        (self.directory / 'batches').mkdir(parents=True)
        self.rows = [dict(uid='sample/1', ordinal=1, id='sample', source='Fixture {0}', target=None, protectedTokens=['{0}']),
                     dict(uid='sample/2', ordinal=2, id='empty', source='', target=None, protectedTokens=[]),
                     dict(uid='sample/3', ordinal=3, id='credit', source='Credit', target=None, protectedTokens=[])]
        (self.run / 'source.en.jsonl').write_text(''.join(json.dumps(r)+'\n' for r in self.rows))
        self.save(self.run / 'preserve.json', {'sample/3': 'Credit'})
        self.save(self.directory / 'glossary.json', {})
        self.save(self.run / 'manifest.json', {'locales':['ko'], 'fingerprints':{}, 'sourceInputs':[], 'acceptance':{'source':'fixture'}})

    def tearDown(self):
        self.temp.cleanup()

    def save(self, path, value):
        path.write_text(json.dumps(value)+'\n')

    def batch(self, target='Fixture {0}', ids=None, reason=True):
        file = self.directory / 'batches/0001.targets.json'
        self.save(file, {'sample': target})
        self.save(file.with_name('0001.review.json'), {'locale':'ko', 'targetsSha256':assembler.sha(file),
                  'status':'translated-edited', 'reviewedIds':ids if ids is not None else ['sample'],
                  'findings':[], 'unchangedReasons':{'sample':'Intentionally unchanged test fixture'} if reason else {}})

    def test_commit_and_replay(self):
        self.batch()
        assembler.assemble(self.run,'ko')
        first = (self.directory / 'progress.json').read_bytes()
        progress = json.loads(first)
        self.assertEqual((progress['translatedDistinctKeys'],progress['totalTranslatableDistinctKeys'],progress['translationPercent']), (1,1,100))
        draft = [json.loads(r) for r in Path(progress['draftFile']).read_text().splitlines()]
        self.assertEqual([r['target'] for r in draft], ['Fixture {0}','','Credit'])
        assembler.assemble(self.run,'ko')
        self.assertEqual((self.directory / 'progress.json').read_bytes(), first)

    def test_intended_token_rejection(self):
        self.batch('Fixture')
        with self.assertRaisesRegex(ValueError,'Protected token mismatch'):
            assembler.assemble(self.run,'ko')
        self.assertFalse((self.directory / 'progress.json').exists())

    def test_unreviewed_and_unchanged(self):
        self.batch(ids=[])
        with self.assertRaisesRegex(ValueError,'Incomplete review'):
            assembler.assemble(self.run,'ko')
        self.batch(reason=False)
        with self.assertRaisesRegex(ValueError,'Unexplained unchanged'):
            assembler.assemble(self.run,'ko')

    def test_failure_during_generation_keeps_prior_commit(self):
        assembler.assemble(self.run,'ko')
        first = (self.directory / 'progress.json').read_bytes()
        self.batch()
        original = Path.write_text
        def fail(path, content, *args, **kwargs):
            if path.name == 'text.ko.translated.jsonl':
                raise OSError('fixture interrupted second output')
            return original(path, content, *args, **kwargs)
        from unittest.mock import patch
        with patch.object(Path,'write_text',fail):
            with self.assertRaisesRegex(OSError,'second output'):
                assembler.assemble(self.run,'ko')
        self.assertEqual((self.directory / 'progress.json').read_bytes(), first)
        assembler.assemble(self.run,'ko')
        progress=json.loads((self.directory / 'progress.json').read_text())
        self.assertEqual(progress['translationPercent'],100)

if __name__ == '__main__':
    unittest.main()
