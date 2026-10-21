# Adapted from the workstation's verified Stardew Oculix runner (Jython 2.7).
from sikuli import *
import json
import os
import subprocess
import sys
import time
from java.io import File
from javax.imageio import ImageIO
from java.awt import MouseInfo
from java.awt.image import BufferedImage

runtime = sys.argv[1]
guard = os.path.join(os.path.dirname(os.path.normpath(getBundlePath())), 'session-guard.py')
check = subprocess.Popen(['/usr/bin/python3',guard],stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
guard_output = check.communicate()[0]
with open(os.path.join(runtime,'session-guard-history.jsonl'),'a') as history:
    history.write(guard_output.strip()+'\n')
if check.returncode != 0:
    raise RuntimeError('Capture stopped before focus/input: '+guard_output.strip())
receipt = json.load(open(os.path.join(runtime, 'evidence.json')))
pid = receipt['pid']
actual = subprocess.check_output(['ps','-p',str(pid),'-o','command=']).strip()
expected = os.path.join(receipt['app'], 'Contents/MacOS/Police')
if not actual.startswith(expected + ' '):
    raise RuntimeError('Target process identity changed')
log = open(os.path.join(runtime,'Player.log')).read()
if 'Loaded Settings from file. Language: RussianVNRevival' not in log:
    raise RuntimeError('Expected custom locale not active')
App.focus('Police RU Probe')
wait(2)
filename = sys.argv[2] if len(sys.argv)>2 else 'focused-state.png'
if os.path.basename(filename)!=filename or not filename.endswith('.png'):
    raise RuntimeError('Expected a plain PNG capture name')
path = os.path.join(runtime,'raw',filename)
if os.path.exists(path):
    raise RuntimeError('Refusing to replace prior screenshot evidence')
capture = os.path.join(os.path.dirname(os.path.normpath(getBundlePath())), 'capture-window.py')
capture_args=['/usr/bin/python3',capture,'--run',runtime,'--output',path]
if len(sys.argv)>3 and sys.argv[3]=='--unhooked':
    capture_args.append('--unhooked')
subprocess.check_call(capture_args)
print('POLICE_PROBE_CAPTURE: '+path)
actions={
    'menu-settings':('ru-05-unhooked-after-transition.png',(2150,565,570,90)),
    'settings-other':('ru-08-unhooked-settings.png',(2150,720,570,85)),
}
if len(sys.argv)>4:
    action=sys.argv[4]
    if action not in actions:
        raise RuntimeError('Unknown bounded native action')
    intent_path=os.path.join(runtime,'native-'+action+'-intent.json')
    if os.path.exists(intent_path) or os.path.exists(os.path.join(runtime,'native-'+action+'-click.json')):
        raise RuntimeError('Reconcile prior native action before repeating')
    if action=='menu-settings' and os.path.exists(os.path.join(runtime,'native-settings-click.json')):
        raise RuntimeError('Legacy successful settings click already recorded; reconcile before repeating')
    # Match the reviewed native-resolution menu strip before any click.
    reference_name,box=actions[action]
    reference_path=os.path.join(runtime,'raw',reference_name)
    reference=ImageIO.read(File(reference_path))
    current=ImageIO.read(File(path))
    def bgr(image):
        result=BufferedImage(image.getWidth(),image.getHeight(),BufferedImage.TYPE_3BYTE_BGR)
        graphics=result.createGraphics()
        graphics.drawImage(image,0,0,None)
        graphics.dispose()
        return result
    current=bgr(current)
    marker=bgr(reference.getSubimage(*box))
    finder=Finder(current)
    finder.find(Pattern(marker).similar(0.99))
    if not finder.hasNext():
        raise RuntimeError('Reviewed main-menu settings marker absent; no input sent')
    match=finder.next()
    if abs(match.x-box[0])>3 or abs(match.y-box[1])>3:
        raise RuntimeError('Settings marker moved unexpectedly; no input sent')
    meta=json.load(open(os.path.splitext(path)[0]+'.window.json'))
    bounds=meta['window']['kCGWindowBounds']
    sx=float(current.getWidth())/bounds['Width']
    sy=float(current.getHeight())/bounds['Height']
    if abs(sx-sy)>0.01 or abs(sx-2)>0.01:
        raise RuntimeError('Uncalibrated native coordinate scale; no input sent')
    x=int(bounds['X']+(match.x+match.w/2)/sx)
    y=int(bounds['Y']+(match.y+match.h/2)/sy)
    mouseMove(Location(x,y))
    pointer=MouseInfo.getPointerInfo().getLocation()
    calibration={'nativeScale':sx,'windowBounds':bounds,'logicalTarget':[x,y],
                 'reportedPointer':[pointer.x,pointer.y],'screenBounds':str(Screen().getBounds())}
    if abs(pointer.x-x)>2 or abs(pointer.y-y)>2:
        raise RuntimeError('Pointer calibration failed; no click sent')
    check=subprocess.Popen(['/usr/bin/python3',guard],stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
    state=check.communicate()[0]
    if check.returncode!=0:
        raise RuntimeError('Session changed before click: '+state)
    calibration['action']=action+'; guarded single native click'
    with open(intent_path,'w') as out:
        json.dump(calibration,out,indent=2)
    click(Location(x,y))
    with open(os.path.join(runtime,'native-'+action+'-click.json'),'w') as out:
        json.dump(calibration,out,indent=2)
    print('Guarded native settings click completed; next UI state requires capture/review')
