#!/usr/bin/env python3
"""Complete old UI exports without regenerating unchanged artwork or text tables."""
import argparse, hashlib, json, re, struct
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

ROOT = Path(__file__).resolve().parents[1]
DATA = Path('/Applications/This Is the Police.app/Contents/Resources/Data')

def sha(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        for block in iter(lambda:f.read(4*1024*1024),b''):h.update(block)
    return h.hexdigest()

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--assets',type=Path,default=ROOT/'localization/assets');a=ap.parse_args();assets=a.assets
    output=assets/'ui-additional-initial-values.json';receipt=assets/'ui-additional-extraction.json'
    if output.exists() or receipt.exists():raise SystemExit('Addendum already exists; reuse its evidence or select a new assets export')
    manifest=assets/'installation-files.json'
    files=json.loads(manifest.read_text())
    for record in files:
        if sha(DATA/record['path'])!=record['sha256']:raise ValueError('Installation differs: '+record['path'])
    scripts={o.path_id:o.read().m_ClassName for o in UnityPy.load(str(DATA/'globalgamemanagers.assets')).objects if o.type.name=='MonoScript'}
    generator=TypeTreeGenerator('5.4.5f1');generator.load_local_dll_folder(str(DATA/'Managed'))
    existing={(r['asset'],r['pathId']) for r in json.loads((assets/'ui-initial-values.json').read_text())};rows=[];counts={};scanned=[]
    selected=[p for p in sorted(DATA.iterdir()) if p.suffix=='.assets' or p.name=='globalgamemanagers' or re.fullmatch(r'level\d+',p.name)]
    for p in selected:
        env=UnityPy.load(str(p));env.typetree_generator=generator;scanned.append(p.name)
        for o in env.objects:
            cls=o.type.name
            if cls=='MonoBehaviour':
                raw=o.get_raw_data();fid,pid=struct.unpack_from('<iq',raw,16)
                external=o.assets_file.externals[fid-1].path if 0<fid<=len(o.assets_file.externals) else ''
                cls=scripts.get(pid,'') if Path(external).name=='globalgamemanagers.assets' else ''
                if cls!='TextMeshPro':continue
            elif cls!='TextMesh':continue
            counts[cls]=counts.get(cls,0)+1
            if (p.name,o.path_id) in existing:continue
            tree=o.read_typetree(check_read=True)
            if cls=='TextMeshPro':tree['m_Script']={'m_FileID':fid,'m_PathID':pid}
            rows.append({'asset':p.name,'pathId':o.path_id,'type':o.type.name,'bytes':o.byte_size,'class':cls,'data':tree,'classification':'needs-review','reason':'World-space renderer omitted by old UI-only export; runtime may overwrite.'})
    output.write_text(json.dumps(rows,ensure_ascii=True,indent=2)+'\n')
    result={'schemaVersion':1,'status':'extracted-source-review-pending','installationManifestSha256':sha(manifest),'installationFilesVerified':len(files),'scannedAssets':scanned,'rendererCounts':counts,'additionalObjects':len(rows),'outputSha256':sha(output),'scriptSha256':sha(Path(__file__)),'originalGameWrites':False,'translatedWordingConsulted':False}
    receipt.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({'additionalObjects':len(rows),'rendererCounts':counts}))

if __name__=='__main__':main()
