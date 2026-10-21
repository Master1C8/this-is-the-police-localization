#!/usr/bin/env python3
"""Inventory optional UI script instances using headers only, not payload readers."""
import argparse
import hashlib
import json
import re
import struct
from pathlib import Path

import UnityPy

ROOT = Path(__file__).resolve().parents[1]
DATA = Path('/Applications/This Is the Police.app/Contents/Resources/Data')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--output', type=Path, required=True)
    ap.add_argument('--class-name', action='append', default=[])
    args = ap.parse_args()
    if args.output.exists():
        raise ValueError('Keep previous evidence immutable')
    scripts = {}
    for obj in UnityPy.load(str(DATA / 'globalgamemanagers.assets')).objects:
        if obj.type.name == 'MonoScript':
            value = obj.read()
            scripts[obj.path_id] = {'class': value.m_ClassName, 'namespace': value.m_Namespace}
    requested = {'BugReportWindow', 'BuildVersionOverlay', 'ControlMapper', 'LanguageData',
                 'TMP_DefaultControls', 'HttpMjpegStreamer', 'DebugOverlay'}
    requested.update(args.class_name)
    instances, files, failures = [], [], []
    inventory = json.loads((ROOT / 'localization/assets/installation-files.json').read_text())
    for record in inventory:
        path = Path(record['path'])
        if path.suffix != '.assets' and not re.fullmatch(r'level\d+', path.name):
            continue
        assert sha(DATA / path) == record['sha256']
        files.append(record)
        env = UnityPy.load(str(DATA / path))
        for obj in env.objects:
            if obj.type.name != 'MonoBehaviour':
                continue
            raw = obj.get_raw_data()
            if len(raw) < 28:
                failures.append({'asset': record['path'], 'pathId': obj.path_id, 'reason': 'short-header'})
                continue
            fid, pid = struct.unpack_from('<iq', raw, 16)
            external = Path(obj.assets_file.externals[fid - 1].path).name if 0 < fid <= len(obj.assets_file.externals) else ''
            script = scripts.get(pid) if external == 'globalgamemanagers.assets' else None
            if script and (script['class'] in requested or script['namespace'].startswith('Rewired.UI.ControlMapper')):
                instances.append({'asset': record['path'], 'pathId': obj.path_id, **script,
                                  'rawSha256': hashlib.sha256(raw).hexdigest()})
    result = {'kind': 'serialized-script-presence-not-general-reachability-proof',
              'requestedClasses': sorted(requested), 'requestedNamespace': 'Rewired.UI.ControlMapper',
              'files': files, 'instances': instances, 'headerFailures': failures,
              'scope': 'Every pinned asset/level file. MonoScript existence alone is not a runtime instance. No MonoBehaviour payload, SVG geometry or multilingual text table decoded.',
              'limitation': 'Absence of serialized instances does not prove absence of runtime construction or reflection.'}
    args.output.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps({'files': len(files), 'instances': instances, 'headerFailures': len(failures)}))


if __name__ == '__main__':
    main()
