#!/usr/bin/env python3
"""Regression: macOS may omit the per-session lock flag after unlock."""
import importlib.util
from pathlib import Path

spec=importlib.util.spec_from_file_location('guard',Path(__file__).with_name('session-guard.py'))
guard=importlib.util.module_from_spec(spec)
spec.loader.exec_module(guard)
row={'kCGSSessionUserIDKey':501,'kCGSSessionOnConsoleKey':True}
fixtures=[
    ({'IOConsoleUsers':[row],'IOConsoleLocked':False},'unlocked'),
    ({'IOConsoleUsers':[row],'IOConsoleLocked':True},'locked'),
    ({'IOConsoleUsers':[row]},'unknown'),
    ({'IOConsoleUsers':[dict(row,CGSSessionScreenIsLocked=True)],'IOConsoleLocked':False},'unknown'),
    ({'IOConsoleUsers':[row,row],'IOConsoleLocked':False},'unknown'),
    ({'IOConsoleUsers':[dict(row,kCGSSessionUserIDKey=502)],'IOConsoleLocked':False},'unknown'),
    ({'IOConsoleUsers':[dict(row,CGSSessionScreenIsLocked=False)]},'unlocked'),
    ({'IOConsoleUsers':[dict(row,CGSSessionScreenIsLocked=True)]},'locked'),
]
for document,expected in fixtures:
    for shape in [document,[document]]:
        assert guard.state_from_registry(shape,501)['state']==expected
print('Passed 16 lock/session parser controls; live state is checked separately.')
