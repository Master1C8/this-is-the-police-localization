import json,hashlib,csv,sys
from pathlib import Path

def build(original, selection, output):
 original,selection,output=Path(original),Path(selection),Path(output)
 raw=original.read_bytes();all_entries=json.loads(raw);policy=json.loads(selection.read_text())
 ids=[e['id'] for e in all_entries];keep=policy['retainedIds']
 if len(ids)!=len(set(ids)) or len(keep)!=len(set(keep)):raise ValueError('Duplicate IDs')
 if set(keep)-set(ids):raise ValueError('Selection contains unknown IDs')
 selected=[e for e in all_entries if e['id'] in set(keep)]
 reference=[e for e in all_entries if e['id'] not in set(keep)]
 if [e['id'] for e in selected]!=keep:raise ValueError('Selection must preserve original order')
 if not selected or selected[0]['id']!='jack-boyd':raise ValueError('Missing player-first anchor')
 merged={e['id']:e for e in selected+reference}
 if [merged[e['id']] for e in all_entries]!=all_entries:raise ValueError('Split lost or changed content')
 output.mkdir(parents=True,exist_ok=True)
 def write(name,value):
  dest=output/name;tmp=dest.with_suffix(dest.suffix+'.tmp')
  tmp.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n');tmp.replace(dest)
 write('glossary.draft.json',selected)
 write('reference-list.json',{'schemaVersion':1,'game':'this-is-the-police','sourceLanguage':'en','purpose':'Secondary names and terms retained for lookup; not the mandatory translation glossary. Unreviewed factual notes retain their original status.','inputRawSha256':hashlib.sha256(raw).hexdigest(),'entries':reference})
 with (output/'reference-list.csv').open('w',newline='') as f:
  w=csv.writer(f);w.writerow(['id','term','category','meaning'])
  for e in reference:w.writerow([e['id'],e['term'],e.get('category',''),e['meaning']])
 write('glossary-curation-receipt.json',{'schemaVersion':1,'inputRawSha256':hashlib.sha256(raw).hexdigest(),'inputEntries':len(all_entries),'glossaryEntries':len(selected),'importantCharacters':sum(e.get('category')=='Characters' for e in selected),'referenceEntries':len(reference),'contentPreserved':True,'originalOrderPreserved':True,'selectionRawSha256':hashlib.sha256(selection.read_bytes()).hexdigest(),'publication':'not-requested-not-run','editorialAcceptance':'Selection/partition only; not a declaration of two complete factual/editorial layers.','writeBoundary':'Each file is replaced atomically; the group is not a transaction. The immutable full input snapshot is retained for recovery.'})
 if len(json.loads((output/'glossary.draft.json').read_text()))+len(json.loads((output/'reference-list.json').read_text())['entries'])!=len(all_entries):raise ValueError('Delivered partition mismatch')
 print(json.dumps({'input':len(all_entries),'glossary':len(selected),'characters':sum(e.get('category')=='Characters' for e in selected),'reference':len(reference),'lossless':True}))
if __name__=='__main__':build(*sys.argv[1:])
