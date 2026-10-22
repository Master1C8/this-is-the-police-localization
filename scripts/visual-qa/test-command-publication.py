#!/usr/bin/env python3
"""Exercise the real filesystem publication boundary, without replacing Unity."""
import importlib.util
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

SOURCE=Path(__file__).resolve().parents[1]/'send-probe-command.py'
spec=importlib.util.spec_from_file_location('probe_sender',SOURCE);sender=importlib.util.module_from_spec(spec);spec.loader.exec_module(sender)

class PublicationTests(unittest.TestCase):
 def test_payload_is_complete_before_first_visibility(self):
  with tempfile.TemporaryDirectory() as folder:
   run=Path(folder);payload='1'*32+'|protocol:state';link=sender.os.link;observed=[]
   def inspect(source,destination):
    self.assertFalse(Path(destination).exists());self.assertEqual(Path(source).read_text(),payload+'\n')
    link(source,destination);observed.append(Path(destination).read_text())
   with patch.object(sender.os,'link',side_effect=inspect):sender.publish_command(run,payload)
   self.assertEqual(observed,[payload+'\n']);self.assertEqual(list(run.glob('*.tmp')),[])
 def test_existing_unresolved_request_is_never_overwritten(self):
  with tempfile.TemporaryDirectory() as folder:
   run=Path(folder);request=run/'qa-command.txt';request.write_text('original pending request')
   with self.assertRaises(FileExistsError):sender.publish_command(run,'2'*32+'|protocol:state')
   self.assertEqual(request.read_text(),'original pending request');self.assertEqual(list(run.glob('*.tmp')),[])
 def test_legacy_visible_empty_file_reproduces_reported_boundary(self):
  with tempfile.TemporaryDirectory() as folder:
   run=Path(folder);request=run/'qa-command.txt'
   with request.open('x') as stream:
    # This is the actual old producer boundary: Unity can see and consume an
    # empty request before Python closes/flushed its buffered writer.
    self.assertEqual(request.read_bytes(),b'');stream.write('payload\n')
   self.assertEqual(request.read_text(),'payload\n')

if __name__=='__main__':unittest.main()
