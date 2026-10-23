import json,hashlib,datetime
from pathlib import Path
root=Path.cwd(); out=root/'localization/site-publication/20261024'
keys=['input_tokens','cached_input_tokens','output_tokens','reasoning_output_tokens']
sessions={}; skipped=[]
for launch in sorted((root/'localization/multilingual').glob('**/launch.json')):
 if '/locales/' not in str(launch): continue
 try: meta=json.loads(launch.read_text())
 except Exception: continue
 events=launch.with_name('events.jsonl')
 if not events.exists(): continue
 sid=meta.get('sessionId')
 with events.open('rb') as f:
  head=f.read(65536)
 for line in head.splitlines():
  try: e=json.loads(line)
  except Exception: continue
  if e.get('type')=='thread.started': sid=e['thread_id'];break
 if not sid: skipped.append({'launch':str(launch.relative_to(root)),'reason':'No session identity'});continue
 model=meta.get('model'); baseline=meta.get('sessionUsageBefore',meta.get('usageBefore'))
 if not model or not isinstance(baseline,dict) or 'input_tokens' not in baseline:
  skipped.append({'launch':str(launch.relative_to(root)),'reason':'Missing model or baseline'});continue
 locale=launch.relative_to(root/'localization/multilingual').parts
 locale=locale[locale.index('locales')+1]
 task='editorial-audit' if '/finalization/' in str(launch) else 'game-translation'
 entry=sessions.setdefault(sid,{'model':model,'locale':locale,'taskType':task,'baseline':baseline,'launches':[]})
 assert entry['model']==model and entry['locale']==locale
 assert entry['taskType']==task, 'Cross-category session needs explicit split'
 if baseline['input_tokens']<entry['baseline']['input_tokens']:entry['baseline']=baseline
 entry['launches'].append(str(launch.relative_to(root)))
index={p.stem[-36:]:p for p in (Path.home()/'.codex/sessions').glob('*/*/*/*.jsonl')}
groups={}; receipts=[]
for sid,e in sessions.items():
 p=index.get(sid)
 if not p: skipped.append({'session':sid,'reason':'Session journal unavailable'});continue
 with p.open('rb') as f:
  f.seek(0,2);f.seek(max(0,f.tell()-1048576));tail=f.read()
 latest=None;at=None
 for line in tail.splitlines():
  try:r=json.loads(line)
  except Exception:continue
  payload=r.get('payload',{})
  if r.get('type')=='event_msg' and payload.get('type')=='token_count':
   info=payload.get('info') or {}
   if info.get('total_token_usage'):latest=info['total_token_usage'];at=r.get('timestamp')
 if not latest:skipped.append({'session':sid,'reason':'No final token counter in bounded journal tail'});continue
 delta={k:latest[k]-e['baseline'].get(k,0) for k in keys if k in latest}
 assert all(v>=0 for v in delta.values())
 assert delta['cached_input_tokens']<=delta['input_tokens']
 assert delta.get('reasoning_output_tokens',0)<=delta['output_tokens']
 key=(e['model'],e['locale'],e['taskType'])
 g=groups.setdefault(key,{'usage':dict.fromkeys(keys,0),'sessions':[],'cutoff':at})
 for k,v in delta.items():g['usage'][k]+=v
 g['sessions'].append(sid);g['cutoff']=max(g['cutoff'],at)
 receipts.append({'session':sid,**e,'lastCounterTimestamp':at,'latestCumulative':latest,'measuredDelta':delta,'journalTailSha256':hashlib.sha256(tail).hexdigest()})
records=[]
for (model,locale,task),g in sorted(groups.items()):
 u=g['usage'];records.append({'usageDate':g['cutoff'],'taskType':task,'locale':locale,'task':('Game-text draft translation' if task=='game-translation' else 'Game-text editorial review')+' — measured worker sessions','model':model,'provider':'OpenAI Codex','usageSource':'localization/site-publication/20261024/usage-evidence.json; '+','.join(g['sessions']),'inputTokens':u['input_tokens'],'cachedInputTokens':u['cached_input_tokens'],'outputTokens':u['output_tokens'],'reasoningTokens':u['reasoning_output_tokens'],'notes':'Measured subtotal only. Unique session cumulative counters minus earliest recorded pre-assignment baseline; includes failures/retries. Excludes missing telemetry, glossary work, Russian/coordinator and installer engineering. No actual monetary cost claimed.'})
(out/'model-usage.json').write_text(json.dumps({'schemaVersion':1,'records':records},indent=2)+'\n')
(out/'usage-evidence.json').write_text(json.dumps({'measurementCutoff':datetime.datetime.now(datetime.timezone.utc).isoformat(),'method':'One final cumulative counter per unique worker session minus earliest recorded baseline. No historical milestone snapshots added. Cache and reasoning remain subsets. Exact measured subtotal; not complete project usage.','sessions':receipts,'unmeasured':skipped,'explicitExcludedScopes':['Glossary work','Russian localization and parent/coordinator work','Windows/macOS installer engineering and QA','Upload task and reporting tail']},indent=2)+'\n')
print(json.dumps({'records':len(records),'uniqueMeasuredSessions':len(receipts),'unmeasuredAttempts':len(skipped),'inputTokens':sum(r['inputTokens'] for r in records),'cachedInputTokens':sum(r['cachedInputTokens'] for r in records),'outputTokens':sum(r['outputTokens'] for r in records),'totalTokens':sum(r['inputTokens']+r['outputTokens'] for r in records)},indent=2))
