#!/usr/bin/env python3
"""Capture one QA window after fresh locale checks, never using only a launch log.

Regression: Russian startup settings followed by native Portuguese selection
must be rejected even while the original Russian launch line remains in the log.
Unhooked release candidates need separate native-UI evidence; they have no IPC.
"""
import argparse
import ctypes
import json
import hashlib
import re
import plistlib
import subprocess
from pathlib import Path

def windows():
    cg = ctypes.CDLL('/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics')
    cf = ctypes.CDLL('/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation')
    cg.CGWindowListCopyWindowInfo.argtypes = [ctypes.c_uint32, ctypes.c_uint32]
    cg.CGWindowListCopyWindowInfo.restype = ctypes.c_void_p
    cf.CFPropertyListCreateData.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_long, ctypes.c_ulong, ctypes.c_void_p]
    cf.CFPropertyListCreateData.restype = ctypes.c_void_p
    cf.CFDataGetLength.argtypes = [ctypes.c_void_p]
    cf.CFDataGetLength.restype = ctypes.c_long
    cf.CFDataGetBytePtr.argtypes = [ctypes.c_void_p]
    cf.CFDataGetBytePtr.restype = ctypes.c_void_p
    cf.CFRelease.argtypes = [ctypes.c_void_p]
    value = cg.CGWindowListCopyWindowInfo(1, 0)
    data = None
    try:
        assert value, 'Window inventory unavailable'
        data = cf.CFPropertyListCreateData(None, value, 200, 0, None)
        assert data, 'Window inventory cannot be serialized'
        return plistlib.loads(ctypes.string_at(cf.CFDataGetBytePtr(data), cf.CFDataGetLength(data)))
    finally:
        if data: cf.CFRelease(data)
        if value: cf.CFRelease(value)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--run', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--unhooked', action='store_true', help='Use native log evidence; exact locale requires subsequent visual review')
    args = parser.parse_args()
    run = args.run.resolve()
    output = args.output.resolve()
    assert output.parent == run/'raw' and output.suffix == '.png' and not output.exists()
    receipt = json.loads((run/'evidence.json').read_text())
    expected = str(Path(receipt['app'])/'Contents/MacOS/Police')
    actual = subprocess.check_output(['ps','-p',str(receipt['pid']),'-o','command='],text=True).strip()
    assert actual.startswith(expected+' '), 'QA process identity changed'
    subprocess.run(['/usr/bin/python3',str(Path(__file__).with_name('session-guard.py'))],check=True)
    def runtime_guard():
        if args.unhooked:
            assert receipt['adapter'].get('disposableQABridge') is False
            assert not (Path(receipt['app'])/'Contents/Resources/Data/Managed/PoliceProbeBridge.dll').exists()
            log=(run/'Player.log').read_bytes()
            events=re.findall(rb'VNR_FONT locale=([^\r\n]+)',log)
            assert events and events[-1].startswith(b'1000 active=True'), 'Latest native font locale event is not custom Russian'
            return {'mode':'unhooked-native-log-and-pending-visible-locale-review',
                    'latestFontLocaleEvent':events[-1].decode(),
                    'logSha256':hashlib.sha256(log).hexdigest(),
                    'logBytes':len(log),'localeAcceptance':'pending-visible-Russian-UI-review; no fresh IPC assertion'}
        sender=Path(__file__).resolve().parents[1]/'send-probe-command.py'
        response=subprocess.run(['/usr/bin/python3',str(sender),'--run',str(run),'--command','snapshot'],capture_output=True,text=True,check=True)
        command=json.loads(response.stdout)
        state=(run/'qa-state.txt').read_text()
        assert command['status']=='pass' and 'locale=RussianVNRevival\n' in state, 'Current runtime locale differs; initial launch log is insufficient'
        return {'command':command,'state':state}
    before=runtime_guard()
    candidates = [row for row in windows() if row.get('kCGWindowOwnerPID') == receipt['pid']
                  and row.get('kCGWindowLayer') == 0 and row.get('kCGWindowIsOnscreen') is True
                  and row.get('kCGWindowBounds',{}).get('Width',0) > 400
                  and row.get('kCGWindowBounds',{}).get('Height',0) > 300]
    assert len(candidates) == 1, 'Expected one visible QA game window'
    window = candidates[0]
    subprocess.run(['/usr/sbin/screencapture','-x','-o','-l',str(window['kCGWindowNumber']),str(output)],check=True)
    try:
        after=runtime_guard()
    except Exception:
        output.with_suffix('.window.json').write_text(json.dumps({'window':window,'before':before,'status':'rejected-post-capture-runtime-guard'},indent=2)+'\n')
        raise
    output.with_suffix('.window.json').write_text(json.dumps({'window':window,'before':before,'after':after,'status':'capture-pass-visual-review-pending'},indent=2)+'\n')
    print(str(output))

if __name__ == '__main__': main()
