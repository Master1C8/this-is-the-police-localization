#!/usr/bin/env python3
"""Build BSDIFF40 payloads from verified serialized-object spans; verify with bspatch.

No translation generation. Original installation is read-only. This produces a
candidate payload, not editorial acceptance or permission to install/release it.
"""
import argparse
import bz2
import hashlib
import json
import shutil
import subprocess
import struct
from pathlib import Path
import UnityPy
import unity_legacy_metadata as legacy

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path('/Applications/This Is the Police.app')
DATA = Path('Contents/Resources/Data')

def sha_bytes(data):
    return hashlib.sha256(data).hexdigest()

def sha(path):
    return sha_bytes(path.read_bytes())

def offtout(value):
    # BSDIFF40 uses little-endian sign/magnitude, not signed two's complement.
    raw = bytearray(abs(value).to_bytes(8, 'little'))
    assert raw[7] < 128
    if value < 0:
        raw[7] |= 128
    return bytes(raw)

def text_database_spans(old, new, old_offset, new_offset):
    """Copy exact original columns, not the whole changed nine-language object."""
    def layout(raw):
        pos = 28
        def integer():
            nonlocal pos
            value = struct.unpack_from('<i', raw, pos)[0]; pos += 4; return value
        def string():
            nonlocal pos
            length = integer(); assert 0 <= length <= len(raw)-pos
            value = raw[pos:pos+length]; pos = (pos+length+3)&~3; return value
        assert string() == b'TextDatabase'
        count = integer(); rows = []; header_end = pos
        for _ in range(count):
            start = pos; key = string(); assert integer() == 9
            for _ in range(8): string()
            target_start = pos; string(); rows.append((key,start,target_start,pos))
        footer = pos; assert integer() == 9
        langs = [integer() for _ in range(9)]; default = integer(); assert pos == len(raw)
        return header_end, rows, footer, langs, default
    ah, ar, af, al, ad = layout(old); bh, br, bf, bl, bd = layout(new)
    assert len(ar)==len(br) and al[:8]==bl[:8] and ad==bd
    spans=[]
    def segment(a_start,a_end,b_start,b_end):
        if old[a_start:a_end] == new[b_start:b_end]: spans.append(('copy',old_offset+a_start,a_end-a_start))
        else: spans.append(('literal',new_offset+b_start,b_end-b_start))
    segment(0,ah,0,bh)
    for a,b in zip(ar,br):
        assert a[0]==b[0] and old[a[1]:a[2]]==new[b[1]:b[2]],'Original language columns changed'
        segment(a[1],a[2],b[1],b[2]);segment(a[2],a[3],b[2],b[3])
    segment(af,len(old),bf,len(new))
    assert sum(x[2] for x in spans)==len(new)
    return spans

def serialized_spans(source, target, old, new, split_text_database=False):
    before = UnityPy.load(str(source))
    after = UnityPy.load(str(target))
    original = {o.path_id: o for o in before.objects}
    objects = sorted(after.objects, key=lambda o: o.byte_start)
    cursor = 0
    spans = []
    copied = 0
    for obj in objects:
        start, size = obj.byte_start, obj.byte_size
        assert cursor <= start <= start + size <= len(new)
        if start > cursor:
            spans.append(('literal', cursor, start-cursor))
        prior = original.get(obj.path_id)
        # Verify offset semantics against the independent object reader.
        assert new[start:start+size] == obj.get_raw_data()
        if prior is not None:
            assert old[prior.byte_start:prior.byte_start+prior.byte_size] == prior.get_raw_data()
        if split_text_database and obj.path_id == 39290:
            assert prior is not None
            spans.extend(text_database_spans(prior.get_raw_data(),obj.get_raw_data(),prior.byte_start,start))
        elif prior is not None and prior.byte_size == size and old[prior.byte_start:prior.byte_start+size] == new[start:start+size]:
            spans.append(('copy', prior.byte_start, size))
            copied += 1
        else:
            spans.append(('literal', start, size))
        cursor = start+size
    if cursor < len(new):
        spans.append(('literal', cursor, len(new)-cursor))
    assert sum(s[2] for s in spans) == len(new)
    return spans, {'objects': len(objects), 'exactOriginalObjectsCopied': copied}

