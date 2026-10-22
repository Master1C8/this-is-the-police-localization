#!/usr/bin/env python3
"""Bounded metadata accounting for an execution revision; never generates wording."""
import argparse,datetime,hashlib,importlib.util,json,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];RUN=ROOT/'localization/multilingual'
sys.path.insert(0,str(ROOT/'scripts'))
spec=importlib.util.spec_from_file_location('queue',ROOT/'scripts/localization-cli.py');queue=importlib.util.module_from_spec(spec);spec.loader.exec_module(queue)
def read(p):return json.loads(p.read_text())
def main():
 p=argparse.ArgumentParser();p.add_argument('--output',type=Path,required=True);args=p.parse_args()
 e=read(RUN/'execution.json');sources={x['id']:x['source'] for x in map(json.loads,(RUN/'source.en.jsonl').open())};result={}
 for locale,t in e['tasks'].items():
  launches=[]
  for f in sorted((RUN/'locales'/locale/'attempts').glob('*/launch.json')):
   d=read(f)
   if 'model_auto_compact_token_limit=60000' in d['command']:launches.append((f,d))
  if not launches:continue
  f,launch=launches[0];context=read(f.with_name('context.json'));before=context['progress']['translatedDistinctKeys'];progress=read(RUN/'locales'/locale/'progress.json')
  count=0;words=0;keys=0;accepted=0
  for b in progress.get('batches',[]):
   path=Path(b['path']);assert hashlib.sha256(path.read_bytes()).hexdigest()==b['sha256']
   values=read(path);previous=count;count+=len(values)
   if count<=before:continue
   assert previous>=before,'Baseline must fall on an exact committed batch boundary'
   words+=sum(len(sources[k].split()) for k in values);keys+=len(values);accepted+=1
  sid=t.get('sessionId')
  events=f.with_name('events.jsonl')
  if events.exists():
   for line in events.open():
    if line.endswith('\n'):
     event=json.loads(line)
     if event.get('type')=='thread.started':
      if sid and sid!=event['thread_id']:raise ValueError('Wrong session identity')
      sid=event['thread_id'];break
  now=queue.session_usage(sid) if sid else None;usage=queue.usage_delta(launch['sessionUsageBefore'],now)
  result[locale]={'status':t['status'],'model':launch['model'],'reasoning':launch['reasoning'],'baselineAttempt':str(f.parent),'baselineKeys':before,'newCommittedKeys':keys,'newCommittedSourceWords':words,'newAcceptedBatches':accepted,'recoveredUncommittedFilesAtBaseline':context['uncommittedBatchFiles'],'progressPercent':progress['translationPercent'],'usage':usage,'movingTotalTokensPer1000SourceWords':usage['total_tokens']/words*1000 if words and usage else None,'movingUncachedInputPer1000SourceWords':(usage['input_tokens']-usage['cached_input_tokens'])/words*1000 if words and usage else None}
 report={'measuredAt':datetime.datetime.now(datetime.timezone.utc).isoformat(),'executionVersion':e.get('executionVersion'),'locales':result,'limits':'Own-session cumulative deltas only, cache included in input and reasoning included in output. Live measurements include unfinished work and compaction. Different source passages/phases are not a controlled same-input model benchmark. Coordinator tokens are mixed/unknown; unmeasured reporting tail and platform overhead excluded.'}
 args.output.write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n')
 for k,v in result.items():print(k,v['status'],v['newCommittedKeys'],'keys',v['newAcceptedBatches'],'batches',v['usage'])
if __name__=='__main__':main()
