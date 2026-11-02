#!/usr/bin/env python3
"""Native picker/RTL regression using the established nonce-bound game-thread bridge."""
import argparse,hashlib,json,os,plistlib,shutil,subprocess,sys,time
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'scripts'))
import UnityPy
import unity_legacy_metadata
from PIL import Image
SOURCE=Path('/Applications/This Is the Police.app');DATA=Path('Contents/Resources/Data')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n')
def profiles():
 return {str(folder):{str(f.relative_to(folder)):sha(f) for f in folder.rglob('*') if f.is_file()} for folder in [Path.home()/'Library/Application Support/unity.Weappy.This Is The Police',Path.home()/'Library/Application Support/Weappy/This Is The Police']}
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--locale',required=True,choices=['he','ar','fa']);p.add_argument('--payload',type=Path,required=True);p.add_argument('--output',type=Path,required=True);p.add_argument('--bridge',type=Path,required=True);a=p.parse_args();out=a.output.resolve();out.relative_to(ROOT/'localization/candidates');assert not out.exists()
 subprocess.run([sys.executable,str(Path(__file__).with_name('session-guard.py'))],check=True)
 assert not any(x.strip().endswith('/Contents/MacOS/Police') for x in subprocess.check_output(['ps','-axo','comm='],text=True).splitlines()),'A game is already running'
 out.mkdir();(out/'raw').mkdir();(out/'controller').mkdir();sender=out/'controller/send-probe-command.py';shutil.copyfile(ROOT/'scripts/send-probe-command.py',sender);shutil.copyfile(Path(__file__),out/'controller/capture-direction-regression.py')
 app=out/'Police Direction QA.app';subprocess.run(['/bin/cp','-cR',str(SOURCE),str(app)],check=True)
 payload=a.payload.resolve();catalog=json.loads((payload/'catalog.json').read_text());language=next(l for l in catalog['languages'] if l['siteLocale']==a.locale);manifest=json.loads((payload/language['manifest']).read_text());outputs={}
 for entry in manifest['entries']:
  target=app/entry['path'];blob=payload/entry['payload'];assert sha(blob)==catalog['files'][entry['payload']]
  if entry['operation']=='new-file':target.write_bytes(blob.read_bytes())
  else:
   original=SOURCE/'.vnrevival-police/originals'/entry['path'];assert sha(original)==entry['sourceSha256']
   if entry.get('basePatch'):
    base=out/'shared-base.assets';subprocess.run(['/usr/bin/bspatch',str(original),str(base),str(payload/entry['basePatch'])],check=True);assert sha(base)==entry['baseOutputSha256'];original=base
   subprocess.run(['/usr/bin/bspatch',str(original),str(target),str(blob)],check=True)
   if (out/'shared-base.assets').exists():(out/'shared-base.assets').unlink()
  assert sha(target)==entry['outputSha256'];outputs[entry['path']]=sha(target)
 managed=app/DATA/'Managed';hook=out/'hook';subprocess.run(['dotnet',str(ROOT/'scripts/qa-hook-adapter/bin/Debug/net8.0/QaHookAdapter.dll'),str(managed/'Assembly-CSharp.dll'),str(a.bridge.resolve()),str(hook),'--expected-assembly-sha256',sha(managed/'Assembly-CSharp.dll')],check=True)
 for name in ['Assembly-CSharp.dll','PoliceProbeBridge.dll']:shutil.copyfile(hook/name,managed/name)
 profile_name='PoliceRUProbeDirection'+a.locale+out.name.rsplit('-',1)[-1];profile=Path.home()/'Library/Application Support/VNRevivalQA'/profile_name;assert not profile.exists()
 settings=app/DATA/'globalgamemanagers';env=UnityPy.load(str(settings));obj=next(o for o in env.objects if o.type.name=='PlayerSettings');values=obj.read_typetree();assert values['companyName']=='Weappy';values.update(companyName='VNRevivalQA',productName=profile_name,runInBackground=1);obj.save_typetree(values);settings.write_bytes(obj.assets_file.save())
 info=plistlib.loads((app/'Contents/Info.plist').read_bytes());info.update(CFBundleIdentifier='fun.vnrevival.police.directionqa.'+a.locale,CFBundleName=profile_name);(app/'Contents/Info.plist').write_bytes(plistlib.dumps(info))
 held=[]
 for index,name in enumerate(['Contents/Frameworks/MonoEmbedRuntime/osx/libGalaxyCSharpGlue.dylib','Contents/Plugins/Galaxy.bundle/Contents/MacOS/libGalaxyCSharpGlue.dylib']):
  f=app/name;assert f.is_file();dest=out/(str(index)+'-GalaxyGlue.dylib');digest=sha(f);f.rename(dest);held.append((f,dest,digest))
 before=profiles();write(out/'owner-profiles-before.json',before);evidence=dict(app=str(app),payloadCatalogSha256=sha(payload/'catalog.json'),locale=a.locale,exactPayloadOutputs=outputs,adapter=dict(disposableQABridge=True),mustNotShip=True,automatedResult='running',visualReview=dict(status='pending'),screens=[],captureMethod='Native Unity framebuffer and native OptionsList callback through project-owned bridge; offline storefront fallback in isolated clone only.')
 activity_source=out/'controller/ProcessActivity.m';shutil.copyfile(ROOT/'scripts/visual-qa/ProcessActivity.m',activity_source);activity=out/'controller/ProcessActivity.dylib'
 subprocess.run(['/usr/bin/clang','-arch','x86_64','-dynamiclib','-fobjc-arc','-framework','Foundation',str(activity_source),'-o',str(activity)],check=True)
 evidence['activityHelperSha256']=sha(activity)
 process=None
 try:
  exe=app/'Contents/MacOS/Police';process=subprocess.Popen([str(exe),'-screen-width','1440','-screen-height','900','-screen-fullscreen','0','-logFile',str(out/'Player.log')],env=dict(os.environ,DYLD_INSERT_LIBRARIES=str(activity),POLICE_PROBE_DIR=str(out),POLICE_CAPTURE_RUNTIME_VALUE=str(json.loads((ROOT/'localization/runtime-locales.json').read_text())['locales'][a.locale]['runtimeValue'])),stdout=(out/'stdout.log').open('wb'),stderr=subprocess.STDOUT)
  evidence['pid']=process.pid;write(out/'evidence.json',evidence)
  def command(value):
   r=subprocess.run(['/usr/bin/python3',str(sender),'--run',str(out),'--command',value],env=dict(os.environ,POLICE_PROJECT_ROOT=str(ROOT)),capture_output=True,text=True);(out/'controller.log').open('a').write(value+'\n'+r.stdout+r.stderr+'\n');assert r.returncode==0,value+': '+r.stdout+r.stderr;return json.loads(r.stdout)
  deadline=time.monotonic()+180
  while not (out/'qa-runtime-ready.txt').exists():
   assert process.poll() is None,'Game exited before bootstrap';assert time.monotonic()<deadline,'Bootstrap timed out';time.sleep(.3)
  marker=dict(line.split('=',1) for line in (out/'qa-process-activity.txt').read_text().splitlines())
  assert marker['pid']==str(process.pid) and marker['activityActive']=='True','Expected process-owned activity token'
  skipped=False
  while time.monotonic()<deadline:
   command('snapshot');state=(out/'qa-state.txt').read_text()
   if 'introPlaying=True' in state and 'startupPresent=True' in state and not skipped:command('startup:skip');skipped=True
   if 'mainMenuInitialized=True introPlaying=False startupPresent=False' in state:break
   time.sleep(.5)
  else:raise TimeoutError('Main menu not ready')
  def wait_group(name):
   until=time.monotonic()+20
   while time.monotonic()<until:
    command('direction:menu-state');current=(out/'qa-direction-menu.txt').read_text()
    if current=='group='+name+'\nsettled=True\n':return
    time.sleep(.2)
   raise TimeoutError('Expected settled native group '+name+': '+current)
  wait_group('MainButtons');command('click:Options');wait_group('Options');command('click:Others');wait_group('OtherOptions');command('direction:state')
  sequence=[8]+list(range(8))+[8,0]
  for order,index in enumerate(sequence,1):
   command('direction:select:'+str(index));command('direction:state');state=(out/'qa-direction-state.txt').read_text();assert 'pickerIndex='+str(index)+'\n' in state
   if index==8:assert '\tTrue\t' in state,'RTL positive control absent'
   else:assert '\tTrue\t' not in state,'Native RTL leak'
   filename=f'{a.locale}-{order:02}-options-{index}.png';(out/(filename+'.state.txt')).write_text(state);capture=command('direction:capture:'+filename);image=Image.open(out/'raw'/filename);image.load();assert image.size==(1440,900);assert max(hi-lo for lo,hi in image.convert('RGB').getextrema())>16
   evidence['screens'].append(dict(file=filename,pickerIndex=index,stateSha256=sha(out/(filename+'.state.txt')),**capture['capture']));write(out/'evidence.json',evidence)
  evidence['automatedResult']='pass'
 finally:
  if process is not None and process.poll() is None:
   current=subprocess.check_output(['ps','-p',str(process.pid),'-o','command='],text=True).strip();assert current.startswith(str(app/'Contents/MacOS/Police')+' ');process.terminate()
   try:process.wait(timeout=15)
   except subprocess.TimeoutExpired:process.kill();process.wait(timeout=10)
  evidence['ownedProcessStopped']=process is None or process.poll() is not None
  for target,saved,digest in held:assert sha(saved)==digest;saved.rename(target)
  evidence['allOwnerProfilesExact']=profiles()==before;assert evidence['allOwnerProfilesExact'];evidence['isolatedProfile']=str(profile);evidence['campaignSaveCreated']=any('save' in f.name.lower() for f in profile.rglob('*') if f.is_file())
  write(out/'evidence.json',evidence)
 print(json.dumps(dict(output=str(out),automatedResult=evidence['automatedResult'],screens=len(evidence['screens']),visualReview='pending')))
if __name__=='__main__':main()
