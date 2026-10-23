"""Execute only the owner's previously reviewed 252 MiB duplicate selection."""
from pathlib import Path
import collections
import hashlib
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent

def sha(p):
    h = hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda: f.read(1048576), b''): h.update(b)
    return h.hexdigest()

def rec(p):
    s = p.stat()
    return dict(path=str(p.relative_to(ROOT)), bytes=s.st_size,
                inode=s.st_ino, mtimeNs=s.st_mtime_ns, sha256=sha(p))

def check(r):
    p = ROOT / r['path']
    assert not p.is_symlink() and rec(p) == r, r['path']

def save(name, data):
    (HERE / name).write_text(json.dumps(data, indent=2) + '\n')

def footprint():
    return int(subprocess.check_output(['du', '-sk', str(ROOT)], text=True).split()[0])

def plan():
    prior = json.loads((HERE / 'reviewed-selection.json').read_text())
    names = set(prior['selected'])
    assert len(names) == 2841
    assert collections.Counter(prior['selected'].values()) == {
        'duplicate build data': 110, 'superseded nested payload': 133,
        'duplicate partial export': 2449, 'duplicate archived runtime config': 149}
    groups = json.loads((HERE / 'duplicate-evidence.json').read_text())
    by = {p:g for g in groups for p in g['paths']}
    nested = 'localization/candidates/multilingual-editorial-ready-20261023-01/build/compact/ModPayload/'
    partial = 'localization/attempts/20261021-vector-parser/partial-assets/'
    # Current catalogs are the exact published inputs, not the superseded nested tree.
    released = {
        'localization/candidates/multilingual-editorial-ready-20261023-01/ModPayload': '23539e116632c38f72679e118b5c458ad3e4ec6ec74e1f90f35eb02df189fe2a',
        'localization/candidates/windows-installer-bindings-20261023-01/ModPayload': '9cc7dd869dd0185e8ece3142298f75361c47e583b21583bf0f5dd79285e36380'}
    licenses = set()
    for name, digest in released.items():
        payload = ROOT / name
        assert sha(payload / 'catalog.json') == digest
        c = json.loads((payload / 'catalog.json').read_text())
        assert len(c['languages']) == 24
        for f,h in c['files'].items(): assert sha(payload / f) == h
        licenses |= {sha(f) for f in (payload / 'LICENSES').rglob('*') if f.is_file()}
    p = ROOT / nested
    assert {str(f.relative_to(ROOT)) for f in p.rglob('*') if f.is_file()} == {n for n in names if n.startswith(nested)}
    c = json.loads((p / 'catalog.json').read_text())
    assert len(c['languages']) == 24
    assert set(c['files']) | {'catalog.json'} == {str(f.relative_to(p)) for f in p.rglob('*') if f.is_file()}
    assert sha(p / 'catalog.json') not in released.values()
    for f,h in c['files'].items(): assert sha(p / f) == h
    for f in (p / 'LICENSES').rglob('*'):
        if f.is_file(): assert sha(f) in licenses
    assert {str(f.relative_to(ROOT)) for f in (ROOT / partial).rglob('*') if f.is_file()} == {n for n in names if n.startswith(partial)}
    selected = []
    keepers = {}
    for name in sorted(names):
        p = ROOT / name
        assert not p.is_symlink() and p.is_file()
        assert p.suffix not in {'.py', '.cs', '.swift', '.c', '.ttf'}
        p.resolve().relative_to(ROOT)
        r = rec(p)
        category = prior['selected'][name]
        if category == 'duplicate partial export':
            keeper = ROOT / 'localization/assets' / name[len(partial):]
        elif category != 'superseded nested payload':
            group = by[name]
            assert r['sha256'] == group['sha256'] and r['bytes'] == group['bytes']
            candidates = [ROOT / x for x in group['paths'] if x not in names and (ROOT / x).is_file()]
            assert candidates, name
            keeper = candidates[0]
        else:
            keeper = None
        if keeper:
            kr = rec(keeper)
            assert r['sha256'] == kr['sha256'] and r['bytes'] == kr['bytes']
            assert kr['path'] not in names
            keepers[kr['path']] = kr
            r['keeper'] = kr['path']
        r['category'] = category
        selected.append(r)
    # No new dependency in maintained code/docs may refer to a selected path.
    refs = [ROOT / 'README.md', ROOT / 'localization/runtime-locales.json']
    refs += [p for b in ['scripts', 'installer'] for p in (ROOT / b).rglob('*') if p.is_file() and p.suffix in {'.py','.cs','.swift','.c','.ps1','.json','.sh'}]
    texts = [p.read_text(errors='replace') for p in refs]
    assert not any(name in t for name in names for t in texts)
    protected = []
    for base in ['localization', 'source', 'scripts', 'installer', 'dist', '.tooling', '.venv-localization']:
        for p in (ROOT / base).rglob('*'):
            if p.is_file() and not p.is_symlink() and not p.is_relative_to(HERE) and str(p.relative_to(ROOT)) not in names:
                protected.append(rec(p))
    inodes = collections.defaultdict(list)
    for name in names:
        s = (ROOT / name).stat()
        inodes[(s.st_dev,s.st_ino)].append(s)
    allocated = sum(ss[0].st_blocks*512 for ss in inodes.values() if len(ss) == ss[0].st_nlink)
    assert allocated == 263995392, allocated
    save('plan.json', dict(selected=selected, keepers=list(keepers.values()), protected=protected,
                          estimatedAllocatedBytes=allocated, beforeKiB=footprint()))
    print(json.dumps(dict(selected=len(selected), protected=len(protected), estimatedMiB=allocated/1048576)), flush=True)

