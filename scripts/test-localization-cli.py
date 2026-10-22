#!/usr/bin/env python3
"""Offline orchestration regressions. Fake CLI replaces inference, not the real model/session engine."""
import importlib.util
import json
import hashlib
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import uuid

SCRIPTS = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPTS))
spec = importlib.util.spec_from_file_location('runner', SCRIPTS / 'localization-cli.py')
runner = importlib.util.module_from_spec(spec)
spec.loader.exec_module(runner)
import localization_context

FAKE = r'''#!/usr/bin/env python3
import sys,json,time,os,hashlib,uuid
from pathlib import Path
args=sys.argv[1:];prompt=sys.stdin.read()
attempt=Path(args[args.index('-o')+1]).parent;directory=attempt.parents[1];run=attempt.parents[3]
progress=json.loads((directory/'progress.json').read_text())
resuming='resume' in args
session=args[args.index('resume')+1] if resuming else str(uuid.uuid4())
if resuming:
 assert progress['rememberedSession']==session, 'own prior context/session was lost'
if (run/'wrong-session').exists():session=str(uuid.uuid4())
print(json.dumps({'type':'thread.started','thread_id':session}),flush=True)
print(json.dumps({'type':'turn.started'}),flush=True)
slots=run/'slots';slots.mkdir(exist_ok=True);slot=slots/str(os.getpid());slot.write_text('running')
if (run/'six-lane-test').exists():
 for _ in range(100):
  if len(list(slots.iterdir()))>=6:(run/'observed-six').write_text('six simultaneous fake CLI children')
  if (run/'observed-six').exists():break
  time.sleep(.02)
 assert (run/'observed-six').exists(), 'six lanes never overlapped'
time.sleep(.05)
progress['translatedDistinctKeys']+=1;progress['rememberedSession']=session
tmp=directory/'progress.tmp';tmp.write_text(json.dumps(progress));tmp.replace(directory/'progress.json')
if (run/'hold-once').exists() and progress['translatedDistinctKeys']==1:
 try:
  with (run/'hold-triggered').open('x'):pass
  tmp=run/'control.fixture.tmp';tmp.write_text(json.dumps({'dispatchEnabled':False}));tmp.replace(run/'control.json')
 except FileExistsError:pass
(directory/'turn-result.json').write_text(json.dumps({'status':'continue','reason':'fixture context limit',
 'contextSha256':hashlib.sha256((attempt/'context.json').read_bytes()).hexdigest()}))
print(json.dumps({'type':'turn.completed','usage':{'input_tokens':100,'cached_input_tokens':50,'output_tokens':10}}),flush=True)
slot.unlink()
'''

