#!/usr/bin/env python3
"""Offline supervisor checks: detection/accounting only, no model or process termination."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('monitor', Path(__file__).with_name('monitor-localization.py'))
monitor = importlib.util.module_from_spec(spec)
spec.loader.exec_module(monitor)

class MonitorTests(unittest.TestCase):
    def test_boundary_samples_do_not_charge_next_unfinished_packet(self):
        item=dict(previous=None,reference=None,referencesByCohort={},cohortTransitions=[],windows=[],consecutiveHighWindows=0)
        def point(words,batches,total):
            return dict(at='fixture',words=words,batches=batches,cohort='ordinary',usage=dict(input_tokens=total,cached_input_tokens=total//2,output_tokens=1000*batches))
        monitor.consume_boundary(item,point(0,0,0))
        monitor.consume_boundary(item,point(4000,3,100000))
        self.assertEqual(len(item['windows']),1)
        # A live request may consume far more, but without a new commit sample it
        # never enters this API/window. Identical boundary input is not progress.
        self.assertIsNone(monitor.consume_boundary(item,point(4000,3,900000)))
        self.assertEqual(item['previous']['usage']['input_tokens'],100000)
        for n in range(2,5):
            alert=monitor.consume_boundary(item,point(n*4000,n*3,100000+(n-1)*300000))
        self.assertIsNotNone(alert)
        self.assertEqual(item['consecutiveHighWindows'],3)

    def test_efficiency_hold_capacity_counts_only_existing_languages(self):
        self.assertEqual(monitor.expected_slots({'new':{'status':'queued'},'old':{'status':'queued','sessionId':'own'}},allow_fresh=False),1)

    def test_blocked_fresh_languages_do_not_create_a_false_capacity_deficit(self):
        tasks={'blocked':{'status':'needs-attention'},'new':{'status':'queued'}}
        self.assertEqual(monitor.expected_slots(tasks),0)
        tasks['old']={'status':'queued','sessionId':'own'}
        self.assertEqual(monitor.expected_slots(tasks),1)
        tasks['live']={'status':'running'}
        self.assertEqual(monitor.expected_slots(tasks),2)
        tasks['blocked']['status']='draft-finished-awaiting-editorial'
        self.assertEqual(monitor.expected_slots(tasks),3)

    def test_running_repair_does_not_require_a_new_language_to_fill_slots(self):
        tasks={'repair':{'status':'running','sessionId':'own','repairPending':True},'fresh':{'status':'queued'}}
        self.assertEqual(monitor.expected_slots(tasks),1)
        tasks['repair'].update(status='draft-finished-awaiting-editorial',repairPending=False)
        self.assertEqual(monitor.expected_slots(tasks),1)

    def test_cohort_follows_actual_batch_source_categories(self):
        categories={'INVEST1':{'special/investigation'},'QUEST1':{'special/text-quest'}}
        self.assertEqual(monitor.batch_cohort(['INVEST1'],categories),'special/investigation')
        self.assertEqual(monitor.batch_cohort(['NAME1','NAME2'],categories),'ordinary')
        self.assertEqual(monitor.batch_cohort(['INVEST1','QUEST1'],categories),'mixed')

    def test_cost_window_rejects_cross_cohort_comparison_but_keeps_same_cohort_guard(self):
        before={'words':0,'batches':0,'usage':{'input_tokens':0,'cached_input_tokens':0,'output_tokens':0},'cohort':'special/investigation'}
        after={'words':4000,'batches':6,'usage':{'input_tokens':1200000,'cached_input_tokens':1000000,'output_tokens':20000},'cohort':'ordinary'}
        reference={'tokensPer1000SourceWords':100000,'uncachedInputPer1000SourceWords':10000}
        self.assertIsNone(monitor.cost_window(before,after,reference))
        before['cohort']='ordinary'
        self.assertTrue(monitor.cost_window(before,after,reference)['aboveReference'])

    def test_first_load_allowed_but_resume_and_duplicate_full_reads_rejected(self):
        seen=set()
        self.assertEqual(monitor.rereads('cat /rules/game-localization-audit-workflow.md','fresh',seen),[])
        self.assertTrue(monitor.rereads('cat /rules/game-localization-audit-workflow.md','fresh',seen))
        self.assertTrue(monitor.rereads('cat /rules/SKILL.md','resume',set()))
        self.assertTrue(monitor.rereads('cat /revision/glossaries/zh-TW.json','resume',set()))
        self.assertEqual(monitor.rereads("sed -n '20,35p' /rules/WORKFLOW.md",'resume',set()),[])
        self.assertEqual(monitor.rereads("python3 -c \"print(read_text('glossary.json')[0:100])\"",'resume',set(),100),[])

    def test_registry_output_rejected_but_local_hash_check_allowed(self):
        self.assertTrue(monitor.rereads('cat special-scenes.json','resume',set()))
        self.assertEqual(monitor.rereads("python hash_check.py --file special-scenes.json",'resume',set(),60),[])
        command="/bin/zsh -lc \"python3 - <<'PY'\nnotes=['Refined cat cuddling']\nregistry='special-scenes.json'\nprint({'saved':True})\nPY\""
        self.assertFalse(monitor.shell_cat(command))
        self.assertEqual(monitor.rereads(command,'resume',set(),461),[])
        self.assertTrue(monitor.shell_cat("/bin/zsh -lc 'cat special-scenes.json'"))
        self.assertTrue(monitor.shell_cat("/bin/zsh -lc 'echo checking; cat special-scenes.json'"))
        writer="/bin/zsh -lc \"cat > helper.py <<'PY'\nprint(read_text('glossaries/th.json'))\nPY\""
        self.assertFalse(monitor.shell_cat(writer))
        self.assertEqual(monitor.rereads(writer,'resume',set(),0),[])

    def test_nonoverlapping_normalized_cost_and_cache_subset(self):
        previous={'words':1000,'batches':1,'usage':dict(input_tokens=10000,cached_input_tokens=8000,output_tokens=1000)}
        current={'words':5000,'batches':5,'usage':dict(input_tokens=210000,cached_input_tokens=188000,output_tokens=21000)}
        window=monitor.cost_window(previous,current)
        self.assertEqual(window['tokensPer1000SourceWords'],55000)
        self.assertEqual(window['uncachedInputPer1000SourceWords'],5000)
        reference={'tokensPer1000SourceWords':30000,'uncachedInputPer1000SourceWords':5000}
        self.assertTrue(monitor.cost_window(previous,current,reference)['aboveReference'])
        self.assertIsNone(monitor.cost_window(current,current,reference))

    def test_checkpoint_hold_preserves_outputs_and_never_restarts(self):
        with tempfile.TemporaryDirectory() as temp:
            root=Path(temp)
            (root/'control.json').write_text(json.dumps({'dispatchEnabled':True}))
            target=root/'saved.targets.json';target.write_text('{"fixture":"fixture"}')
            before=target.read_bytes()
            monitor.checkpoint_hold(root,['fixture regression'])
            self.assertFalse(monitor.read(root/'control.json')['dispatchEnabled'])
            self.assertEqual(target.read_bytes(),before)
            first=(root/'monitor-hold.json').read_bytes()
            monitor.checkpoint_hold(root,['fixture repeat'])
            self.assertEqual((root/'monitor-hold.json').read_bytes(),first)

    def test_only_proven_unread_startup_material_can_be_recovered_once(self):
        warning=['Repeated full instruction/glossary read: WORKFLOW.md']
        recovered=set()
        self.assertEqual(monitor.classify_recoveries(warning,'fresh',{'WORKFLOW.md'},recovered),([],['WORKFLOW.md']))
        self.assertEqual(monitor.classify_recoveries(warning,'fresh',{'WORKFLOW.md'},recovered)[0],warning)
        self.assertEqual(monitor.classify_recoveries(warning,'resume',{'WORKFLOW.md'},set())[0],warning)
        self.assertEqual(monitor.classify_recoveries(warning,'fresh',set(),set())[0],warning)

    def test_filtered_lookup_is_not_a_full_glossary_dump(self):
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/'glossary.json'
            values={str(i):{'term':'Fixture term '+str(i),'meaning':'Fixture meaning '+str(i)} for i in range(80)}
            path.write_text(json.dumps(values))
            output='other packet data '*1000+json.dumps({k:values[k] for k in ['1','2','3']})
            command="python3 -c \"d=json.load(open('glossary.json')); print(filtered(d))\""
            self.assertLess(monitor.dump_coverage(path,output),.1)
            self.assertEqual(monitor.rereads(command,'resume',set(),len(output),output,{'glossary.json':path}),[])
            full=json.dumps(values,separators=(',',':'))
            self.assertTrue(monitor.rereads(command,'resume',set(),len(full),full,{'glossary.json':path}))

if __name__=='__main__':
    unittest.main()