def apply():
    p = json.loads((HERE / 'plan.json').read_text())
    selected = p['selected']
    names = {r['path'] for r in selected}
    for r in p['protected']: check(r)
    for r in p['keepers']: check(r)
    # Check the current exact nested trees again, never remove a parent wholesale.
    for prefix in ['localization/candidates/multilingual-editorial-ready-20261023-01/build/compact/ModPayload/',
                   'localization/attempts/20261021-vector-parser/partial-assets/']:
        assert {str(f.relative_to(ROOT)) for f in (ROOT / prefix).rglob('*') if f.is_file()} == {n for n in names if n.startswith(prefix)}
    for r in selected:
        check({k:v for k,v in r.items() if k not in {'keeper','category'}})
    opened = subprocess.run(['/usr/sbin/lsof','-n','-P','-Fpn'], capture_output=True, text=True)
    assert opened.returncode in (0,1)
    assert not {str(ROOT/n) for n in names} & {line[1:] for line in opened.stdout.splitlines() if line.startswith('n')}
    for r in selected:
        check({k:v for k,v in r.items() if k not in {'keeper','category'}})
        (ROOT / r['path']).unlink()
    # Empty selected-output directories only; retained siblings are never removed.
    parents = {parent for n in names for parent in (ROOT/n).parents if parent != ROOT and ROOT in parent.parents}
    for directory in sorted(parents, key=lambda p: len(p.parts), reverse=True):
        if directory.exists() and not any(directory.iterdir()): directory.rmdir()
    for r in p['protected']: check(r)
    for r in p['keepers']: check(r)
    assert all(not (ROOT/n).exists() for n in names)
    save('result.json', dict(status='verified', removedFiles=len(selected), logicalBytesRemoved=sum(r['bytes'] for r in selected),
                            estimatedAllocatedBytes=p['estimatedAllocatedBytes'], protectedFilesVerified=len(p['protected']),
                            retainedDuplicateKeepersVerified=len(p['keepers']), beforeKiB=p['beforeKiB'], afterKiB=footprint()))
    print((HERE/'result.json').read_text())

if __name__ == '__main__': {'plan':plan, 'apply':apply}[sys.argv[1]]()
