#!/usr/bin/env python3
"""Build an isolated, synthetic RU renderer probe; no translated game wording."""
import argparse
import hashlib
import importlib.util
import json
import plistlib
import subprocess
import re
from pathlib import Path
import UnityPy
import unity_legacy_metadata

ROOT = Path(__file__).resolve().parents[1]
ORIGINAL = Path('/Applications/This Is the Police.app')
COMPANY = 'VNRevivalQA'
SAMPLES = {
    'LocalizedLanguageName': 'Русский (VN Revival)',
    'NewGame': 'ЁЖИК — «ЩУКА»',
    'Continue': 'ЙЦУКЕН 0123456789',
    'Options': 'ёЁ йЙ ъЪ ыЫ ьЬ',
    'Exit': 'ЖЩЦЧШ ЭЮЯ',
    'SCENE1666_TEXT': 'Проверка кириллицы: Ёжик, йод, подъезд, съёмка. «Щука» — 0123456789. Перенос длинной строки и пробелы.',
    'SCENE1667_TEXT': 'Следующая реплика: ЖЩЦЧШ, ёЁ, йЙ, ъЪ, ыЫ, ьЬ. Проверка смены субтитров.',
}

def sha(path):
    h = hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda: f.read(1024*1024), b''):
            h.update(b)
    return h.hexdigest()

