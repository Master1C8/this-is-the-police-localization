#!/usr/bin/env python3
"""Transfer exact local queue ownership without interrupting existing model requests."""
import datetime,json,os,shutil,signal,subprocess,time
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];RUN=ROOT/'localization/multilingual'
def read(p):return json.loads(p.read_text())
def write(p,d):
 t=p.with_suffix(p.suffix+'.handoff.tmp');t.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n');t.replace(p)
def processes():
 raw=subprocess.check_output(['ps','-axo','pid=,ppid=,command='],text=True)
 return {int(x[0]):(int(x[1]),x[2]) for l in raw.splitlines() if len(x:=l.strip().split(None,2))==3}
def stop_exact(pid,command):
 live=processes()
 if pid not in live:return
 if live[pid][1]!=command:raise ValueError('Process identity changed: '+str(pid))
 os.kill(pid,signal.SIGTERM)
 for _ in range(100):
  current=processes().get(pid)
  if current is None or '<defunct>' in current[1]:return
  if current[1]!=command:raise ValueError('PID reused during handoff')
  time.sleep(.1)
 raise ValueError('Exact observer/coordinator did not exit; no duplicate launched')
def main():
 revision=RUN/'revisions/context-reuse-v18';assert (revision/'revision.json').is_file()
 e=read(RUN/'execution.json');assert e['status']=='running'
 old=e['pid'];live=processes();old_command=live[old][1] if old in live else 'absent in verified current process inventory'
 if old in live:assert str(RUN/'revisions/context-reuse-v17/localization-cli.py')+' resume' in old_command
 m=read(RUN/'monitor.json');mpid=m['pid'];mcommand=live.get(mpid,(None,''))[1]
 if mcommand:assert str(RUN/'monitor-tooling-v11/monitor.py') in mcommand
 # Prevent new dispatch before transferring ownership; current requests remain untouched.
 write(RUN/'control.json',{'dispatchEnabled':False,'reason':'Owner-authorized efficiency repair handoff','updatedAt':datetime.datetime.now(datetime.timezone.utc).isoformat()})
 if mcommand:stop_exact(mpid,mcommand)
 stop_exact(old,old_command)
 e=read(RUN/'execution.json');live=processes();workers={}
 for locale,t in e['tasks'].items():
  if t.get('workerPid'):
   pid=t['workerPid'];attempt=Path(t['activeAttempt']);launch=read(attempt/'launch.json')
   current=live.get(pid)
   if current:
    command=current[1]
    assert launch['command'][0] in command and str(attempt/'result.txt') in command
    assert not launch.get('sessionId') or launch['sessionId'] in command
   else:
    # No live native request remains. Let the coordinator ledger the interrupted
    # interval as failed/unknown-exit; never retry it or credit an absent result.
    command=' '.join(launch['command'])
   workers[locale]={'pid':pid,'command':command,'attempt':str(attempt),'sessionId':t.get('sessionId')}
 stamp='before-v18'
 for name in ['execution.json','coordinator-handoff.json','monitor.json','monitor-hold.json']:
  p=RUN/name
  if p.exists() and not p.with_name(p.stem+'.'+stamp+p.suffix).exists():shutil.copy2(p,p.with_name(p.stem+'.'+stamp+p.suffix))
 write(RUN/'coordinator-handoff.json',{'recordedAt':datetime.datetime.now(datetime.timezone.utc).isoformat(),'oldCoordinatorPid':old,'oldCoordinatorCommand':old_command,'workers':workers,'scope':'Preserve every verified current native request. Resume existing exact locale sessions with v18 shared From source binding plus unchanged compact views, image budget and committed usage boundaries. Fresh locale dispatch stays disabled until the original From blocker is verified closed.'})
 repaired=[]
 e['status']='handoff-ready';write(RUN/'execution.json',e)
 write(RUN/'control.json',{'dispatchEnabled':True,'allowNewLocales':False,'reason':'Owner-authorized six-process continuation of already-started locales after exact original From context repair; new locales barred until the Turkish draft is verified complete.','updatedAt':datetime.datetime.now(datetime.timezone.utc).isoformat()})
 logfile=(RUN/'coordinator-v18.log').open('ab')
 child=subprocess.Popen(['/usr/bin/python3',str(revision/'localization-cli.py'),'resume'],stdin=subprocess.DEVNULL,stdout=logfile,stderr=subprocess.STDOUT,start_new_session=True,cwd=ROOT)
 print(json.dumps({'coordinatorPid':child.pid,'preservedRequests':list(workers),'repairedLocales':repaired}))
if __name__=='__main__':main()
