"""Remove unneeded editorial work only, retaining the accepted review dependency graph."""
from pathlib import Path
import collections
import gzip
import importlib.util
import json
import re
import subprocess
import sys
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('preservation_helpers',HERE.parent/'duplicate-cleanup-20261024/cleanup.py')
helpers = importlib.util.module_from_spec(spec); spec.loader.exec_module(helpers)
rec, check, sha = helpers.rec, helpers.check, helpers.sha

def save(name,obj):
    if name.endswith('.gz'):
        with gzip.open(HERE/name,'wt',encoding='utf-8') as f: json.dump(obj,f,separators=(',',':'))
    else: (HERE/name).write_text(json.dumps(obj,indent=2)+'\n')

def load(name):
    if name.endswith('.gz'):
        with gzip.open(HERE/name,'rt',encoding='utf-8') as f:return json.load(f)
    return json.loads((HERE/name).read_text())

def footprint():return int(subprocess.check_output(['du','-sk',str(ROOT)],text=True).split()[0])

def acceptance():
    finals=json.loads((ROOT/'localization/checks/translation-history-cleanup-20261024/final-translations.json').read_text())
    state=json.loads((ROOT/'localization/multilingual/finalization/state.json').read_text())
    assert state['status']=='editorial-queue-finished-package-runtime-pending' and not state['alerts'] and not state.get('pid')
    assert len(finals)==24 and set(state['tasks'])==set(finals)-{'ru'}
    for loc,r in finals.items():
        assert sha(ROOT/r['path'])==r['sha256']
        if loc=='ru':continue
        task=state['tasks'][loc]
        review=json.loads(Path(task['editorialReview']).read_text())
        handoff=json.loads((ROOT/'localization/multilingual/finalization/locales'/loc/'independent-input.json').read_text())
        assert task['status']=='editorial-reviewed-package-runtime-pending'
        assert review['status']=='clean' and not review['findings']
        assert sha(Path(task['finalCandidate']))==review['candidateSha256']==sha(Path(handoff['candidate']))==r['sha256']
        assert sha(Path(handoff['closureIds']))==review['closureIdsSha256']
    return finals

def plan():
    graph=load('dependency-graph.json.gz');finals=acceptance()
    selected=[];uncertain=[]
    rows={loc:{row['uid']:row for l in (ROOT/r['path']).read_text().splitlines() if (row:=json.loads(l))} for loc,r in finals.items()}
    for name in sorted(graph['selected']):
        assert any(name.startswith(scope) for scope in graph['roots'])
        assert name not in graph['existingLinkedFiles']
        p=ROOT/name
        assert p.suffix in {'.json','.jsonl','.txt','.png','.jpg','.jpeg','.tsv','.csv','.log'}
        assert not p.is_symlink()
        if re.search(r'(prompt|instruction|template)',p.name,re.I):
            uncertain.append(name);continue
        # Unique source inventory discovered in a work copy is not disposable.
        if p.suffix=='.jsonl':
            parts=p.relative_to(ROOT).parts;loc=parts[parts.index('locales')+1]
            if loc in rows:
                mismatch=False
                for line in p.read_text().splitlines():
                    if not line.strip():continue
                    row=json.loads(line)
                    if isinstance(row,dict) and 'uid' in row and 'source' in row:
                        final=rows[loc].get(row['uid'])
                        if final is None or row['source']!=final['source']:mismatch=True
                if mismatch:uncertain.append(name);continue
        selected.append(rec(p))
    names={r['path'] for r in selected}
    assert not names & {r['path'] for r in finals.values()}
    protected=[]
    for base in ['localization','source','scripts','installer','dist','.tooling','.venv-localization']:
        for p in (ROOT/base).rglob('*'):
            if p.is_file() and not p.is_symlink() and not p.is_relative_to(HERE) and str(p.relative_to(ROOT)) not in names:
                protected.append(rec(p))
    inodes=collections.defaultdict(list)
    for r in selected:
        s=(ROOT/r['path']).stat();inodes[(s.st_dev,s.st_ino)].append(s)
    allocated=sum(ss[0].st_blocks*512 for ss in inodes.values() if len(ss)==ss[0].st_nlink)
    save('plan.json.gz',dict(selected=selected,protected=protected,uniqueSourceCopiesRetained=uncertain,estimatedAllocatedBytes=allocated))
    print(json.dumps(dict(selected=len(selected),logicalMiB=sum(r['bytes'] for r in selected)/1048576,estimatedAllocatedMiB=allocated/1048576,retained=len(protected),uniqueSourceCopiesRetained=len(uncertain))),flush=True)

def apply():
    p=load('plan.json.gz');acceptance()
    for r in p['protected']:check(r)
    for r in p['selected']:
        path=ROOT/r['path']
        assert all(not q.is_symlink() for q in [path,*[q for q in path.parents if ROOT in q.parents]])
        check(r)
    opened=subprocess.run(['/usr/sbin/lsof','-n','-P','-Fpn'],capture_output=True,text=True)
    assert opened.returncode in (0,1)
    assert not {str(ROOT/r['path']) for r in p['selected']} & {l[1:] for l in opened.stdout.splitlines() if l.startswith('n')}
    before=footprint()
    for r in p['selected']:
        check(r);(ROOT/r['path']).unlink()
    for r in p['protected']:check(r)
    finals=acceptance()
    assert all(not (ROOT/r['path']).exists() for r in p['selected'])
    save('result.json',dict(status='verified',removedFiles=len(p['selected']),logicalBytesRemoved=sum(r['bytes'] for r in p['selected']),
        retainedFilesVerified=len(p['protected']),acceptedFinalLocalesVerified=len(finals),independentReviewGatesVerified=23,
        estimatedAllocatedBytes=p['estimatedAllocatedBytes'],beforeKiB=before,afterKiB=footprint(),
        uniqueSourceCopiesRetained=p['uniqueSourceCopiesRetained']))
    print((HERE/'result.json').read_text())

if __name__=='__main__':{'plan':plan,'apply':apply}[sys.argv[1]]()
