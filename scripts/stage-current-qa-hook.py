#!/usr/bin/env python3
"""Clone a stopped current release probe and add only its verified disposable hook."""
import argparse
import copy
import hashlib
import json
import os
import re
import subprocess
from pathlib import Path
import UnityPy
import unity_legacy_metadata  # Preserve each legacy object's script identity on write.

ROOT = Path(__file__).resolve().parents[1]
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
p = argparse.ArgumentParser(description=__doc__)
p.add_argument('--source-run', type=Path, required=True)
p.add_argument('--hook', type=Path, required=True)
p.add_argument('--output', type=Path, required=True)
p.add_argument('--profile-name', required=True)
p.add_argument('--locale',default='ru')
p.add_argument('--offline-storefront',action='store_true',help='Disposable screenshot QA only: preserve SDK glue outside the app and use its original missing-SDK fallback')
p.add_argument('--resume-profile-from-run', type=Path)
p.add_argument('--english-control', action='store_true')
p.add_argument('--installed-fixture', type=Path, help='Verify and clone an actual installer output before adding disposable QA isolation')
p.add_argument('--installed-payload', type=Path, help='Exact installer payload directory pinned by fixture readback')
a = p.parse_args()
source, hook, out = [x.resolve() for x in [a.source_run, a.hook, a.output]]
source.relative_to(ROOT/'localization/candidates')
hook.relative_to(ROOT/'localization/probes')
out.relative_to(ROOT/'localization/candidates')
assert not out.exists() and re.fullmatch(r'PoliceRUProbe[A-Za-z0-9_-]+', a.profile_name)
profile = Path.home()/'Library/Application Support/VNRevivalQA'/a.profile_name
resume = None
if a.resume_profile_from_run:
    previous = a.resume_profile_from_run.resolve()
    previous.relative_to(ROOT/'localization/candidates')
    prior = json.loads((previous/'evidence.json').read_text())
    cleanup_path = previous/prior['cleanupReceipt']
    cleanup = json.loads(cleanup_path.read_text())
    assert prior['processStoppedVerified'] and cleanup['allExactPathProcessesStopped']
    assert cleanup['allOwnerProfilesExact'] and not cleanup['campaignSaveCreated']
    assert Path(prior['profile']) == profile and profile.is_dir() and not profile.is_symlink()
    resume = {'previousRun':str(previous),'cleanupSha256':sha(cleanup_path),
              'expectedFiles':cleanup['qaProfileFiles']}
else:
    assert not profile.exists()
e = json.loads((source/'evidence.json').read_text())
assert (e['processStoppedVerified'] or (not (source/'launch-intent.json').exists() and not e.get('pid')))
assert not e['adapter']['disposableQABridge']
runtime_manifest=Path(os.environ.get('POLICE_CAPTURE_RUNTIME_MANIFEST',str(ROOT/'localization/runtime-locales.json'))).resolve()
runtime_manifest.relative_to(ROOT)
catalog=json.loads(runtime_manifest.read_text())['locales']
assert a.locale in catalog, 'Locale runtime adapter is not prepared'
locale=catalog[a.locale]
candidate=locale.get('candidatePath','localization/ru/text.ru.draft.jsonl' if a.locale=='ru' else None)
assert candidate, 'Canonical candidatePath required for a runtime locale'
candidate_path=(ROOT/candidate).resolve();candidate_path.relative_to(ROOT)
assert e['candidateSha256'] == sha(candidate_path)
assert e['runtimeLocale']==locale['runtimeLocale']
original = Path(e['app']); data = original/'Contents/Resources/Data'
assert sha(data/'resources.assets') == e['patchedSha256']
assert not (data/'Managed/PoliceProbeBridge.dll').exists()
for record in e['adapter']['files']:
    assert sha(data/'Managed'/record['path']) == record['outputSha256']
h = json.loads((hook/'qa-hook-evidence.json').read_text())
assert h['mustNotShip'] and h['releaseInstructionProjectionExact']
assert sha(data/'Managed/Assembly-CSharp.dll') == h['releaseAssemblySha256']
for name, key in [('Assembly-CSharp.dll','outputAssemblySha256'), ('PoliceProbeBridge.dll','bridgeSha256')]:
    assert sha(hook/name) == h[key]
installed = None
clone_source = original
if a.installed_fixture:
    assert a.installed_payload
    fixture = a.installed_fixture.resolve()
    fixture.relative_to(ROOT/'localization/candidates')
    readback_path = fixture/'full-install-readback.json'
    readback = json.loads(readback_path.read_text())
    assert readback['status']=='pass' and readback['sourceUnchanged']
    clone_source = Path(readback['installedApp'])
    clone_source.relative_to(fixture)
    inventory = {str(f.relative_to(clone_source)):sha(f) for f in clone_source.rglob('*') if f.is_file()}
    assert inventory == readback['installedInventory'], 'Installed fixture changed since verified installation'
    payload = a.installed_payload.resolve()
    payload.relative_to(ROOT/'dist')
    manifest = json.loads((payload/'manifest.json').read_text())
    assert sha(payload/'manifest.json') == readback['payloadManifestSha256']
    assert manifest['candidateSha256'] == e['candidateSha256']
    for row in manifest['entries']:
        assert inventory[row['path']] == row['outputSha256']
        assert sha(original/row['path']) == row['outputSha256'], 'Installed output differs from runtime reference'
    installed = {'fixture':str(fixture),'readbackSha256':sha(readback_path),
                 'payloadManifestSha256':readback['payloadManifestSha256'],
                 'installedFilesVerified':len(inventory),'allPayloadOutputsEqualReference':True}
