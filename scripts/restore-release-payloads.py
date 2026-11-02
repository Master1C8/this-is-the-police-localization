#!/usr/bin/env python3
"""Restore immutable installer build inputs from checksummed stored releases."""
import argparse
import hashlib
import json
import os
import stat
import subprocess
import tempfile
import zipfile
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]

def sha(path):
    h = hashlib.sha256()
    with path.open('rb') as stream:
        for data in iter(lambda: stream.read(1024**2), b''):
            h.update(data)
    return h.hexdigest()

def relative(name):
    p = PurePosixPath(name)
    if p.is_absolute() or '..' in p.parts:
        raise ValueError('Unsafe relative input path')
    return Path(*p.parts)

def verify(payload, pin):
    catalog_path = payload / 'catalog.json'
    if sha(catalog_path) != pin['catalogSha256']:
        raise ValueError('Payload catalog checksum mismatch; existing inputs were preserved')
    catalog = json.loads(catalog_path.read_text())
    expected = {'catalog.json', *catalog['files']}
    actual = {str(p.relative_to(payload)) for p in payload.rglob('*') if p.is_file()}
    if actual != expected or len(catalog['languages']) != 24:
        raise ValueError('Payload file set or locale count mismatch')
    for name, digest in catalog['files'].items():
        path = payload / relative(name)
        if path.is_symlink() or sha(path) != digest:
            raise ValueError('Payload member checksum mismatch: ' + name)
    return len(actual)

def restore(pin, source, download=False):
    target = ROOT / relative(pin['payloadPath'])
    target.relative_to(ROOT / 'localization/candidates')
    if os.path.lexists(target):
        if target.is_symlink() or not target.is_dir():
            raise ValueError('Existing payload destination is not an owned directory')
        return {'platform': pin['platform'], 'status': 'already-present', 'files': verify(target, pin)}
    archive = ROOT / relative(pin['localArchive'])
    if download or not archive.is_file():
        cache = ROOT / '.tooling/release-recovery'
        cache.mkdir(parents=True, exist_ok=True)
        archive = cache / pin['assetName']
        if not archive.exists():
            auth = subprocess.run(['gh', 'auth', 'status', '--hostname', 'github.com'], capture_output=True)
            if auth.returncode:
                raise RuntimeError('GitHub authentication is required to retrieve the private stored input')
            account = subprocess.run(['gh', 'api', 'user', '--jq', '.login'],
                                      capture_output=True, text=True, check=True).stdout.strip()
            if account != 'Master1C8':
                raise RuntimeError('The active GitHub account must be Master1C8')
            subprocess.run(['gh', 'release', 'download', source['releaseTag'], '--repo', source['repository'],
                            '--pattern', pin['assetName'], '--dir', str(cache)], check=True)
    if sha(archive) != pin['archiveSha256']:
        raise ValueError('Installer archive checksum mismatch; no payload was published')
    staging_root = ROOT / '.tooling/release-recovery'
    staging_root.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='payload-', dir=staging_root) as work:
        staged = Path(work) / 'ModPayload'
        staged.mkdir()
        prefix = pin['archivePrefix']
        with zipfile.ZipFile(archive) as z:
            for item in z.infolist():
                if not item.filename.startswith(prefix) or item.is_dir():
                    continue
                if stat.S_ISLNK(item.external_attr >> 16):
                    raise ValueError('Payload archive contains a symbolic link')
                path = staged / relative(item.filename[len(prefix):])
                path.parent.mkdir(parents=True, exist_ok=True)
                with path.open('xb') as stream:
                    stream.write(z.read(item))
        count = verify(staged, pin)
        if os.path.lexists(target):
            raise ValueError('Payload destination appeared during restoration; preserve it for reconciliation')
        target.parent.mkdir(parents=True, exist_ok=True)
        staged.rename(target)
    return {'platform': pin['platform'], 'status': 'restored', 'files': count,
            'catalogSha256': pin['catalogSha256']}

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--platform', choices=['all', 'macos', 'windows'], default='all')
    p.add_argument('--download', action='store_true', help='Use the stored GitHub asset instead of a local original archive')
    a = p.parse_args()
    source = json.loads((ROOT / 'scripts/release-inputs.json').read_text())
    for pin in source['platforms']:
        if a.platform in ['all', pin['platform']]:
            print(json.dumps(restore(pin, source, a.download)), flush=True)

if __name__ == '__main__':
    main()
