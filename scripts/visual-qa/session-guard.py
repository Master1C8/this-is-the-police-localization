#!/usr/bin/env python3
"""Read the current console lock flag. Never unlock or send UI input."""
import json
import os
import plistlib
import subprocess

def state_from_registry(document, uid):
    root = document[0] if isinstance(document, list) and len(document)==1 else document
    if not isinstance(root, dict):
        return {'state':'unknown','reason':'unexpected registry document'}
    sessions = [row for row in root.get('IOConsoleUsers', [])
                if row.get('kCGSSessionUserIDKey')==uid and row.get('kCGSSessionOnConsoleKey') is True]
    if len(sessions)!=1:
        return {'state':'unknown','reason':'console session not uniquely identified'}
    locked = sessions[0].get('CGSSessionScreenIsLocked')
    console_locked = root.get('IOConsoleLocked')
    if isinstance(locked, bool) and isinstance(console_locked, bool) and locked != console_locked:
        return {'state':'unknown','reason':'conflicting explicit lock flags'}
    if not isinstance(locked, bool) and isinstance(console_locked, bool):
        return {'state':'locked' if console_locked else 'unlocked',
                'source':'explicit IOConsoleLocked flag with unique current-user console session'}
    if not isinstance(locked, bool):
        return {'state':'unknown','reason':'explicit lock flag unavailable'}
    return {'state':'locked' if locked else 'unlocked','source':'current console session explicit CGSSessionScreenIsLocked flag'}

def main():
    try:
        result = subprocess.run(['/usr/sbin/ioreg','-n','Root','-d','1','-a'],capture_output=True,check=True)
        state = state_from_registry(plistlib.loads(result.stdout),os.getuid())
    except Exception as error:
        state = {'state':'unknown','reason':type(error).__name__}
    print(json.dumps(state))
    return 0 if state['state']=='unlocked' else 2 if state['state']=='locked' else 3

if __name__=='__main__':
    raise SystemExit(main())
