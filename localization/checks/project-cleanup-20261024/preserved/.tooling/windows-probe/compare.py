import hashlib,json
from pathlib import Path
import UnityPy
root=Path(__file__).resolve().parents[2]
probe=Path(__file__).resolve().parent
win=probe/'source-v2/Police_Data'
mac=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
rows=[]
for name in ['resources.assets','level5','level12','level13','level18','level20','Managed/Assembly-CSharp.dll','Managed/UnityEngine.dll']:
 a=(mac/name).read_bytes();b=(win/name).read_bytes()
 row=dict(path=name,macBytes=len(a),windowsBytes=len(b),identical=a==b,windowsSha256=hashlib.sha256(b).hexdigest())
 if not name.endswith('.dll'):
  left={o.path_id:o for o in UnityPy.load(str(mac/name)).objects}
  right={o.path_id:o for o in UnityPy.load(str(win/name)).objects}
  row.update(macObjects=len(left),windowsObjects=len(right),sameIds=left.keys()==right.keys(),differentRawIds=[k for k in left.keys()&right.keys() if left[k].get_raw_data()!=right[k].get_raw_data()])
 rows.append(row)
(probe/'comparison.json').write_text(json.dumps(rows,indent=2))
print(json.dumps([{k:v for k,v in r.items() if k!='differentRawIds'}|{'differentObjects':len(r.get('differentRawIds',[]))} for r in rows],indent=2))