out.mkdir(parents=True)
app = out/'Police RU Probe.app'
subprocess.run(['/bin/cp','-cR',str(clone_source),str(app)], check=True)
if installed:
    # Only the disposable clone receives QA app/profile identity, never the
    # installed fixture. Runtime payload entries retain installed bytes.
    (app/'Contents/Info.plist').write_bytes((original/'Contents/Info.plist').read_bytes())
target = app/'Contents/Resources/Data'
if a.offline_storefront:
    paths=['Contents/Frameworks/MonoEmbedRuntime/osx/libGalaxyCSharpGlue.dylib','Contents/Plugins/Galaxy.bundle/Contents/MacOS/libGalaxyCSharpGlue.dylib']
    held=out/'offline-storefront';held.mkdir();records=[]
    for index,relative in enumerate(paths):
        file=app/relative;canonical=Path('/Applications/This Is the Police.app')/relative
        assert file.is_file() and not file.is_symlink() and sha(file)==sha(canonical),'Unexpected storefront SDK version'
        saved=held/(str(index)+'-'+file.name);digest=sha(file);file.rename(saved)
        records.append({'appRelativePath':relative,'heldPath':str(saved),'sha256':digest})
    e['offlineStorefront']={'movedFiles':records,'scope':'Stopped disposable QA clone only; original missing-SDK catch/fallback. No account, network, achievement or storefront integration tested. Restore after exact process shutdown.','originalInstallationChanged':False}
for name in ['Assembly-CSharp.dll','PoliceProbeBridge.dll']:
    (target/'Managed'/name).write_bytes((hook/name).read_bytes())
settings = target/'globalgamemanagers'
env = UnityPy.load(str(settings))
obj = next(o for o in env.objects if o.type.name == 'PlayerSettings')
values = obj.read_typetree()
if installed:
    assert values['companyName'] == 'Weappy'
    values['companyName'] = 'VNRevivalQA'
else:
    assert values['companyName'] == 'VNRevivalQA'
values['productName'] = a.profile_name
assert 'runInBackground' in values
values['runInBackground'] = 1
obj.save_typetree(values)
settings.write_bytes(obj.assets_file.save())
(out/'Settings.xml').write_bytes((profile/'Settings.xml' if resume else source/'Settings.xml').read_bytes())
if a.english_control:
    assert not resume, 'English control requires a fresh separate profile'
    config=(out/'Settings.xml').read_bytes()
    encoding='utf-16' if config.startswith((b'\xff\xfe',b'\xfe\xff')) else 'utf-8'
    config_text=config.decode(encoding);assert config_text.count('RussianVNRevival')==1
    (out/'Settings.xml').write_bytes(config_text.replace('RussianVNRevival','English').encode(encoding))
result = copy.deepcopy(e)
for key in ['pid','launchIntentId','cleanupReceipt']:
    result.pop(key,None)
result.update(app=str(app),profile=str(profile),profilePrepared=False,processStoppedVerified=False,
              runtime='not-launched',status='current-release-with-one-disposable-QA-hook-runtime-pending')
result['localeConfigSha256'] = sha(out/'Settings.xml')
result['qaGlobalGameManagersSha256'] = sha(settings)
result['qaEngineSettings'] = 'runInBackground=1 only in disposable probe; final game payload unchanged.'
if installed: result['installedPackageProjection'] = installed
if a.english_control:
    result['runtimeLocale']='English'
    result['controlKind']='localized-assets-english-with-single-disposable-hook'
result['adapter']['disposableQABridge'] = True
result['adapter']['qaBridgeSha256'] = h['bridgeSha256']
for record in result['adapter']['files']:
    if record['path'] == 'Assembly-CSharp.dll': record['outputSha256'] = h['outputAssemblySha256']
result['qaHook'] = dict(evidence=str(hook/'qa-hook-evidence.json'),sha256=sha(hook/'qa-hook-evidence.json'),mustNotShip=True)
if resume: result['resumeProfile'] = resume
(out/'evidence.json').write_text(json.dumps(result,indent=2)+'\n')
receipt = {'kind':'current-release-disposable-hook-staging','candidateSha256':e['candidateSha256'],
           'sourceRun':str(source),
           'sourceRunEvidenceSha256':sha(source/'evidence.json'),'hook':h,
           'resourcesExact':sha(target/'resources.assets') == e['patchedSha256'],
           'profile':str(profile),'profileCreated':False,'runtime':'not-run',
           'boundary':'Only InputManager.Update receives one bridge call. QA product/profile isolated; release resources, locale adapters, display bindings and automatic font instructions remain exact after removing that call.',
           'scriptSha256':sha(Path(__file__))}
if installed: receipt['installedPackageProjection'] = installed
(out/'qa-staging.json').write_text(json.dumps(receipt,indent=2)+'\n')
print(json.dumps({'run':str(out),'profile':str(profile),'mustNotShip':True}))
