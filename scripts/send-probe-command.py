#!/usr/bin/env python3
"""Send one nonce-bound command to an already running, verified disposable probe.

Visual evidence rule: a repeated tool preview is not proof that saved pixels
are absent. Inspect the original PNG regions and obtain a full OS observation
before diagnosing missing graphics or patching game text/fonts. Regression:
the authored corruption dialog appeared to lack both buttons in repeated
previews, but its Retry region was pixel-identical to the accepted save dialog
and its Continue region to the accepted load dialog. A full OS observation
also showed both complete captions. Keep the original files and this boundary
evidence; do not replace spelling or rerun unchanged game builds to satisfy a
misread preview. See ru-error-png-pixel-reconciliation-04.json.
"""
import argparse, fcntl, hashlib, json, os, struct, subprocess, time, uuid, zlib
from pathlib import Path

ROOT=Path(os.environ.get('POLICE_PROJECT_ROOT',str(Path(__file__).resolve().parents[1])))
def publish_command(run,payload):
    """Publish a complete nonce-bound request atomically, never replacing one."""
    temporary=run/('.qa-command-'+payload.split('|',1)[0]+'.tmp')
    request=run/'qa-command.txt'
    try:
        with temporary.open('x') as stream:
            stream.write(payload+'\n');stream.flush();os.fsync(stream.fileno())
        # An atomic hard link creates the destination only if absent. A rename
        # could silently overwrite another producer's unresolved request.
        os.link(temporary,request)
    finally:
        if temporary.exists():temporary.unlink()

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--run',type=Path,required=True);ap.add_argument('--command',required=True);ap.add_argument('--timeout',type=float,default=30);a=ap.parse_args()
    if not 1<=a.timeout<=120:ap.error('--timeout must be between 1 and 120 seconds')
    run=a.run.resolve()
    try:run.relative_to(ROOT/'localization/probes')
    except ValueError:run.relative_to(ROOT/'localization/candidates')
    evidence=json.loads((run/'evidence.json').read_text())
    assert evidence['adapter'].get('disposableQABridge'), 'Unhooked candidate has no QA command consumer'
    pid=evidence['pid']
    expected=str(Path(evidence['app'])/'Contents/MacOS/Police')
    actual=subprocess.check_output(['ps','-p',str(pid),'-o','command='],text=True).strip()
    assert actual.startswith(expected+' '),'Unexpected live process identity'
    assert a.command and '\n' not in a.command and '|' not in a.command
    lock=(run/'qa-command.lock').open('a')
    try:fcntl.flock(lock,fcntl.LOCK_EX|fcntl.LOCK_NB)
    except BlockingIOError:raise SystemExit('Another command owns publish→ack→PNG verification; no request sent')
    request=run/'qa-command.txt';response=run/'qa-result.txt'
    if request.exists():raise SystemExit('An earlier command is unresolved; reconcile it rather than submitting another')
    payload=uuid.uuid4().hex+'|'+a.command
    publish_command(run,payload)
    result=None
    # Cold scene/atlas loads can block Unity's game thread longer than five
    # seconds. Observe this same nonce; never resend a timed-out request.
    deadline=time.monotonic()+a.timeout
    while time.monotonic()<deadline:
        if response.exists():
            candidate=response.read_text()
            if candidate.startswith(('PASS '+payload,'FAIL '+payload)):result=candidate;break
        time.sleep(.1)
    record={'payload':payload,'pid':pid,'result':result,'status':'pending' if result is None else 'pass' if result.startswith('PASS ') else 'fail'}
    if record['status']=='pass' and a.command.startswith(('capture:native:', 'protocol:capture:', 'direction:capture:')):
        # Unity acknowledges the request before the asynchronous PNG is written.
        # Do not let a following close/choice race the captured frame.
        capture=run/'raw'/a.command.split(':',2)[2]
        assert capture.parent==run/'raw' and capture.suffix=='.png'
        verified=None
        for _ in range(100):
            if capture.exists():
                data=capture.read_bytes()
                if data.startswith(b'\x89PNG\r\n\x1a\n') and data.endswith(b'\x00\x00\x00\x00IEND\xaeB`\x82'):
                    offset=8
                    while offset<len(data):
                        size=struct.unpack('>I',data[offset:offset+4])[0]
                        chunk=data[offset+4:offset+8+size]
                        assert zlib.crc32(chunk)&0xffffffff==struct.unpack('>I',data[offset+8+size:offset+12+size])[0], 'PNG CRC mismatch'
                        offset+=size+12
                    assert offset==len(data)
                    width,height=struct.unpack('>II',data[16:24])
                    verified={'path':str(capture),'sha256':hashlib.sha256(data).hexdigest(),'width':width,'height':height,'completePngBeforeNextCommand':True}
                    break
            time.sleep(.1)
        record['capture']=verified
        if verified is None:record['status']='capture-pending'
    with (run/'qa-command-history.jsonl').open('a') as f:f.write(json.dumps(record)+'\n')
    print(json.dumps(record,indent=2))
    if result is None:raise SystemExit('Outcome pending; do not repeat the command')
    if record['status']=='capture-pending':raise SystemExit('Capture pending; reconcile the PNG before changing the screen, do not repeat the capture')
    if result.startswith('FAIL '):raise SystemExit(2)

if __name__=='__main__':main()
