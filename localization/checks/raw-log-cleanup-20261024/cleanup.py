"""Content-aware one-time removal of raw project logs, preserving final reports."""
from pathlib import Path
import collections
import gzip
import importlib.util
import json
import subprocess
import sys
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('verified_cleanup_helpers', HERE.parent/'duplicate-cleanup-20261024/cleanup.py')
helpers = importlib.util.module_from_spec(spec)
spec.loader.exec_module(helpers)
sha, rec, check = helpers.sha, helpers.rec, helpers.check

def save(name, data):
    if name.endswith('.gz'):
        with gzip.open(HERE/name, 'wt', encoding='utf-8') as f: json.dump(data,f,separators=(',',':'))
        return
    (HERE/name).write_text(json.dumps(data, indent=2)+'\n')

def footprint():
    return int(subprocess.check_output(['du','-sk',str(ROOT)],text=True).split()[0])

def is_json_report(text):
    decoder = json.JSONDecoder()
    rest = text.strip()
    if not rest: return False
    try:
        while rest:
            obj, end = decoder.raw_decode(rest)
            if not isinstance(obj, (dict,list)): return False
            rest = rest[end:].strip()
    except json.JSONDecodeError: return False
    return True

def plan():
    selected, reports, usage = [], [], []
    for p in sorted((ROOT/'localization').rglob('*')):
        if not p.is_file() or p.is_symlink() or p.is_relative_to(HERE): continue
        if p.suffix != '.log' and p.name != 'events.jsonl': continue
        name = str(p.relative_to(ROOT))
        text = p.read_text(errors='replace')
        if name.startswith(('localization/checks/','localization/site-publication/')):
            reports.append(dict(path=name, reason='Final check/publication evidence')); continue
        if p.suffix == '.log' and (is_json_report(text) or text.lstrip().startswith(('PASS','FAIL'))):
            reports.append(dict(path=name, reason='Structured receipt or explicit test result')); continue
        item = rec(p)
        if p.name == 'events.jsonl':
            assert name.startswith('localization/multilingual/') and any(lane in p.parts for lane in ['attempts','reconciliations']), name
            events = collections.Counter()
            final_usage, malformed = [], 0
            for line in text.splitlines():
                if not line.strip(): continue
                try: event = json.loads(line)
                except json.JSONDecodeError:
                    malformed += 1; continue
                assert isinstance(event,dict) and isinstance(event.get('type'),str), name
                events[event['type']] += 1
                if event['type'] == 'turn.completed' and isinstance(event.get('usage'),dict): final_usage.append(event['usage'])
            assert not text.strip() or (events and any(k.startswith(('thread.','turn.','item.')) for k in events)), name
            item['kind'] = 'raw worker event stream'
            usage.append(dict(path=name,sha256=item['sha256'],eventTypes=dict(events),malformedLines=malformed,completedTurnUsage=final_usage))
        else:
            item['kind'] = 'raw console/debug/worker stderr'
        selected.append(item)
    names = {r['path'] for r in selected}
    # Packaging source must not depend on old raw logs as inputs.
    builders = list((ROOT/'scripts').glob('build*.py')) + list((ROOT/'scripts').glob('compact*.py'))
    builders += list((ROOT/'installer').rglob('*.swift')) + list((ROOT/'installer/Windows').glob('*'))
    for p in builders:
        if p.is_file() and p.suffix in {'.py','.swift','.cs','.c','.ps1','.json'}:
            content = p.read_text(errors='replace')
            assert not any(name in content for name in names), p
    protected = []
    for base in ['localization','source','scripts','installer','dist','.tooling','.venv-localization']:
        for p in (ROOT/base).rglob('*'):
            if p.is_file() and not p.is_symlink() and not p.is_relative_to(HERE) and str(p.relative_to(ROOT)) not in names:
                protected.append(rec(p))
    save('preserved-log-reports.json',reports)
    save('worker-event-summary.json',usage)
    save('plan.json.gz',dict(selected=selected,protected=protected))
    print(json.dumps(dict(rawFiles=len(selected),rawMiB=sum(r['bytes'] for r in selected)/1048576,preservedLogReports=len(reports),protected=len(protected))),flush=True)

def apply():
    with gzip.open(HERE/'plan.json.gz','rt',encoding='utf-8') as f: plan=json.load(f)
    for r in plan['protected']: check(r)
    selected = plan['selected']
    for r in selected:
        p = ROOT/r['path']
        assert all(not x.is_symlink() for x in [p,*[a for a in p.parents if ROOT in a.parents]])
        check({k:v for k,v in r.items() if k != 'kind'})
    names = {str(ROOT/r['path']) for r in selected}
    opened = subprocess.run(['/usr/sbin/lsof','-n','-P','-Fpn'],capture_output=True,text=True)
    assert opened.returncode in (0,1)
    assert not names & {line[1:] for line in opened.stdout.splitlines() if line.startswith('n')}
    before = footprint()
    for r in selected:
        check({k:v for k,v in r.items() if k != 'kind'})
        (ROOT/r['path']).unlink()
    for r in plan['protected']: check(r)
    assert all(not (ROOT/r['path']).exists() for r in selected)
    save('result.json',dict(status='verified',rawLogsRemoved=len(selected),logicalBytesRemoved=sum(r['bytes'] for r in selected),
        retainedFilesVerified=len(plan['protected']),beforeKiB=before,afterKiB=footprint(),
        preservedFinalLogReports=len(json.loads((HERE/'preserved-log-reports.json').read_text()))))
    print((HERE/'result.json').read_text())

if __name__ == '__main__': {'plan':plan,'apply':apply}[sys.argv[1]]()
