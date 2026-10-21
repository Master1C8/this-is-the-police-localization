#!/usr/bin/env python3
"""Read installed Unity assets without modifying the game; preserve duplicate rows."""
import argparse
import hashlib
import json
import struct
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

parser = argparse.ArgumentParser()
parser.add_argument('--data', type=Path, default=Path('/Applications/This Is the Police.app/Contents/Resources/Data'))
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)
env = UnityPy.load(str(args.data / 'resources.assets'), str(args.data / 'globalgamemanagers.assets'))
generator = TypeTreeGenerator('5.4.5f1')
generator.load_local_dll_folder(str(args.data / 'Managed'))
env.typetree_generator = generator

def write(name, value):
    (args.output / name).write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')

objects = [o for o in env.objects if o.assets_file.name == 'resources.assets']
text_object = next(o for o in objects if o.path_id == 39290)
raw = text_object.get_raw_data()
pos = 28

def integer():
    global pos
    value = struct.unpack_from('<i', raw, pos)[0]
    pos += 4
    return value

def string():
    global pos
    size = integer()
    assert 0 <= size <= len(raw) - pos
    value = raw[pos:pos + size].decode('utf-8')
    pos = (pos + size + 3) & ~3
    return value

assert string() == 'TextDatabase'
rows = []
for ordinal in range(integer()):
    key = string()
    assert integer() == 8
    values = [string() for _ in range(8)]
    rows.append({'ordinal': ordinal, 'id': key, 'text': values[0]})
assert len(rows) == 10235
language_count = integer()
assert language_count == 8
languages = [integer() for _ in range(language_count)]
default_language = integer()
assert languages == [10, 15, 30, 14, 28, 34, 6, 22]
assert default_language == 10 and pos == len(raw)
# TextDatabase.GetLocalizedText uses the selected index and falls back to index 0.
# This export copies source index 0 only. Existing translations are not source text.
write('english-text.json', rows)
seen = {}
duplicates = []
for row in rows:
    if row['id'] in seen:
        prior = seen[row['id']]
        assert prior['text'] == row['text'], 'Conflicting duplicate: ' + row['id']
        duplicates.append({'id': row['id'], 'firstOrdinal': prior['ordinal'], 'repeatOrdinal': row['ordinal'], 'equalEnglishText': True})
    else:
        seen[row['id']] = row
write('duplicate-keys.json', duplicates)
results = []
for obj in objects:
    if obj.type.name != 'MonoBehaviour':
        continue
    payload = obj.get_raw_data()
    length = struct.unpack_from('<i', payload, 28)[0]
    if not 1 < length < 50:
        continue
    try:
        name = payload[32:32 + length].decode('ascii')
    except UnicodeDecodeError:
        continue
    if not name.endswith('Database') or name == 'TextDatabase':
        continue
    try:
        tree = obj.read_typetree(check_read=True)
        write(name + '.json', {'assetPathId': obj.path_id, 'data': tree})
        results.append({'name': name, 'pathId': obj.path_id, 'status': 'extracted', 'items': len(tree.get('Items', []))})
    except Exception as error:
        if name != 'SerialKillerDatabase':
            raise
        # TypeTreeGeneratorAPI 0.0.10 misreads this class's List<string>.
        # Parse its verified declaration directly; reject any unread bytes.
        data = payload
        class Reader:
            def __init__(self, data): self.data, self.pos = data, 28
            def integer(self):
                value = struct.unpack_from('<i', self.data, self.pos)[0]
                self.pos += 4
                return value
            def real(self):
                value = struct.unpack_from('<f', self.data, self.pos)[0]
                self.pos += 4
                return value
            def string(self):
                size = self.integer()
                assert 0 <= size <= len(self.data) - self.pos
                value = self.data[self.pos:self.pos + size].decode('utf-8')
                self.pos = (self.pos + size + 3) & ~3
                return value
        reader = Reader(data)
        assert reader.string() == name
        items = []
        for _ in range(reader.integer()):
            item = {'Id': reader.string(), 'LocationId': reader.string(),
                    'Day': reader.integer(), 'Time': reader.real(),
                    'RightFrameIndex': reader.integer(), 'FrameOrder': reader.integer()}
            count = reader.integer()
            assert 0 <= count <= 7
            item['EvidenceLocationIds'] = [reader.string() for _ in range(count)]
            item['RightLocationIndex'] = reader.integer()
            items.append(item)
        assert reader.pos == len(data) and len(items) == 5
        write(name + '.json', {'assetPathId': obj.path_id, 'data': {'Items': items},
              'reader': 'Verified SerialKillerData field-order parser',
              'generatedTreeFailure': str(error)})
        results.append({'name': name, 'pathId': obj.path_id, 'status': 'extracted', 'items': len(items), 'reader': 'verified-field-order'})
files = [args.data / 'resources.assets', args.data / 'globalgamemanagers.assets', args.data / 'Managed/Assembly-CSharp.dll']
write('manifest.json', {
    'schemaVersion': 1, 'sourceLocale': 'en', 'unityVersion': '5.4.5f1',
    'unityPyVersion': UnityPy.__version__, 'typeTreeGeneratorAPIVersion': '0.0.10',
    'textAssetPathId': 39290, 'textRows': len(rows), 'uniqueTextIds': len(seen),
    'sourceWordsWhitespaceSplit': sum(len(row['text'].split()) for row in rows),
    'languagesSystemLanguageValues': languages, 'defaultLanguage': default_language,
    'byteConsumption': {'consumed': pos, 'total': len(raw)},
    'inputs': [{'path': str(p), 'sha256': hashlib.sha256(p.read_bytes()).hexdigest()} for p in files],
    'databases': results,
    'scope': 'Glossary evidence only; not an accepted game-translation inventory or reinsertion pipeline.',
    'runtime': 'not-run', 'reinsertion': 'not-run'
})
print(json.dumps({'rows': len(rows), 'uniqueIds': len(seen), 'duplicates': len(duplicates), 'databaseFailures': [x for x in results if x['status'] != 'extracted']}))