def make_patch(source, target, patch, serialized, split_text_database=False):
    old, new = source.read_bytes(), target.read_bytes()
    spans, stats = serialized_spans(source, target, old, new, split_text_database) if serialized else ([('literal', 0, len(new))], {})
    controls, extra = bytearray(), bz2.BZ2Compressor(9)
    diff = bz2.BZ2Compressor(9)
    extra_parts, diff_parts = [], []
    old_position = 0
    zero = bytes(65536)
    for kind, offset, length in spans:
        if kind == 'copy':
            if old_position != offset:
                controls.extend(offtout(0)+offtout(0)+offtout(offset-old_position))
            controls.extend(offtout(length)+offtout(0)+offtout(0))
            old_position = offset+length
            remaining = length
            while remaining:
                count = min(remaining, len(zero))
                part = diff.compress(zero[:count])
                if part: diff_parts.append(part)
                remaining -= count
        else:
            controls.extend(offtout(0)+offtout(length)+offtout(0))
            part = extra.compress(new[offset:offset+length])
            if part: extra_parts.append(part)
    ctrl = bz2.compress(bytes(controls), compresslevel=9)
    diff_parts.append(diff.flush())
    extra_parts.append(extra.flush())
    diff_data, extra_data = b''.join(diff_parts), b''.join(extra_parts)
    with patch.open('xb') as stream:
        stream.write(b'BSDIFF40'+offtout(len(ctrl))+offtout(len(diff_data))+offtout(len(new)))
        stream.write(ctrl); stream.write(diff_data); stream.write(extra_data)
    restored = patch.with_suffix('.readback')
    subprocess.run(['/usr/bin/bspatch', str(source), str(restored), str(patch)], check=True)
    assert restored.read_bytes() == new, 'Independent bspatch output differs'
    restored.unlink()  # Task-owned temporary readback, exact identity just verified.
    return {'sourceSha256':sha_bytes(old), 'outputSha256':sha_bytes(new),
            'patchSha256':sha(patch), 'patchBytes':patch.stat().st_size,
            'outputBytes':len(new), 'bspatchReadback':'byte-exact', **stats}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--run', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    run, output = args.run.resolve(), args.output.resolve()
    run.relative_to(ROOT/'localization/candidates')
    output.relative_to(ROOT/'localization/candidates')
    assert not output.exists(), 'Preserve prior payload and reconcile its receipt'
    evidence = json.loads((run/'evidence.json').read_text())
    assert evidence['candidateSha256'] == sha(ROOT/'localization/ru/text.ru.draft.jsonl')
    assert evidence['adapter']['disposableQABridge'] is False
    assert evidence['allEightOriginalLanguageSlotsExact']
    app = Path(evidence['app']); app.relative_to(run)
    assert not (app/DATA/'Managed/PoliceProbeBridge.dll').exists()
    assert sha(SOURCE/DATA/'resources.assets') == evidence['sourceSha256']
    assert sha(app/DATA/'resources.assets') == evidence['patchedSha256']
    for record in evidence['adapter']['files']:
        assert sha(app/DATA/'Managed'/record['path']) == record['outputSha256']
    historical = ROOT/'localization/candidates/ru-unhooked-48c635e69d22-01/unhooked-build-receipt.json'
    inherited = json.loads(historical.read_text())['sourceAssetPayloadEqualsTestedQA']
    identity_checks = {}
    if evidence.get('metadataRepair'):
        repair = json.loads((run/evidence['metadataRepair']).read_text())
        assert repair['candidateSha256'] == evidence['candidateSha256']
        assert repair['changedTranslatedStrings'] == 0 and repair['objectDataChanged'] is False
        repaired = {r['asset']:r for r in repair['assets'] if r['asset'] != 'globalgamemanagers'}
        assert set(repaired) == set(inherited)
        for name,row in repaired.items():
            assert sha(SOURCE/DATA/name) == row['sourceSha256']
            assert sha(app/DATA/name) == row['afterSha256']
            assert row['allObjectPayloadsExact'] and row['onlyAllowedTwoByteMetadataFieldsChanged']
    else:
        for name, digest in inherited.items():
            if name != 'resources.assets': assert sha(app/DATA/name) == digest
    # Layout-table equality and byte-exact patching alone missed real native
    # corruption. Check each original/appended object's script header before build.
    for name in inherited:
        identity_checks[name] = legacy.verify_script_identities(
            UnityPy.load(str(SOURCE/DATA/name)).objects,
            UnityPy.load(str(app/DATA/name)).objects)
    output.mkdir(); (output/'patches').mkdir(); (output/'files').mkdir()
    (output/'build-intent.json').write_text(json.dumps({'candidateSha256':evidence['candidateSha256'],
        'run':str(run), 'runEvidenceSha256':sha(run/'evidence.json'), 'builderSha256':sha(Path(__file__))}, indent=2)+'\n')
    entries = []
    names = list(inherited) + ['Managed/UnityEngine.dll', 'Managed/Assembly-CSharp.dll']
    for index, name in enumerate(names):
        patch = output/'patches'/('%02d.bsdiff'%index)
        result = make_patch(SOURCE/DATA/name, app/DATA/name, patch, name in inherited)
        entries.append({'path':str(DATA/name), 'operation':'bspatch', 'payload':str(patch.relative_to(output)), **result})
        print(json.dumps({'file':name,'patchBytes':result['patchBytes'],'readback':result['bspatchReadback']}), flush=True)
    runtime = app/DATA/'Managed/VnrFontRuntime.dll'
    assert not (SOURCE/DATA/'Managed/VnrFontRuntime.dll').exists()
    shutil.copyfile(runtime, output/'files/VnrFontRuntime.dll')
    entries.append({'path':str(DATA/'Managed/VnrFontRuntime.dll'), 'operation':'new-file',
        'payload':'files/VnrFontRuntime.dll','sourceSha256':None,'outputSha256':sha(runtime),'outputBytes':runtime.stat().st_size})
    shutil.copytree(ROOT/'localization/candidates/release-fonts-ru-48c635e69d22-01/LICENSES',output/'LICENSES')
    manifest={'schemaVersion':1,'game':'This Is the Police','version':'GOG macOS 1.1.3.0',
        'siteLocale':'ru','runtimeLocale':'RussianVNRevival','candidateSha256':evidence['candidateSha256'],
        'status':'candidate-payload-not-editorially-accepted-not-release','entries':entries,
        'perObjectScriptIdentityChecks':identity_checks,
        'licenseFiles':{p.name:sha(p) for p in sorted((output/'LICENSES').iterdir()) if p.is_file()},
        'sourceAppIdentity':{'executableSha256':sha(SOURCE/'Contents/MacOS/Police'),
                             'globalGameManagersSha256':sha(SOURCE/DATA/'globalgamemanagers')},
        'preserved':'No globalgamemanagers, Info.plist, Settings.xml, saves, original8locale replacements or artwork modifications in payload',
        'boundary':'Every patch independently restored with system bspatch; installer transaction and actual installed package execution remain pending'}
    (output/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
    print(json.dumps({'manifestSha256':sha(output/'manifest.json'),'payloadBytes':sum(p.stat().st_size for p in output.rglob('*') if p.is_file())}))

if __name__ == '__main__':
    main()
