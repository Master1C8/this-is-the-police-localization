"""One-time, content-checked translation snapshot cleanup; plan and apply separately."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent

def sha(p):
    h = hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda: f.read(1024 * 1024), b''): h.update(b)
    return h.hexdigest()

def record(p):
    s = p.stat()
    return dict(path=str(p.relative_to(ROOT)), bytes=s.st_size, sha256=sha(p),
                inode=s.st_ino, mtimeNs=s.st_mtime_ns)

def check(rec):
    p = ROOT / rec['path']
    assert not p.is_symlink() and record(p) == rec, rec['path']

def write(name, obj):
    (HERE / name).write_text(json.dumps(obj, indent=2, ensure_ascii=False) + '\n')

def plan():
    state = json.loads((ROOT / 'localization/multilingual/finalization/state.json').read_text())
    cfg = json.loads((ROOT / 'localization/runtime-locales.json').read_text())
    payloads = {
        'macos': ROOT / 'localization/candidates/multilingual-editorial-ready-20261023-01/ModPayload',
        'windows': ROOT / 'localization/candidates/windows-installer-bindings-20261023-01/ModPayload',
    }
    finals = {}
    rows_by_locale = {}
    for loc in cfg['locales']:
        p = ROOT / cfg['locales'][loc]['candidatePath'] if loc == 'ru' else Path(state['tasks'][loc]['finalCandidate'])
        rows = [json.loads(line) for line in p.read_text().splitlines() if line.strip()]
        assert len(rows) == 10297 and len({r['uid'] for r in rows}) == 10297, loc
        rows_by_locale[loc] = {r['uid']: r for r in rows}
        finals[loc] = record(p)
        if loc != 'ru':
            review = json.loads(Path(state['tasks'][loc]['editorialReview']).read_text())
            assert review['status'] == 'clean' and review['candidateSha256'] == finals[loc]['sha256'], loc
        for platform, payload in payloads.items():
            m = json.loads((payload / 'manifests' / (loc + '.json')).read_text())
            assert m['candidateSha256'] == finals[loc]['sha256'], (loc, platform)
    for platform, payload in payloads.items():
        catalog = json.loads((payload / 'catalog.json').read_text())
        assert len(catalog['languages']) == 24
        for name, digest in catalog['files'].items(): assert sha(payload / name) == digest
    selected = []
    skipped = []
    directories = sorted((ROOT / 'localization/multilingual/locales').glob('*/generations/*'))
    for directory in directories:
        loc = directory.parent.parent.name
        files = sorted(directory.iterdir())
        expected = {f'text.{loc}.draft.jsonl', f'text.{loc}.translated.jsonl'}
        assert directory.is_dir() and not directory.is_symlink()
        if {p.name for p in files} != expected:
            skipped.append(str(directory.relative_to(ROOT))); continue
        records = []
        eligible = True
        for p in files:
            assert p.is_file() and not p.is_symlink()
            seen = set()
            with p.open() as f:
                for line in f:
                    row = json.loads(line)
                    uid = row['uid']
                    final = rows_by_locale[loc].get(uid)
                    # Targets are deliberately discarded history. Preserve any
                    # snapshot containing unique source fields or unknown IDs.
                    if uid in seen or final is None or {k:v for k,v in row.items() if k != 'target'} != {k:v for k,v in final.items() if k != 'target'}:
                        eligible = False
                    seen.add(uid)
            records.append(record(p))
        if eligible: selected.append(dict(directory=str(directory.relative_to(ROOT)), files=records))
        else: skipped.append(str(directory.relative_to(ROOT)))
    excluded = {f['path'] for d in selected for f in d['files']}
    protected = []
    for base in ['source', 'scripts', 'installer', 'dist', 'localization']:
        for p in (ROOT / base).rglob('*'):
            if p.is_file() and not p.is_symlink() and str(p.relative_to(ROOT)) not in excluded and not p.is_relative_to(HERE):
                protected.append(record(p))
    write('final-translations.json', finals)
    write('plan.json', dict(selected=selected, skipped=skipped, protected=protected,
                           bytes=sum(f['bytes'] for d in selected for f in d['files']),
                           files=sum(len(d['files']) for d in selected)))
    print(json.dumps(dict(generations=len(selected), skipped=len(skipped), files=sum(len(d['files']) for d in selected), bytes=sum(f['bytes'] for d in selected for f in d['files']), protected=len(protected))), flush=True)

def apply():
    plan_data = json.loads((HERE / 'plan.json').read_text())
    selected = plan_data['selected']
    names = {str(ROOT / f['path']) for d in selected for f in d['files']}
    # One hash-set membership check per lsof name; no quadratic path loop.
    opened = subprocess.run(['/usr/sbin/lsof', '-n', '-P', '-Fpn'], capture_output=True, text=True)
    assert opened.returncode in (0, 1), opened.stderr
    pid = None
    for line in opened.stdout.splitlines():
        if line.startswith('p'): pid = line[1:]
        if line.startswith('n') and line[1:] in names: raise RuntimeError(('Selected file open', pid, line[1:]))
    # Reconcile exact nested contents and all retained files immediately before mutation.
    for rec in plan_data['protected']: check(rec)
    for d in selected:
        directory = ROOT / d['directory']
        assert {str(p.relative_to(ROOT)) for p in directory.iterdir()} == {r['path'] for r in d['files']}
        for rec in d['files']: check(rec)
    for d in selected:
        directory = ROOT / d['directory']
        for rec in d['files']:
            check(rec)
            (ROOT / rec['path']).unlink()
        directory.rmdir()
    for rec in plan_data['protected']: check(rec)
    assert all(not (ROOT / d['directory']).exists() for d in selected)
    write('result.json', dict(status='verified', removedGenerations=len(selected),
                             removedFiles=plan_data['files'], removedBytes=plan_data['bytes'],
                             protectedFilesVerified=len(plan_data['protected']), skipped=plan_data['skipped']))
    print((HERE / 'result.json').read_text())

if __name__ == '__main__':
    {'plan': plan, 'apply': apply}[sys.argv[1]]()
