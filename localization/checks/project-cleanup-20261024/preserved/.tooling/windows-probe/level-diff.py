from pathlib import Path
import UnityPy,sys,json
sys.path.insert(0,'scripts');import unity_legacy_metadata
for name,pid in [('level5',285),('level12',45),('level18',63)]:
 print(name,pid)
 paths=[Path('/Applications/This Is the Police.app/Contents/Resources/Data')/name,Path('.tooling/windows-probe/mac-ru')/name,Path('.tooling/windows-probe/source-v2/Police_Data')/name]
 vals=[]
 for p in paths:
  o=next(o for o in UnityPy.load(str(p)).objects if o.path_id==pid)
  raw=o.get_raw_data();vals.append(raw)
  print(o.type.name,len(raw),raw[:100].hex())
 a,b,w=vals
 print('mac/windows diffs',[(i,a[i:i+4].hex(),w[i:i+4].hex()) for i in range(0,min(len(a),len(w)),4) if a[i:i+4]!=w[i:i+4]][:30])
 print('mac/localized first diff',next(i for i in range(min(len(a),len(b))) if a[i]!=b[i]))