class RunnerTests(unittest.TestCase):
    def test_restricted_inventory_accepts_only_proven_absence(self):
        import subprocess
        result = subprocess.CompletedProcess([], 1, '', 'Operation not permitted')
        with patch.object(runner.subprocess, 'run', return_value=result):
            with patch.object(runner.os, 'kill', side_effect=ProcessLookupError):
                self.assertEqual(runner.reconcile_owned_processes([123,456]), {})
            with patch.object(runner.os, 'kill', return_value=None):
                with self.assertRaisesRegex(ValueError, 'still exists'):
                    runner.reconcile_owned_processes([123])
            with patch.object(runner.os, 'kill', side_effect=PermissionError):
                with self.assertRaisesRegex(ValueError, 'Cannot establish absence'):
                    runner.reconcile_owned_processes([123])

    def test_inventory_spawn_denial_still_requires_proven_absence(self):
        with patch.object(runner.subprocess, 'run', side_effect=PermissionError):
            with patch.object(runner.os, 'kill', side_effect=ProcessLookupError):
                self.assertEqual(runner.reconcile_owned_processes([123]), {})
            with patch.object(runner.os, 'kill', return_value=None):
                with self.assertRaisesRegex(ValueError, 'still exists'):
                    runner.reconcile_owned_processes([123])

    def test_image_budget_preserves_whole_case_without_loading_99_images(self):
        self.assertTrue(localization_context.fits_image_budget(0,30))
        self.assertTrue(localization_context.fits_image_budget(9,12))
        self.assertFalse(localization_context.fits_image_budget(21,10))
        self.assertTrue(localization_context.fits_image_budget(24,0))

    def test_investigation_bindings_keep_every_image_and_reject_changed_bytes(self):
        with tempfile.TemporaryDirectory() as temp:
            root=Path(temp); image=root/'original.png';image.write_bytes(b'original fixture bytes')
            source=root/'map.json';record=dict(databaseRecord={'CorrectOrder':[2,1],'Arrests':[{'ActualOffenders':[1]}]},images={'frame01':dict(png=str(image),pngSha256=runner.sha(image),sprite={'raw':'omitted'}),'main':dict(png=str(image),pngSha256=runner.sha(image))})
            runner.write(source,dict(investigations={'INVEST1':record,'OTHER':record}))
            packet=dict(cases=[{'caseId':'investigation/INVEST1','category':'investigation'}],technicalSupplements=[dict(kind='investigation-resource-map',path=str(source),sha256=runner.sha(source))])
            result=localization_context.investigation_bindings(packet)
            self.assertEqual(list(result),['INVEST1'])
            self.assertEqual(result['INVEST1']['databaseRecord'],record['databaseRecord'])
            self.assertEqual(set(result['INVEST1']['images']),set(record['images']))
            self.assertNotIn('sprite',result['INVEST1']['images']['frame01'])
            image.write_bytes(b'changed')
            with self.assertRaisesRegex(ValueError,'Original image changed'):localization_context.investigation_bindings(packet)

    def test_owner_efficiency_probe_bars_fresh_but_resumes_started_language(self):
        tasks={'fresh':{'status':'queued'},'started':{'status':'dispatch-held','sessionId':'own'}}
        self.assertEqual(runner.select_locale(list(tasks),tasks,set(),allow_fresh=False),'started')
        self.assertIsNone(runner.select_locale(list(tasks),tasks,{'started'},allow_fresh=False))
        self.assertEqual(runner.select_locale(list(tasks),tasks,{'started'},allow_fresh=True),'fresh')

    def test_packet_view_retains_full_source_and_interns_exact_contracts(self):
        contract=dict(observedBehavior='Complete exact behavior',invariant='Keep fixture controls',adaptationRoute='Exact adaptation',acceptanceScenarios=['positive','negative'])
        value=dict(locale='ko',cases=[dict(caseId=str(i),sourceUids=['row/'+str(i)],**contract) for i in range(16)],sourceRows=[dict(uid='row/'+str(i),id='K'+str(i),source='Full multiline\nsource '+str(i),ordinal=i,target=None,existingTarget=None,protectedTokens=['{x}']) for i in range(16)])
        visible=localization_context.packet_view(value)
        lines=[json.loads(line) for line in visible.splitlines()]
        contracts={line['ref']:{k:v for k,v in line.items() if k not in ['kind','ref']} for line in lines if line['kind']=='contract'}
        cases=[dict({k:v for k,v in line.items() if k not in ['kind','contract']},**contracts[line['contract']]) for line in lines if line['kind']=='case']
        self.assertEqual(cases,value['cases'])
        self.assertEqual([{k:x[k] for k in ['uid','id','source','protectedTokens']} for x in lines if x['kind']=='source'],[{k:x[k] for k in ['uid','id','source','protectedTokens']} for x in value['sourceRows']])
        self.assertEqual(visible.count('Complete exact behavior'),1)
        self.assertLess(len(visible),len(json.dumps(value)))

    def test_live_adoptions_take_slots_before_any_new_request(self):
        tasks={'queued-first':{'status':'queued'},'already-live':{'status':'queued','adoptFrom':{'pid':123}}}
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'already-live')
        self.assertEqual(runner.select_locale(list(tasks),tasks,{'already-live'}),'queued-first')
    def test_blocker_never_starts_a_new_language(self):
        tasks={'broken':{'status':'needs-attention','sessionId':'old'},'new':{'status':'queued'},'started':{'status':'queued','sessionId':'own'}}
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'started')
        self.assertIsNone(runner.select_locale(list(tasks),tasks,{'started'}))
        tasks['live']={'status':'queued','adoptFrom':{'pid':123}}
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'live')
        tasks['broken']['status']='draft-finished-awaiting-editorial';tasks.pop('live')
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'new')

    def test_interrogation_packet_closes_actual_gang_pack_boundary(self):
        cases=[{'caseId':'interrogation/INTERQ%04d'%i,'category':'interrogation'} for i in range(36,42)]
        items=[{'Id':'INTERQ%04d'%i,'GangId':'GANG0006','PackIndex':3 if i<=40 else 4} for i in range(36,42)]
        complete=localization_context.complete_interrogation_packs(cases[:3],cases,items)
        self.assertEqual([c['caseId'] for c in complete],[c['caseId'] for c in cases[:5]])
        with self.assertRaisesRegex(ValueError,'unregistered source members'):
            localization_context.complete_interrogation_packs(cases[:3],cases[:3],items)

    def test_prioritize_started_repairs_without_displacing_live_requests(self):
        tasks={'old':{'status':'queued','sessionId':'own'},'repair':{'status':'queued','sessionId':'other','repairPriority':0},'fresh':{'status':'queued'},'blocked':{'status':'needs-attention'}}
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'repair')
        tasks['old']['adoptFrom']={'pid':123}
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'old')
        self.assertIsNone(runner.select_locale(list(tasks),tasks,{'old','repair'}))

    def test_queued_or_running_repairs_keep_fresh_languages_closed(self):
        tasks={'repair':{'status':'running','sessionId':'own','repairPending':True},'fresh':{'status':'queued'}}
        self.assertIsNone(runner.select_locale(list(tasks),tasks,{'repair'}))
        tasks['repair']['status']='queued'
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'repair')
        tasks['repair'].update(status='draft-finished-awaiting-editorial',repairPending=False)
        self.assertEqual(runner.select_locale(list(tasks),tasks,set()),'fresh')

    def test_repair_release_requires_new_verified_commit_in_same_session(self):
        with tempfile.TemporaryDirectory() as temp:
            run=Path(temp);directory=run/'locales/x';directory.mkdir(parents=True)
            attempt=directory/'attempts/1';attempt.mkdir(parents=True)
            target=directory/'batch.targets.json';review=directory/'batch.review.json'
            target.write_text('{"A":"one","B":"two"}');review.write_text('{}')
            artifact=directory/'derived.json';artifact.write_text('{}')
            progress={'translatedDistinctKeys':1,'batches':[{'path':str(target),'sha256':runner.sha(target),'reviewSha256':runner.sha(review)}],
                      'artifactHashes':{str(artifact):runner.sha(artifact)}}
            runner.write(directory/'progress.json',progress)
            runner.write(attempt/'launch.json',{'sessionId':'own','mode':'resume'})
            task={'status':'running','sessionId':'own','activeAttempt':str(attempt),'repairPending':True,
                  'repairCheckpoint':{'sessionId':'own','baselineKeys':1}}
            state={'tasks':{'x':task,'fresh':{'status':'queued'}}}
            with patch.object(runner,'RUN',run):
                self.assertEqual(runner.resolve_checkpoint_repairs(state),[])
                self.assertTrue(task['repairPending'])
                progress['translatedDistinctKeys']=2;runner.write(directory/'progress.json',progress)
                artifact.write_text('damaged')
                self.assertEqual(runner.resolve_checkpoint_repairs(state),[])
                self.assertTrue(task['repairPending'])
                artifact.write_text('{}')
                runner.write(attempt/'launch.json',{'sessionId':'wrong','mode':'resume'})
                with self.assertRaisesRegex(RuntimeError,'launch/session mismatch'):
                    runner.resolve_checkpoint_repairs(state)
                self.assertTrue(task['repairPending'])
                runner.write(attempt/'launch.json',{'sessionId':'own','mode':'resume'})
                self.assertEqual(runner.resolve_checkpoint_repairs(state),['x'])
                self.assertFalse(task['repairPending'])
                self.assertEqual(task['repairCheckpointResolved']['translatedKeys'],2)
                self.assertEqual(runner.select_locale(list(state['tasks']),state['tasks'],{'x'}),'fresh')

    def test_packet_is_bounded_and_declared_but_unsaved_case_stays_pending(self):
        with tempfile.TemporaryDirectory() as temp:
            run=Path(temp);directory=run/'locales/ko';(directory/'batches').mkdir(parents=True)
            runner.write(run/'manifest.json',{'locales':['ko']})
            rows=[dict(uid='row/'+str(i),id='FIXTURE'+str(i),source='Fixture '+str(i),target=None,ordinal=i,protectedTokens=[]) for i in range(3)]
            (run/'source.en.jsonl').write_text(''.join(json.dumps(row)+'\n' for row in rows))
            cases=[{'caseId':'case/'+str(i),'category':'fixture','sourceOccurrences':[{'uid':row['uid'],'id':row['id'],'sourceSha256':hashlib.sha256(row['source'].encode()).hexdigest()}]} for i,row in enumerate(rows)]
            runner.write(run/'special-scenes.json',{'cases':cases})
            runner.write(run/'preserve.json',{})
            runner.write(directory/'progress.json',{'translatedDistinctKeys':0,'batches':[]})
            runner.write(directory/'special-scene-decisions.json',{'registrySha256':runner.sha(run/'special-scenes.json'),'cases':[{'caseId':'case/0','status':'declared'}]})
            runner.write(directory/'batches/0001.targets.json',{'FIXTURE0':'Fixture 0'})
            packet=localization_context.packet(run,'ko',case_limit=1)
            self.assertEqual(len(packet['cases']),1)
            self.assertEqual(packet['cases'][0]['caseId'],'case/0')
            self.assertEqual([r['uid'] for r in packet['sourceRows']],['row/0'])
            self.assertEqual(packet['pendingCaseCount'],3)
            self.assertEqual(len(packet['uncommittedBatchFiles']),1)
            self.assertEqual(packet['phase'],'special-scene-preparation')
            with self.assertRaisesRegex(ValueError,'limits out of bounds'):
                localization_context.packet(run,'ko',case_limit=439)
            cases[0]['sourceOccurrences'][0]['sourceSha256']='wrong'
            runner.write(run/'special-scenes.json',{'cases':cases})
            runner.write(directory/'special-scene-decisions.json',{})
            with self.assertRaisesRegex(ValueError,'binding differs'):
                localization_context.packet(run,'ko')

    def test_exact_session_command_and_small_continuation(self):
        with tempfile.TemporaryDirectory() as temp:
            directory=Path(temp);context=directory/'context.json';context.write_text('{}')
            session=str(uuid.uuid4())
            command=runner.command_for(directory, session)
            self.assertEqual(command[command.index('resume')+1],session)
            self.assertNotIn('--last',command)
            self.assertIn('model_auto_compact_token_limit=60000',command)
            self.assertNotIn('resume',runner.command_for(directory))
            continuation=runner.continuation_prompt('ko',context)
            self.assertNotIn('Read mandatory instructions ONCE',continuation)
            self.assertNotIn('sitefor-mods.md',continuation)
            self.assertIn('MULTIPLE coherent packets',continuation)
            bootstrap=runner.bootstrap_prompt('ko',context)
            self.assertIn('required sources have NOT yet been read',bootstrap)
            self.assertIn('Display the packet ONCE',bootstrap)

    def test_ordinary_packet_batches_short_ui_and_keeps_numeric_scene_whole(self):
        with tempfile.TemporaryDirectory() as temp:
            run=Path(temp);directory=run/'locales/ko';(directory/'batches').mkdir(parents=True)
            runner.write(run/'manifest.json',{'locales':['ko']})
            rows=[dict(uid='row/'+str(i),id='LabelName'+chr(65+i),source='Short label') for i in range(60)]
            rows += [dict(uid='scene/'+str(i),id='CRIME0001_'+str(i),source='Scene context') for i in range(4)]
            rows += [dict(uid='next/'+str(i),id='CRIME0002_'+str(i),source='Next scene') for i in range(4)]
            (run/'source.en.jsonl').write_text(''.join(json.dumps(row)+'\n' for row in rows))
            runner.write(run/'special-scenes.json',{'cases':[]});runner.write(run/'preserve.json',{})
            runner.write(directory/'progress.json',{'translatedDistinctKeys':0,'batches':[]})
            decisions=directory/'special-scene-decisions.json';runner.write(decisions,{'cases':[]})
            runner.write(directory/'special-scene-gate.json',{'status':'wording-reviewed','registrySha256':runner.sha(run/'special-scenes.json'),'decisionsSha256':runner.sha(decisions),'caseIds':[]})
            packet=localization_context.packet(run,'ko',word_limit=131)
            self.assertEqual(len(packet['sourceRows']),64)
            self.assertEqual(packet['sourceWords'],128)
            self.assertEqual([r['id'] for r in packet['sourceRows'][-4:]],[r['id'] for r in rows[60:64]])
            self.assertFalse(any(r['id'].startswith('CRIME0002') for r in packet['sourceRows']))
            runner.write(directory/'special-scene-gate.json',{})
            self.assertEqual(localization_context.packet(run,'ko')['phase'],'special-scene-gate-review')

    def test_frozen_packet_does_not_follow_changed_checkout_supplement(self):
        with tempfile.TemporaryDirectory() as temp:
            run=Path(temp);directory=run/'locales/ko';(directory/'batches').mkdir(parents=True)
            frozen=run/'frozen';frozen.mkdir()
            runner.write(run/'manifest.json',{'locales':['ko']});runner.write(run/'preserve.json',{})
            runner.write(run/'special-scenes.json',{'cases':[]});(run/'source.en.jsonl').write_text('')
            runner.write(directory/'progress.json',{'batches':[]})
            evidence=run/'evidence.json';runner.write(evidence,{'context':'immutable evidence'})
            snapshot={'supplements':[{'kind':'fixture-context','path':str(evidence),'sha256':runner.sha(evidence)}]}
            runner.write(frozen/'technical-context.json',snapshot)
            runner.write(run/'technical-context.json',{'supplements':[{'path':'missing changed checkout input','sha256':'wrong'}]})
            with patch.object(localization_context,'__file__',str(frozen/'localization_context.py')):
                self.assertEqual(localization_context.packet(run,'ko')['technicalSupplements'],snapshot['supplements'])
                runner.write(evidence,{'context':'tampered evidence'})
                with self.assertRaisesRegex(ValueError,'supplement changed'):
                    localization_context.packet(run,'ko')

    def test_repair_request_requires_exact_failed_identity_and_unchanged_evidence(self):
        with tempfile.TemporaryDirectory() as temp:
            run=Path(temp);inbox=run/'repair-requests';inbox.mkdir();evidence=run/'input.json';runner.write(evidence,{'new':'context'})
            state={'tasks':{'ko':{'status':'needs-attention','sessionId':'own-session','activeAttempt':'own-attempt'}}}
            request={'locale':'ko','sessionId':'wrong-session','failedAttempt':'own-attempt','reason':'Material new context','evidence':{str(evidence):runner.sha(evidence)}}
            file=inbox/'one.json';runner.write(file,request)
            with patch.object(runner,'RUN',run):
                with self.assertRaisesRegex(ValueError,'Stale repair request'):
                    runner.apply_repair_requests(state,['ko'])
                self.assertEqual(state['tasks']['ko']['status'],'needs-attention')
                request['sessionId']='own-session';request['evidence'][str(evidence)]='wrong';runner.write(file,request)
                with self.assertRaisesRegex(ValueError,'evidence changed'):
                    runner.apply_repair_requests(state,['ko'])
                self.assertEqual(state['tasks']['ko']['status'],'needs-attention')
                request['evidence'][str(evidence)]=runner.sha(evidence);runner.write(file,request)
                runner.apply_repair_requests(state,['ko'])
                self.assertEqual(state['tasks']['ko']['status'],'queued')
                self.assertTrue((run/'consumed-repairs/one.json').exists())

    def test_runtime_failure_stops_before_inference_and_positive_control(self):
        with tempfile.TemporaryDirectory() as temp:
            absent=str(Path(temp)/'removed-runtime/bin/python')
            with patch.object(runner,'PYTHON',absent), patch.object(runner.subprocess,'run') as probe:
                with self.assertRaisesRegex(ValueError,'runtime missing'):
                    runner.preflight_runtime()
                probe.assert_not_called()
        with patch.object(runner,'PYTHON',sys.executable):
            failed=type('Result',(),{'returncode':1,'stderr':'No module named UnityPy','stdout':''})()
            with patch.object(runner.subprocess,'run',return_value=failed):
                with self.assertRaisesRegex(ValueError,'runtime imports failed.*UnityPy'):
                    runner.preflight_runtime()
            valid=type('Result',(),{'returncode':0,'stderr':'','stdout':'UnityPy=1.25.4 Pillow=11.3.0'})()
            with patch.object(runner.subprocess,'run',return_value=valid):
                self.assertIn('UnityPy=1.25.4',runner.preflight_runtime()['imports'])

    def test_usage_delta_does_not_add_cache_or_prior_session(self):
        before={'input_tokens':1000,'cached_input_tokens':800,'output_tokens':100,'reasoning_output_tokens':20}
        after={'input_tokens':1200,'cached_input_tokens':950,'output_tokens':120,'reasoning_output_tokens':25}
        measured=runner.usage_delta(before,after)
        self.assertEqual(measured,dict(input_tokens=200,cached_input_tokens=150,output_tokens=20,reasoning_output_tokens=5,total_tokens=220))
        self.assertIsNone(runner.usage_delta(after,before))
        self.assertIsNone(runner.usage_delta(None,after))

    def execute_fixture(self, count=6, wrong_session=False, adopt=False, hold=False, wait_once=False):
        temporary=tempfile.TemporaryDirectory(prefix='police-runner-test-')
        self.addCleanup(temporary.cleanup)
        run=Path(temporary.name);revision=run/'revisions/v2';revision.mkdir(parents=True)
        fake=run/'fake-cli';fake.write_text(FAKE);fake.chmod(0o755)
        locales=['fixture'+str(i) for i in range(count)]
        state={'status':'stopped-by-owner','tasks':{}}
        initial={}
        for i,locale in enumerate(locales):
            directory=run/'locales'/locale;(directory/'attempts').mkdir(parents=True)
            session=str(uuid.uuid4()) if i<3 else None
            initial[locale]=session
            runner.write(directory/'progress.json',{'translatedDistinctKeys':0,'totalTranslatableDistinctKeys':2,'rememberedSession':session})
            state['tasks'][locale]={'status':'stopped-by-owner','sessionId':session,'attempts':[]}
        runner.write(run/'execution.json',state)
        runner.write(run/'stop-process-snapshot.json',{'status':'stopped','processes':{}})
        if adopt:
            locale=locales[0];directory=run/'locales'/locale;attempt=directory/'attempts/0001';attempt.mkdir()
            session=initial[locale]
            runner.write(attempt/'context.json',{'progress':{'translatedDistinctKeys':0}})
            runner.write(attempt/'launch.json',{'mode':'resume','sessionId':session,'sessionUsageBefore':dict(input_tokens=0,cached_input_tokens=0,output_tokens=0,reasoning_output_tokens=0)})
            (attempt/'events.jsonl').write_text(json.dumps({'type':'thread.started','thread_id':session})+'\n'+json.dumps({'type':'turn.completed','usage':dict(input_tokens=100,cached_input_tokens=50,output_tokens=10)})+'\n')
            (attempt/'result.txt').write_text('Existing worker completed normally; native exit code unavailable to adopter')
            runner.write(directory/'progress.json',dict(translatedDistinctKeys=1,totalTranslatableDistinctKeys=2,rememberedSession=session))
            runner.write(directory/'turn-result.json',dict(status='continue',reason='fixture existing worker context limit',contextSha256=runner.sha(attempt/'context.json')))
            state['status']='handoff-ready';runner.write(run/'execution.json',state)
            runner.write(run/'coordinator-handoff.json',{'oldCoordinatorPid':99999998,'oldCoordinatorCommand':'verified old coordinator','workers':{locale:{'pid':99999999,'command':'verified existing CLI worker','attempt':str(attempt)}}})
        if count>=6:(run/'six-lane-test').touch()
        if wrong_session:(run/'wrong-session').touch()
        restore=None
        if hold:
            import threading
            (run/'hold-once').touch()
            def restore_dispatch():
                for _ in range(200):
                    if (run/'hold-triggered').exists():
                        threading.Event().wait(.1)
                        path=run/'control.restore.tmp';path.write_text(json.dumps({'dispatchEnabled':True}));path.replace(run/'control.json');return
                    threading.Event().wait(.02)
            restore=threading.Thread(target=restore_dispatch);restore.start()
        def usage(session):
            if not session:return dict(input_tokens=0,cached_input_tokens=0,output_tokens=0,reasoning_output_tokens=0)
            for locale in locales:
                progress=runner.read(run/'locales'/locale/'progress.json')
                if progress['rememberedSession']==session:
                    n=progress['translatedDistinctKeys']
                    return dict(input_tokens=n*100,cached_input_tokens=n*50,output_tokens=n*10,reasoning_output_tokens=0)
        original_select=runner.select_locale
        first_wait=[wait_once]
        def select(*args):
            if first_wait[0]:
                first_wait[0]=False;return None
            return original_select(*args)
        with patch.multiple(runner,RUN=run,ROOT=run,REVISION=revision,CLI=str(fake),PYTHON=sys.executable), \
             patch.object(runner,'verify_revision',return_value={'locales':locales}), \
             patch.object(runner,'reconcile_owned_processes',return_value={}), \
             patch.object(runner.subprocess,'run',return_value=type('Check',(),{'stdout':'fixture assembler boundary replaced','stderr':'','returncode':0})()), \
             patch.object(localization_context,'packet',side_effect=lambda root,locale:{'locale':locale,'phase':'fixture'}), \
             patch.object(runner,'session_usage',side_effect=usage), \
             patch.object(runner,'checkpoint_usage'), \
             patch.object(runner,'select_locale',side_effect=select), \
             patch.object(runner,'process_command',side_effect=['verified existing CLI worker','']), \
             patch('time.sleep',return_value=None):
            runner.resume_queue()
        if restore:restore.join(timeout=5)
        return run,locales,initial

    def test_six_actual_fake_processes_then_resume_same_context(self):
        run,locales,initial=self.execute_fixture()
        self.assertTrue((run/'observed-six').exists())
        state=runner.read(run/'execution.json')
        self.assertEqual(state['status'],'workers-finished-review-required')
        self.assertFalse(runner.read(run/'control.json')['dispatchEnabled'])
        for locale in locales:
            task=state['tasks'][locale]
            self.assertEqual(task['status'],'draft-finished-awaiting-editorial')
            self.assertEqual(len(task['attempts']),2)
            self.assertEqual(task['attempts'][0]['threadId'],task['attempts'][1]['threadId'])
            if initial[locale]:self.assertEqual(task['sessionId'],initial[locale])
            launches=[runner.read(p) for p in sorted((run/'locales'/locale/'attempts').glob('*/launch.json'))]
            self.assertEqual(launches[0]['mode'],'resume' if initial[locale] else 'fresh')
            self.assertEqual(launches[1]['mode'],'resume')
            self.assertEqual(sum(a['usage']['total_tokens'] for a in task['attempts']),220)

    def test_temporarily_ineligible_work_does_not_discard_a_lane(self):
        run,locales,_=self.execute_fixture(count=1,wait_once=True)
        task=runner.read(run/'execution.json')['tasks'][locales[0]]
        self.assertEqual(task['status'],'draft-finished-awaiting-editorial')
        self.assertEqual(runner.read(run/'locales'/locales[0]/'progress.json')['translatedDistinctKeys'],2)

    def test_wrong_session_stops_without_fresh_fallback(self):
        run,locales,_=self.execute_fixture(count=1,wrong_session=True)
        task=runner.read(run/'execution.json')['tasks'][locales[0]]
        self.assertEqual(task['status'],'needs-attention')
        self.assertIn('session identity',task['error'])
        self.assertEqual(len(list((run/'locales'/locales[0]/'attempts').iterdir())),1)

    def test_adopts_existing_work_without_relaunch_or_fabricated_exit(self):
        run,locales,initial=self.execute_fixture(count=1,adopt=True)
        task=runner.read(run/'execution.json')['tasks'][locales[0]]
        self.assertEqual(task['status'],'draft-finished-awaiting-editorial')
        self.assertEqual(len(task['attempts']),2)
        self.assertTrue(task['attempts'][0]['adoptedWorker'])
        self.assertIsNone(task['attempts'][0]['exitCode'])
        self.assertEqual(task['sessionId'],initial[locales[0]])
        second=runner.read(run/'locales'/locales[0]/'attempts/0002/launch.json')
        self.assertEqual(second['mode'],'resume')

    def test_checkpoint_hold_does_not_skip_remaining_locale_queue(self):
        run,locales,_=self.execute_fixture(count=7,hold=True)
        state=runner.read(run/'execution.json')
        self.assertTrue((run/'hold-triggered').exists())
        self.assertTrue(all(state['tasks'][locale]['status']=='draft-finished-awaiting-editorial' for locale in locales))

if __name__=='__main__':
    unittest.main()
