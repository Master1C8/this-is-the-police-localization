#!/usr/bin/env python3
"""Package only authored editable units from the verified final Russian inventory."""
import csv,hashlib,io,json,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def sha(data):return hashlib.sha256(data).hexdigest()
full_path=ROOT/'localization/ru/text.ru.draft.jsonl'
full=[json.loads(line) for line in full_path.read_text().splitlines()]
reviewed=set()
for p in (ROOT/'localization/review/ru-semantic-audit-01/coverage').glob('*.json'):
 reviewed.update(json.loads(p.read_text())['reviewedUids'])
rows=[row for row in full if row['uid'] in reviewed]
assert len(rows)==len(reviewed)==8235 and sum(bool(row['target']) for row in rows)==8233
assert all(row['id'] not in {'IntroPublisherTitle','IntroDeveloperTitle','PublisherName1','PublisherName2','DeveloperName'} for row in rows)
content=('\n'.join(json.dumps(row,ensure_ascii=False,separators=(',',':')) for row in rows)+'\n').encode('utf-8')
s=io.StringIO(newline='');writer=csv.DictWriter(s,fieldnames=['uid','id','source','target']);writer.writeheader();writer.writerows({key:row[key] for key in writer.fieldnames} for row in rows)
files={'text.ru.jsonl':content,'text.en-ru.csv':s.getvalue().encode('utf-8-sig'),'glossary-ru.json':(ROOT/'source/glossary-ru.json').read_bytes()}
acceptance_path=ROOT/'localization/checks/ru-final-acceptance-04.json'
acceptance=json.loads(acceptance_path.read_text());assert acceptance['candidateSha256']==sha(full_path.read_bytes())
manifest={'game':'This Is the Police','locale':'ru','status':'authored-text-reviewed-native-mechanisms-verified;canonical-git-integration-pending','installable':False,'canonicalInventoryOccurrences':10297,'canonicalInventorySha256':sha(full_path.read_bytes()),'editableAuthoredOccurrences':8235,'nonemptyEditableAuthoredOccurrences':8233,'preservedOutsideEditableScope':{'autoEmptyOccurrences':2057,'excludedOpeningCredits':5},'excluded':['credits','raster artwork','SVG artwork','font texture production'],'glossaryEntries':80,'sourceIndependence':'English source and our approved glossary only; shipped Russian wording not used.','runtimeSlot':{'enum':1000,'name':'RussianVNRevival','label':'Русский (VN Revival)'},'files':{name:{'sha256':sha(data),'bytes':len(data)} for name,data in files.items()},'acceptanceSha256':sha(acceptance_path.read_bytes()),'nativeScope':'Bounded actual menus, branches, text-quest, message/history, error UI and newspaper-note checks; not a whole campaign playthrough.','recipeSha256':sha(Path(__file__).read_bytes())}
files['manifest.json']=(json.dumps(manifest,indent=2,ensure_ascii=False)+'\n').encode('utf-8')
out=ROOT/'dist/This Is the Police RU Text Assets.zip';assert not out.exists()
with zipfile.ZipFile(out,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
 for name,data in files.items():z.writestr(name,data)
with zipfile.ZipFile(out) as z:
 assert z.testzip() is None and set(z.namelist())==set(files)
 for name,data in files.items():assert z.read(name)==data
 json_rows=[json.loads(line) for line in z.read('text.ru.jsonl').decode('utf-8').splitlines()]
 csv_rows=list(csv.DictReader(io.StringIO(z.read('text.en-ru.csv').decode('utf-8-sig'))))
 assert json_rows==rows
 assert csv_rows==[{key:row[key] for key in ['uid','id','source','target']} for row in rows]
receipt={'kind':'final-editable-russian-text-assets-readback','status':'pass','archive':str(out),'archiveSha256':sha(out.read_bytes()),'archiveBytes':out.stat().st_size,'authoredOccurrences':len(rows),'allJsonAndCsvSourceTargetValuesExact':True,'canonicalInventorySha256':manifest['canonicalInventorySha256'],'manifestSha256':sha(files['manifest.json'])}
(ROOT/'dist/ru-editable-assets-manifest.json').write_text(json.dumps(receipt,indent=2)+'\n');print(json.dumps(receipt))
