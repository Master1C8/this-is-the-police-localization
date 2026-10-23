#!/usr/bin/env python3
"""Check added localizers against native Windows GameObject components, independently."""
import argparse,hashlib,json,struct,zipfile
from pathlib import Path
import UnityPy
import unity_legacy_metadata

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def restore(source,patch,out):
 old=source.read_bytes();result=bytearray()
 with zipfile.ZipFile(patch) as z:
  extra=z.read('literal');pos=0
  for kind,offset,length in struct.iter_unpack('<Bqq',z.read('control')):
   if kind==0:result.extend(old[offset:offset+length])
   else:assert kind==1;result.extend(extra[pos:pos+length]);pos+=length
  assert pos==len(extra)
 out.write_bytes(result)
def verify(source,patched):
 before={o.path_id:o for o in UnityPy.load(str(source)).objects};after={o.path_id:o for o in UnityPy.load(str(patched)).objects};count=0
 for pid in after.keys()-before.keys():
  raw=after[pid].get_raw_data();assert after[pid].type.name=='MonoBehaviour'
  gofid,go=struct.unpack_from('<iq',raw);assert gofid==0
  name=struct.unpack_from('<i',raw,28)[0];off=(32+name+3)&~3;fid,text=struct.unpack_from('<iq',raw,off)
  native=before[go].get_raw_data();n=struct.unpack_from('<i',native)[0];components=[struct.unpack_from('<iiq',native,4+16*i) for i in range(n)]
  if fid!=0 or (114,0,text) not in components:raise ValueError('Localizer text does not belong to its native Windows GameObject')
  assert before[text].type.name=='MonoBehaviour' and struct.unpack_from('<iq',before[text].get_raw_data())==(0,go)
  newer=after[go].get_raw_data();nn=struct.unpack_from('<i',newer)[0]
  assert (114,0,pid) in [struct.unpack_from('<iiq',newer,4+16*i) for i in range(nn)]
  count+=1
 return count
def main():
 p=argparse.ArgumentParser(description=__doc__)
 for n in ['source','payload','old-payload','output']:p.add_argument('--'+n,type=Path,required=True)
 a=p.parse_args();assert not a.output.exists();a.output.mkdir(parents=True);catalog=json.loads((a.payload/'catalog.json').read_text());oldcat=json.loads((a.old_payload/'catalog.json').read_text());seen={};results=[]
 for l in catalog['languages']:
  m=json.loads((a.payload/l['manifest']).read_text())
  for e in m['entries']:
   if not e['path'].split('/')[-1].startswith('level'):continue
   src=a.source/e['path'];assert sha(src)==e['sourceSha256'];key=(e['path'],e['outputSha256'])
   if key not in seen:
    target=a.output/Path(e['path']).name;restore(src,a.payload/e['payload'],target);assert sha(target)==e['outputSha256'];seen[key]=verify(src,target)
   results.append(dict(locale=l['siteLocale'],path=e['path'],localizers=seen[key],nativeReferentsExact=True))
 oldm=json.loads((a.old_payload/oldcat['languages'][0]['manifest']).read_text());old=next(e for e in oldm['entries'] if e['path']=='Police_Data/level5');bad=a.output/'negative-level5';restore(a.source/old['path'],a.old_payload/old['payload'],bad)
 try:verify(a.source/old['path'],bad)
 except ValueError as err:assert str(err)=='Localizer text does not belong to its native Windows GameObject';negative='expected native referent rejection'
 else:raise AssertionError('Old platform-pointer regression was not rejected')
 report=dict(status='passed',catalogSha256=sha(a.payload/'catalog.json'),locales=len(catalog['languages']),uniqueScenes=len(seen),localizers=sum(seen.values()),negativeControl=negative,results=results,boundary='Actual restored native Windows scene files; every added localizer must target a text component in its own original GameObject. Original candidate provides the matching negative control; game rendering remains separate.')
 (a.output/'result.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps({k:v for k,v in report.items() if k!='results'}))
if __name__=='__main__':main()
