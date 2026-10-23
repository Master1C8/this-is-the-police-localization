"""Remove only verified obsolete Russian draft exports after the main cleanup."""
import csv
import io
import json
from pathlib import Path
import subprocess
import zipfile
from cleanup import ROOT, HERE, record, check, sha, write

assert json.loads((HERE / 'result.json').read_text())['status'] == 'verified'
final = {r['uid']: r for line in (ROOT / 'localization/ru/text.ru.draft.jsonl').read_text().splitlines() if (r := json.loads(line))}
selected = []
for path in sorted((ROOT / 'dist').glob('ru-text-assets-draft-*.zip')):
    with zipfile.ZipFile(path) as z:
        assert set(z.namelist()) == {'glossary-ru.json', 'manifest.json', 'text.en-ru.csv', 'text.ru.draft.jsonl'}
        assert z.read('glossary-ru.json') == (ROOT / 'source/glossary-ru.json').read_bytes()
        rows = [json.loads(line) for line in z.read('text.ru.draft.jsonl').decode().splitlines()]
        assert len({r['uid'] for r in rows}) == len(rows)
        for row in rows:
            assert row['uid'] in final
            assert {k:v for k,v in row.items() if k != 'target'} == {k:v for k,v in final[row['uid']].items() if k != 'target'}
        csv_rows = list(csv.DictReader(io.StringIO(z.read('text.en-ru.csv').decode('utf-8-sig'))))
        assert len(csv_rows) == len(rows)
        assert csv_rows == [{k: '' if row[k] is None else str(row[k]) for k in ['uid', 'id', 'source', 'target']} for row in rows]
        manifest = json.loads(z.read('manifest.json'))
        assert manifest['status'] == 'editable-authored-draft-not-installable-not-release'
        (HERE / (path.stem + '-manifest.json')).write_bytes(z.read('manifest.json'))
        selected.append(record(path))
assert len(selected) == 5
handoff = ROOT / 'localization/ru/text.ru.translated.jsonl'
rows = [json.loads(line) for line in handoff.read_text().splitlines()]
assert len(rows) == 8235 and len({r['uid'] for r in rows}) == len(rows)
for row in rows:
    assert row['uid'] in final
    assert {k:v for k,v in row.items() if k != 'target'} == {k:v for k,v in final[row['uid']].items() if k != 'target'}
selected.append(record(handoff))
write('obsolete-exports-plan.json', selected)
opened = subprocess.run(['/usr/sbin/lsof', '-n', '-P', '-Fpn'], capture_output=True, text=True)
assert opened.returncode in (0, 1)
assert not {line[1:] for line in opened.stdout.splitlines() if line.startswith('n')} & {str(ROOT / r['path']) for r in selected}
for rec in selected: check(rec)
for rec in selected: (ROOT / rec['path']).unlink()
write('obsolete-exports-result.json', dict(status='verified', removedFiles=len(selected), removedBytes=sum(r['bytes'] for r in selected)))
print((HERE / 'obsolete-exports-result.json').read_text())
