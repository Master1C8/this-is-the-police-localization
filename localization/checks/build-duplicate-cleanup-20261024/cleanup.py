"""One-time execution of the owner's reviewed 337 MiB build-copy selection."""
from pathlib import Path
import collections
import gzip
import importlib.util
import json
import subprocess
import sys
sys.dont_write_bytecode=True
ROOT=Path(__file__).resolve().parents[3]
HERE=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('preservation_helpers',HERE.parent/'duplicate-cleanup-20261024/cleanup.py')
helpers=importlib.util.module_from_spec(spec);spec.loader.exec_module(helpers)
sha,rec,check=helpers.sha,helpers.rec,helpers.check

def save(name,obj):
    if name.endswith('.gz'):
        with gzip.open(HERE/name,'wt',encoding='utf-8') as f:json.dump(obj,f,separators=(',',':'))
    else:(HERE/name).write_text(json.dumps(obj,indent=2)+'\n')

def load(name):
    if name.endswith('.gz'):
        with gzip.open(HERE/name,'rt',encoding='utf-8') as f:return json.load(f)
    return json.loads((HERE/name).read_text())

def footprint():return int(subprocess.check_output(['du','-sk',str(ROOT)],text=True).split()[0])

def released_inputs():
    catalogs={
        'localization/candidates/multilingual-editorial-ready-20261023-01/ModPayload':'23539e116632c38f72679e118b5c458ad3e4ec6ec74e1f90f35eb02df189fe2a',
        'localization/candidates/windows-installer-bindings-20261023-01/ModPayload':'9cc7dd869dd0185e8ece3142298f75361c47e583b21583bf0f5dd79285e36380'}
    for name,digest in catalogs.items():
        p=ROOT/name;assert sha(p/'catalog.json')==digest
        c=json.loads((p/'catalog.json').read_text());assert len(c['languages'])==24
        for n,h in c['files'].items():assert sha(p/n)==h
    finals=json.loads((ROOT/'localization/checks/translation-history-cleanup-20261024/final-translations.json').read_text())
    for loc,r in finals.items():
        assert sha(ROOT/r['path'])==r['sha256']
        for name in catalogs:
            m=json.loads((ROOT/name/'manifests'/(loc+'.json')).read_text())
            assert m['candidateSha256']==r['sha256']
    return finals

def plan():
    audit=load('reviewed-selection.json');assert len(audit['selected'])==1414
    assert collections.Counter(x['kind'] for x in audit['selected'].values())=={'duplicate generated artifact':1397,'obsolete build translation':17}
    finals=released_inputs()
    rows={loc:{r['uid']:r for line in (ROOT/x['path']).read_text().splitlines() if (r:=json.loads(line))} for loc,x in finals.items()}
    names=set(audit['selected']);selected=[];keepers={}
    refs=[ROOT/'README.md',ROOT/'localization/checkpoint.json',ROOT/'localization/runtime-locales.json']
    refs+=[p for b in ['scripts','installer'] for p in (ROOT/b).rglob('*') if p.is_file() and p.suffix in {'.py','.cs','.swift','.ps1','.sh','.c','.json'}]
    texts=[p.read_text(errors='replace') for p in refs]
    for name,x in sorted(audit['selected'].items()):
        assert name.startswith('localization/candidates/') and '/ModPayload/' not in name
        assert not any(name in t for t in texts),name
        p=ROOT/name;assert p.is_file() and not p.is_symlink()
        assert p.suffix in {'.png','.tsv','.bsdiff','.jsonl'}
        r=rec(p);assert r['sha256']==x['sha256'],name
        keeper=ROOT/x['keeper'];assert x['keeper'] not in names
        kr=rec(keeper)
        if x['kind']=='duplicate generated artifact':
            assert r['sha256']==kr['sha256'] and r['bytes']==kr['bytes']
            lane='/'.join(name.split('/')[:3]);assert not any(lane in t for t in texts),lane
        else:
            loc=p.parent.name;assert kr['path']==finals[loc]['path']
            old=[json.loads(line) for line in p.read_text().splitlines()]
            assert len(old)==10297 and len({v['uid'] for v in old})==10297
            assert all({k:v for k,v in row.items() if k!='target'}=={k:v for k,v in rows[loc].get(row['uid'],{}).items() if k!='target'} for row in old)
        keepers[kr['path']]=kr;r['keeper']=kr['path'];r['kind']=x['kind'];selected.append(r)
    protected=[]
    for base in ['localization','source','scripts','installer','dist','.tooling','.venv-localization']:
        for p in (ROOT/base).rglob('*'):
            if p.is_file() and not p.is_symlink() and not p.is_relative_to(HERE) and str(p.relative_to(ROOT)) not in names:protected.append(rec(p))
    inodes=collections.defaultdict(list)
    for name in names:
        s=(ROOT/name).stat();inodes[(s.st_dev,s.st_ino)].append(s)
    allocated=sum(ss[0].st_blocks*512 for ss in inodes.values() if len(ss)==ss[0].st_nlink)
    assert allocated==sum(x['allocatedBytes'] for x in audit['categories'].values())
    save('plan.json.gz',dict(selected=selected,protected=protected,keepers=list(keepers.values()),estimatedAllocatedBytes=allocated))
    print(json.dumps(dict(selected=len(selected),retained=len(protected),keepers=len(keepers),estimatedAllocatedMiB=allocated/1048576)),flush=True)

def apply():
    p=load('plan.json.gz');released_inputs()
    for r in p['protected']:check(r)
    for r in p['keepers']:check(r)
    for r in p['selected']:
        path=ROOT/r['path'];assert all(not q.is_symlink() for q in [path,*[q for q in path.parents if ROOT in q.parents]])
        check({k:v for k,v in r.items() if k not in {'kind','keeper'}})
    opened=subprocess.run(['/usr/sbin/lsof','-n','-P','-Fpn'],capture_output=True,text=True)
    assert opened.returncode in (0,1)
    assert not {str(ROOT/r['path']) for r in p['selected']} & {line[1:] for line in opened.stdout.splitlines() if line.startswith('n')}
    before=footprint()
    for r in p['selected']:
        check({k:v for k,v in r.items() if k not in {'kind','keeper'}});(ROOT/r['path']).unlink()
    for r in p['protected']:check(r)
    for r in p['keepers']:check(r)
    released_inputs()
    assert all(not (ROOT/r['path']).exists() for r in p['selected'])
    save('result.json',dict(status='verified',removedFiles=len(p['selected']),removedGeneratedDuplicates=1397,removedObsoleteBuildTranslations=17,
        retainedFilesVerified=len(p['protected']),retainedKeepersVerified=len(p['keepers']),acceptedFinalLanguagesVerified=24,releasedPayloadsVerified=2,
        logicalBytesRemoved=sum(r['bytes'] for r in p['selected']),estimatedAllocatedBytes=p['estimatedAllocatedBytes'],beforeKiB=before,afterKiB=footprint()))
    print((HERE/'result.json').read_text())

if __name__=='__main__':{'plan':plan,'apply':apply}[sys.argv[1]]()
