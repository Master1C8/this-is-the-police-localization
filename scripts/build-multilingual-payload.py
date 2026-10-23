#!/usr/bin/env python3
"""Freeze current locale inputs and build a deduplicated, read-back-verified installer payload.

This does not author translations or credit editorial/runtime acceptance. The
original game, QA mappings, immutable candidates and live worker files are read-only.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
import UnityPy
import unity_legacy_metadata as legacy
from localization_inventory import source_rows, preserved_sources

SOURCE = Path('/Applications/This Is the Police.app')
DATA = Path('Contents/Resources/Data')
DOTNET = Path('/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/dotnet')

def sha(path):
    h = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1048576), b''): h.update(chunk)
    return h.hexdigest()

def module(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m

def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--output', type=Path, required=True)
    p.add_argument('--require-reviewed', action='store_true', help='Require all 23 additional locale candidates to match clean final independent reviews')
    a = p.parse_args(); out = a.output.resolve(); out.relative_to(ROOT/'localization/candidates')
    assert not out.exists(), 'Preserve previous runs'
    out.mkdir(); work = out/'build'; work.mkdir(); payload = out/'ModPayload'; payload.mkdir()
    for name in ['blobs', 'manifests', 'LICENSES']: (payload/name).mkdir()
    locales_path = ROOT/'localization/runtime-locales.json'
    locales = json.loads(locales_path.read_text())['locales']
    state_path = ROOT/'localization/multilingual/finalization/state.json'
    state = json.loads(state_path.read_text())
    if a.require_reviewed:
        assert state['status'] == 'editorial-queue-finished-package-runtime-pending' and not state['alerts'] and not state.get('pid')
        assert set(state['tasks']) == set(locales) - {'ru'}
        for loc, task in state['tasks'].items():
            assert task['status'] == 'editorial-reviewed-package-runtime-pending', (loc, 'Editorial acceptance missing')
            review = json.loads(Path(task['editorialReview']).read_text())
            handoff = json.loads((ROOT/'localization/multilingual/finalization/locales'/loc/'independent-input.json').read_text())
            assert review['status'] == 'clean' and not review['findings']
            assert sha(Path(task['finalCandidate'])) == review['candidateSha256'] == sha(Path(handoff['candidate']))
            assert sha(Path(handoff['closureIds'])) == review['closureIdsSha256']
    # Freeze the selection once; workers may continue publishing later versions.
    write(work/'runtime-locales.snapshot.json', json.loads(locales_path.read_text()))
    write(work/'editorial-state.snapshot.json', state)
    site_names = Path('/Users/antonkrutov/Desktop/SiteForMods/lib/language-data/site-locales.ts').read_text().split('export const SITE_LOCALE_NATIVE_NAMES:')[1].split('};')[0]
    names = {}
    for quoted, plain, value in re.findall(r'^\s*(?:"([^"]+)"|([\w-]+)):\s*"([^"]+)"', site_names, re.M): names[quoted or plain] = value
    exporter = module('installer_exporter', ROOT/'scripts/prepare-localization-assets.py')
    patcher = module('installer_patcher', ROOT/'scripts/build-ru-binary-payload.py')
    validator = module('installer_validator', ROOT/'scripts/validate-localization-assets.py')
    sources = source_rows(ROOT/'localization/assets'); preserved = preserved_sources(ROOT/'localization/assets')
    data_names = ['resources.assets','level5','level12','level13','level18','level20']
    identity = {'executableSha256':sha(SOURCE/'Contents/MacOS/Police'), 'globalGameManagersSha256':sha(SOURCE/DATA/'globalgamemanagers')}
    licenses = ROOT/'localization/candidates/release-fonts-ru-48c635e69d22-01/LICENSES'
    for f in licenses.iterdir():
        if f.is_file(): shutil.copyfile(f, payload/'LICENSES'/f.name)
    vendor = ROOT/'localization/fonts/vendor/noto-qa'
    for f in vendor.iterdir():
        if f.is_file() and f.suffix.lower() not in ['.ttf','.otf','.woff','.woff2']:
            shutil.copyfile(f, payload/'LICENSES'/('Noto-'+f.name))
    license_hashes = {f.name:sha(f) for f in (payload/'LICENSES').iterdir()}
    cache = {}; languages = []; receipts = []
    env = dict(os.environ, DOTNET_ROOT=str(DOTNET.parent))
    for i, (loc, cfg) in enumerate(locales.items(), 1):
        lane = work/loc; lane.mkdir()
        source_run = ROOT/cfg['qaSourceRun']; evidence_path = source_run/'evidence.json'
        evidence = json.loads(evidence_path.read_text()); app = Path(evidence['app']); app.relative_to(source_run)
        assert not evidence['adapter']['disposableQABridge']
        assert not (app/DATA/'Managed/PoliceProbeBridge.dll').exists()
        assert sha(app/DATA/'resources.assets') == evidence['patchedSha256']
        for f in evidence['adapter']['files']: assert sha(app/DATA/'Managed'/f['path']) == f['outputSha256']
        task = state['tasks'].get(loc, {})
        reviewed = task.get('status') == 'editorial-reviewed-package-runtime-pending'
        candidate = Path(task['finalCandidate']) if reviewed else ROOT/cfg['candidatePath']
        if not candidate.is_absolute(): candidate = ROOT/candidate
        candidate.relative_to(ROOT)
        shutil.copyfile(candidate, lane/'candidate.jsonl'); candidate_hash = sha(lane/'candidate.jsonl')
        rows = [json.loads(line) for line in (lane/'candidate.jsonl').read_text().splitlines()]
        validator.validate_candidate(sources, rows, preserved)
        ue = UnityPy.load(str(app/DATA/'resources.assets')); objects = {o.path_id:o for o in ue.objects}
        old_raw = {pid:o.get_raw_data() for pid,o in objects.items()}
        doc = exporter.parse_text(old_raw[39290], expected_slots=9)
        assert doc['languages'] == [10,15,30,14,28,34,6,22,cfg['runtimeValue']]
        main_rows = [r for r in rows if r['uid'].startswith('TextDatabase/')]
        extras = {r['id']:r for r in rows if r['uid'].startswith(('ui:','code:'))}
        old_targets = ''.join(r['values'][8] for r in doc['rows'])
        new_targets = ''.join(r['target'] for r in rows)
        # New alphabet coverage requires refreshed font preparation, never silently ship it.
        added_letters = {c for c in new_targets if c.isalpha()} - set(old_targets)
        assert not added_letters, (loc, 'New letters need font preparation', added_letters)
        original_slots = [r['values'][:8] for r in doc['rows']]
        for stored,row in zip(doc['rows'][:10235], main_rows):
            assert stored['id']==row['id'] and stored['ordinal']==row['ordinal'] and stored['values'][0]==row['source']
            stored['values'][8] = row['target']
        for stored in doc['rows'][10235:]: stored['values'][8] = extras.pop(stored['id'])['target']
        assert not extras and len(rows)==len(doc['rows'])==10297
        objects[39290].set_raw_data(exporter.encode_text(doc)); resources = lane/'resources.assets'
        resources.write_bytes(objects[39290].assets_file.save())
        rb = UnityPy.load(str(resources)); after = {o.path_id:o.get_raw_data() for o in rb.objects}
        assert old_raw.keys()==after.keys() and all(old_raw[k]==after[k] for k in old_raw if k!=39290)
        check = exporter.parse_text(after[39290], expected_slots=9)
        assert doc == check and [r['values'][:8] for r in check['rows']]==original_slots
        startup = lane/'Assembly-CSharp.dll'
        original_dll = app/DATA/'Managed/Assembly-CSharp.dll'
        subprocess.run([str(DOTNET),str(ROOT/'scripts/installer-language-adapter/bin/Debug/net8.0/InstallerLanguageAdapter.dll'),str(original_dll),sha(original_dll),str(startup),str(cfg['runtimeValue'])],env=env,check=True)
        entries=[]
        for name in data_names+['Managed/UnityEngine.dll','Managed/Assembly-CSharp.dll','Managed/VnrFontRuntime.dll']:
            src = SOURCE/DATA/name
            target = resources if name=='resources.assets' else startup if name=='Managed/Assembly-CSharp.dll' else app/DATA/name
            digest = sha(target); source_hash = sha(src) if src.exists() else None
            key = (source_hash, digest)
            if key not in cache:
                blob = payload/'blobs'/(digest+('.bsdiff' if source_hash else '.dll'))
                if source_hash:
                    result = patcher.make_patch(src,target,blob,name in data_names)
                else:
                    shutil.copyfile(target,blob); result={'sourceSha256':None,'outputSha256':digest}
                cache[key] = {'operation':'bspatch' if source_hash else 'new-file','payload':str(blob.relative_to(payload)),**result}
            entries.append({'path':str(DATA/name),**cache[key]})
        manifest={'schemaVersion':2,'game':'This Is the Police','version':'GOG macOS 1.1.3.0','siteLocale':loc,'runtimeLocale':cfg['runtimeLocale'], 'candidateSha256':candidate_hash,'entries':entries,'licenseFiles':license_hashes,'sourceAppIdentity':identity}
        relative='manifests/'+loc+'.json';write(payload/relative,manifest)
        languages.append({'siteLocale':loc,'runtimeLocale':cfg['runtimeLocale'],'displayName':names[loc],'manifest':relative})
        receipts.append({'locale':loc,'candidatePath':str(candidate.relative_to(ROOT)),'candidateSha256':candidate_hash,'editorial':'reviewed' if reviewed else 'pending','qaEvidenceSha256':sha(evidence_path),'allOriginalSlotsExact':True,'allTargetOccurrencesExact':True,'startupAdapter':json.loads(Path(str(startup)+'.json').read_text())})
        write(work/'progress.json',{'completed':i,'total':len(locales),'percent':round(i/len(locales)*100,1)})
        print(f'{i}/{len(locales)} ({i/len(locales):.0%}) {loc}: patches verified',flush=True)
        # Dispose only the exact generated resource file, after independent bspatch readback.
        resources.unlink()
    files={str(f.relative_to(payload)):sha(f) for f in payload.rglob('*') if f.is_file()}
    write(payload/'catalog.json',{'schemaVersion':1,'languages':languages,'files':files})
    write(out/'payload-receipt.json',{'status':'installer-development-payload','locales':receipts,'sourceIdentity':identity,'catalogSha256':sha(payload/'catalog.json'),'payloadBytes':sum(f.stat().st_size for f in payload.rglob('*') if f.is_file()),'builderSha256':sha(Path(__file__)),'boundary':'All patches independently restored; all eight official slots preserved; no source installation or save writes. Editorial snapshots and package/runtime checks remain distinct.'})
    print(json.dumps({'payload':str(payload),'locales':len(languages),'bytes':sum(f.stat().st_size for f in payload.rglob('*') if f.is_file())}),flush=True)

if __name__ == '__main__': main()
