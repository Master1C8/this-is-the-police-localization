#!/usr/bin/env python3
"""Bind existing original psycho-test/serial-killer SVG resource exports to verified previews."""
import hashlib,json,struct
from pathlib import Path
import UnityPy
ROOT=Path(__file__).resolve().parents[1];A=ROOT/'localization/assets';D=Path('/Applications/This Is the Police.app/Contents/Resources/Data');OUT=ROOT/'localization/review/puzzle-context/resource-map.json'
def read(p):return json.loads(p.read_text())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 if OUT.exists():raise ValueError('Immutable evidence exists; verify/reuse rather than overwrite')
 installed={r['path']:r['sha256'] for r in read(A/'installation-files.json')}
 envs={}
 def env(name):
  if name not in envs:
   assert sha(D/name)==installed[name],name
   e=UnityPy.load(str(D/name));envs[name]=(e,{o.path_id:o for o in e.objects})
  return envs[name]
 def resolve(asset,p):
  e,objs=env(asset)
  if p['m_FileID']:asset=Path(e.file.externals[p['m_FileID']-1].path).name
  return asset,env(asset)[1][p['m_PathID']]
 manager,objs=env('globalgamemanagers');container=next(o for o in objs.values() if o.type.name=='ResourceManager').read_typetree()['m_Container']
 render={r['locator']:r for r in read(ROOT/'localization/review/text-image-audit/vectors-final-rendered.json')}
 vectors={(r['asset'],r['pathId']):r for r in read(A/'vectors/index.json')}
 psycho=[x['Id'].lower() for x in read(A/'context/PsychoTestDatabase.json')['data']['Items']]
 murders=[x['Id'].lower() for x in read(A/'context/SerialKillerDatabase.json')['data']['Items']]
 assert len(psycho)==len(set(psycho)) and len(murders)==len(set(murders))
 expected={'psychotest/'+i for i in psycho}|{'serialkiller/'+i+'/'+k for i in murders for k in ['card','evidence','frame1','frame2','frame3','murder']}
 result={}
 for key,pointer in container:
  if key not in expected:continue
  asset,obj=resolve('globalgamemanagers',pointer)
  binding=A/'vector-bindings'/asset/(str(obj.path_id)+'.bin.json')
  if not binding.exists():continue # Typed duplicates are retained, only exact SVGAsset exports qualify.
  assert key not in result,'Ambiguous SVG resource: '+key
  b=read(binding);raw=obj.get_raw_data();assert hashlib.sha256(raw).hexdigest()==b['sha256']==sha(A/b['output'])
  n=struct.unpack_from('<i',raw,28)[0];pos=(32+n+3)&~3
  _,fid,pid,_,_=struct.unpack_from('<qiqiq',raw,pos);assert b['documentAsset']=={'m_FileID':fid,'m_PathID':pid}
  doc_asset,doc=resolve(asset,b['documentAsset']);v=vectors[(doc_asset,doc.path_id)];assert sha(A/v['output'])==v['sha256']
  png=render[doc_asset+':'+str(doc.path_id)];assert png['status']=='rendered' and png['sourceSha256']==v['sha256'];assert sha(Path(png['path']))==png['sha256']
  result[key]={'resourcePath':key,'asset':asset,'svgAssetPathId':obj.path_id,'binding':str(binding),'bindingSha256':sha(binding),'rawSha256':b['sha256'],'documentAsset':doc_asset,'documentPathId':doc.path_id,'svg':str(A/v['output']),'svgSha256':v['sha256'],'png':png['path'],'pngSha256':png['sha256'],'previewRoute':png.get('renderingRoute','original SVG rendering')}
 assert set(result)==expected, sorted(expected-set(result))
 output={'schemaVersion':1,'inputs':{str(D/n):installed[n] for n in envs},'method':'ResourceManager exact typed SVGAsset -> original raw prefix/document PPtr -> existing exact SVGDocumentAsset export -> previously rendered source-hash-bound PNG. No basename matching.','resources':result,'counts':{'psycho':len(psycho),'murder':len(murders)*6},'acceptance':'Technical source linkage only. Wording author must inspect all relevant actual images and original consumers; no target wording/runtime/editorial acceptance.'}
 OUT.write_text(json.dumps(output,ensure_ascii=False,indent=2)+'\n');print(json.dumps({'mapped':len(result),'output':str(OUT)}))
if __name__=='__main__':main()