def objects(env):
    return {o.path_id: o.get_raw_data() for o in env.objects}

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--output', type=Path, required=True)
    ap.add_argument('--prepare-profile', action='store_true')
    ap.add_argument('--adapter', type=Path, required=True)
    ap.add_argument('--locale', choices=['ru'], required=True)
    ap.add_argument('--profile-name', required=True)
    ap.add_argument('--music-samples', action='store_true', help='Use synthetic Cyrillic record titles to exercise native cassette handwriting')
    ap.add_argument('--story-samples', action='store_true', help='Bounded S05 narration and native choice label fixture')
    ap.add_argument('--candidate', type=Path, help='Use a validated complete authored candidate main table instead of synthetic samples; UI/code addenda remain separate')
    a = ap.parse_args()
    locale_config=json.loads((ROOT/'localization/runtime-locales.json').read_text())
    locale=locale_config['locales'][a.locale]
    assert locale['runtimeValue']==1000 and locale['runtimeLocale']=='RussianVNRevival'
    assert locale['slotIndex']==8 and locale['preserveAllOriginalSlots'] and locale['preserveBuiltInRussian']
    out = a.output.resolve()
    out.relative_to(ROOT)
    product=a.profile_name
    assert re.fullmatch(r'PoliceRUProbe[A-Za-z0-9_-]+',product), 'A unique task-owned profile name is required'
    profile=Path.home()/'Library/Application Support'/COMPANY/product
    if out.exists():
        raise SystemExit('Refusing to overwrite an existing probe run')
    if profile.exists():
        raise SystemExit('Probe profile already exists; reconcile its prior run first')
    out.mkdir(parents=True)
    app = out / 'Police RU Probe.app'
    subprocess.run(['/bin/cp', '-cR', str(ORIGINAL), str(app)], check=True)
    data = app / 'Contents/Resources/Data'
    spec = importlib.util.spec_from_file_location('exporter', ROOT/'scripts/prepare-localization-assets.py')
    exporter = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(exporter)
    source_path = ORIGINAL/'Contents/Resources/Data/resources.assets'
    expected = '79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c'
    assert sha(source_path) == expected, 'Source version changed'
    env = UnityPy.load(str(source_path))
    before = objects(env)
    text_obj = next(o for o in env.objects if o.path_id == 39290)
    doc = exporter.parse_text(before[39290])
    samples=dict(SAMPLES)
    candidate_sha=None
    if a.candidate:
        assert not a.story_samples and not a.music_samples, 'Do not mix synthetic wording with the authored candidate'
        from localization_inventory import source_rows,preserved_sources
        candidate=[json.loads(line) for line in a.candidate.read_text().splitlines()]
        validator_spec=importlib.util.spec_from_file_location('validator',ROOT/'scripts/validate-localization-assets.py')
        validator=importlib.util.module_from_spec(validator_spec);validator_spec.loader.exec_module(validator)
        validator.validate_candidate(source_rows(ROOT/'localization/assets'),candidate,preserved_sources(ROOT/'localization/assets'))
        main=[row for row in candidate if row['uid'].startswith('TextDatabase/')]
        assert len(main)==len(doc['rows'])==10235
        for src,dst in zip(doc['rows'],main):
            assert src['ordinal']==dst['ordinal'] and src['id']==dst['id'] and src['values'][0]==dst['source']
        samples={row['id']:row['target'] for row in main}
        assert len(samples)==10210
        candidate_sha=sha(a.candidate)
    if a.story_samples:
        samples.update({
            'Scene05Choice1':'Ёжик — согласиться помочь',
            'Scene05Choice2':'Щука — отказаться от помощи',
            'SCENE0174_TEXT':'Проверка кириллицы: Ёжик, йод, подъезд, съёмка. «Щука» — 0123456789. Длинная реплика должна переноситься и оставаться читаемой в настоящей сюжетной сцене.',
            'SCENE0175_TEXT':'Следующая реплика: ЖЩЦЧШ, ёЁ, йЙ, ъЪ, ыЫ, ьЬ. Проверяем смену текста перед выбором.',
            'SCENE0223_TEXT':'Джек: Проверка реплики с именем говорящего: Ёжик, йод, подъезд, съёмка. «Щука» — 0123456789.',
        })
        matched=[r for r in doc['rows'] if r['id'] in {'Scene05Choice1','Scene05Choice2','SCENE0174_TEXT','SCENE0175_TEXT','SCENE0223_TEXT'}]
        assert len(matched)==5 and all(not exporter.TOKENS.findall(r['values'][0]) for r in matched)
        speaker=next(r for r in matched if r['id']=='SCENE0223_TEXT')
        assert speaker['values'][0].startswith('JACK:') and samples['SCENE0223_TEXT'].startswith('Джек:')
    music_sample_keys=[]
    if a.music_samples:
        for row in doc['rows']:
            if re.fullmatch(r'VINYL\d{4}_TITLE',row['id']):
                assert not exporter.TOKENS.findall(row['values'][0]), 'Unexpected control syntax in music title probe'
                samples[row['id']]='Ёжик — «Щука»'
                music_sample_keys.append(row['id'])
        assert music_sample_keys, 'No music title source rows found'
    assert doc['languages']==locale_config['originalLanguageIds']
    assert exporter.encode_text(doc) == before[39290]
    noop_path = out/'noop.resources.assets'
    noop_path.write_bytes(text_obj.assets_file.save())
    assert objects(UnityPy.load(str(noop_path))) == before
    # Never print or consult shipped Russian wording. Preserve all eight slots
    # mechanically and append an independently identified ninth locale.
    for row in doc['rows']:
        row['values'].append(samples.get(row['id'], row['values'][0]))
    doc['languages'].append(1000)
    replacement = exporter.encode_text(doc)
    text_obj.set_raw_data(replacement)
    rebuilt = text_obj.assets_file.save()
    target = data/'resources.assets'
    target.write_bytes(rebuilt)
    after = objects(UnityPy.load(str(target)))
    assert before.keys() == after.keys()
    changed = [k for k in before if before[k] != after[k]]
    assert changed == [39290], changed
    assert after[39290] == replacement
    parsed = exporter.parse_text(after[39290], expected_slots=9)
    original = exporter.parse_text(before[39290])
    assert parsed['languages'] == original['languages']+[1000]
    assert all(parsed[k]==original[k] for k in ['headerHex','name','defaultLanguage'])
    for src, dst in zip(original['rows'], parsed['rows']):
        assert src['ordinal'] == dst['ordinal'] and src['id'] == dst['id']
        assert src['values'] == dst['values'][:8]
        assert dst['values'][8] == samples.get(src['id'], src['values'][0])
    adapter = json.loads((a.adapter/'adapter-evidence.json').read_text())
    assert adapter['runtimeValue']==1000 and adapter['enumXmlRoundtrip']
    for f in adapter['files']:
        assert sha(data/'Managed'/f['path']) == f['sourceSha256']
        assert sha(a.adapter/f['path']) == f['outputSha256']
        (data/'Managed'/f['path']).write_bytes((a.adapter/f['path']).read_bytes())
    if adapter.get('disposableQABridge'):
        bridge=a.adapter/'PoliceProbeBridge.dll'
        assert sha(bridge)==adapter['qaBridgeSha256']
        (data/'Managed'/bridge.name).write_bytes(bridge.read_bytes())
    # A unique Unity company/product and bundle prevent use of owner saves/prefs.
    global_path = data/'globalgamemanagers'
    ge = UnityPy.load(str(global_path))
    player = next(o for o in ge.objects if o.type.name=='PlayerSettings')
    settings = player.read_typetree()
    settings.update(companyName=COMPANY, productName=product,
                    bundleIdentifier='fun.vnrevival.qa.police.ru',
                    defaultIsFullScreen=False, defaultScreenWidth=1440,
                    defaultScreenHeight=900, submitAnalytics=False)
    settings['runInBackground']=True # Disposable QA must progress without stealing owner focus.
    player.save_typetree(settings)
    global_path.write_bytes(player.assets_file.save())
    verify = next(o for o in UnityPy.load(str(global_path)).objects if o.type.name=='PlayerSettings').read_typetree()
    assert verify['companyName']==COMPANY and verify['productName']==product
    info = app/'Contents/Info.plist'
    plist = plistlib.loads(info.read_bytes())
    plist.update(CFBundleIdentifier='fun.vnrevival.qa.police.ru', CFBundleName='Police RU Probe')
    info.write_bytes(plistlib.dumps(plist))
    profile_xml = '''<?xml version="1.0" encoding="utf-16"?>
<GameSettings><Width>1440</Width><Height>900</Height><IsFullScreen>false</IsFullScreen>
<VSync>true</VSync><AntiAliasing>0</AntiAliasing><TextureLOD>1</TextureLOD><FXQuality>1</FXQuality>
<AberrationEffect>false</AberrationEffect><SFXVolume>0</SFXVolume><MusicVolume>0</MusicVolume>
<CutscenesVolume>0</CutscenesVolume><Language>RussianVNRevival</Language><GamepadInput>false</GamepadInput>
<Vibration>false</Vibration><GamepadSound>false</GamepadSound><UseCustomCursor>false</UseCustomCursor>
<CreditsEnabled>false</CreditsEnabled><ComicsEnabled>false</ComicsEnabled><SandboxEnabled>false</SandboxEnabled>
<DonePerformaceTest>true</DonePerformaceTest><SafeArea>1</SafeArea></GameSettings>'''
    (out/'Settings.xml').write_bytes(profile_xml.encode('utf-16'))
    if a.prepare_profile:
        profile.mkdir(parents=True)
        (profile/'Settings.xml').write_bytes((out/'Settings.xml').read_bytes())
    receipt = dict(status='container-readback-passed-runtime-pending',
        sourceSha256=expected, patchedSha256=sha(target),
        objectsCompared=len(before), changedObjectIds=changed,
        noopContainerAllObjectsExact=True,
        allEightOriginalLanguageSlotsExact=True, appendedSlot=8, runtimeLocale='RussianVNRevival',
        syntheticProbeRows=0 if a.candidate else len(parsed['rows']), adapter=adapter,
        officialRussianWordingConsulted=False, samples=samples,
        nativeMusicTitleSampleKeys=music_sample_keys,
        app=str(app), profile=str(profile), profilePrepared=a.prepare_profile,
        originalInstallationModified=False, screenshots=[],
        builderSha256=sha(Path(__file__)))
    receipt['localeConfigSha256']=sha(ROOT/'localization/runtime-locales.json')
    if a.candidate:
        receipt.update(candidateSha256=candidate_sha,localizedMainOccurrences=len(parsed['rows']),
            candidateScope='Complete main10235 table only;47serialized UI and15code addendum occurrences require separate bindings.',
            editorialAcceptance='pending dependency review; author correction candidate, not a release',
            fontAcceptance='Separate font candidate loading and actual-game visual checks required')
    (out/'evidence.json').write_text(json.dumps(receipt, indent=2, ensure_ascii=False)+'\n')
    # A full candidate contains thousands of authored strings. Keep them in the
    # pinned evidence file rather than flooding the tool log with another corpus.
    summary={key:value for key,value in receipt.items() if key!='samples'}
    summary['boundSampleKeys']=len(samples)
    print(json.dumps(summary, ensure_ascii=False, indent=2))

if __name__=='__main__': main()
