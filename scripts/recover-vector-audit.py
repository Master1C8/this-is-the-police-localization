#!/usr/bin/env python3
"""Recover SVG previews using bounded CSS expansion and the game's image-node exclusion."""
import concurrent.futures,hashlib,json,re,subprocess,xml.etree.ElementTree as ET,shutil
from pathlib import Path
from PIL import Image,ImageDraw
R=Path(__file__).resolve().parents[1];A=R/'localization/assets';O=R/'localization/review/text-image-audit';NS='{http://www.w3.org/2000/svg}';XL='{http://www.w3.org/1999/xlink}'
original=json.loads((O/'vectors-rendered.json').read_text());by={x['locator']:x for x in original};items=json.loads((A/'vectors/index.json').read_text())
for name in ['SVGParser','SVGElement']:
 p=Path('/private/tmp/police-localization-code-20261021/SVGImporter.Document')/(name+'.cs');(O/'code').mkdir(exist_ok=True);shutil.copyfile(p,O/'code'/p.name)
def recover(item):
 loc=f"{item['asset']}:{item['pathId']}";old=by[loc];src=A/item['output'];source=src.read_text();has_image=bool(re.search(r'<image(?:\s|>)',source))
 if old['status']=='rendered' and not has_image:return old
 root=ET.fromstring(source);rules={}
 for style in root.iter(NS+'style'):
  for name,body in re.findall(r'\.([\w-]+)\s*\{([^{}]*)\}',style.text or ''):rules[name]=body
 for node in root.iter():
  cls=node.attrib.pop('class','').split()
  if cls:
   assert all(c in rules for c in cls),(loc,cls)
   node.set('style',';'.join([rules[c] for c in cls]+[node.get('style','')]))
 image_ids={x.get('id') for x in root.iter(NS+'image')};removed=[]
 for parent in root.iter():
  for child in list(parent):
   if child.tag==NS+'style':parent.remove(child)
   elif child.tag==NS+'image' or (child.tag==NS+'use' and child.get(XL+'href','').lstrip('#') in image_ids):
    removed.append(dict(child.attrib));parent.remove(child)
 derived=O/'derived-svg'/item['asset']/(str(item['pathId'])+'.svg');derived.parent.mkdir(parents=True,exist_ok=True);ET.ElementTree(root).write(derived,encoding='utf-8',xml_declaration=True)
 p=O/'recovered-vectors'/item['asset']/(str(item['pathId'])+'.png');p.parent.mkdir(parents=True,exist_ok=True)
 result=dict(old,path=str(p),renderingRoute='CSS class declarations expanded inline; image nodes skipped following SVGParser.OnNode',ignoredImageNodes=removed,derivedPath=str(derived),derivedSha256=hashlib.sha256(derived.read_bytes()).hexdigest())
 try:
  cmd=['magick','-background','none','-font','/System/Library/Fonts/Supplemental/Arial.ttf',str(derived),'-resize','1200x1200>',str(p)]
  proc=subprocess.run(cmd,capture_output=True,text=True,timeout=45)
  if proc.returncode:raise ValueError(proc.stderr[:800])
  with Image.open(p) as im:result['size']=im.size;im.verify()
  result.update(status='rendered',sha256=hashlib.sha256(p.read_bytes()).hexdigest());result.pop('error',None)
 except Exception as e:result.update(status='error',error=str(e))
 return result
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:results=list(pool.map(recover,items))
(O/'vectors-final-rendered.json').write_text(json.dumps(results,indent=2)+'\n')
changed=[x for x in results if 'renderingRoute' in x];valid=[x for x in changed if x['status']=='rendered'];sheets=[]
for start in range(0,len(valid),16):
 batch=valid[start:start+16];sheet=Image.new('RGB',(1600,1600),'#777777');d=ImageDraw.Draw(sheet)
 for i,x in enumerate(batch):
  im=Image.open(x['path']).convert('RGBA');im.thumbnail((390,365));xx=i%4*400;yy=i//4*400;sheet.paste(im,(xx+(400-im.width)//2,yy),im);d.text((xx+3,yy+368),x['locator'],fill='white')
 p=O/f'vector-recovered-{start//16}.jpg';sheet.save(p,quality=94);sheets.append({'path':str(p),'locators':[x['locator'] for x in batch]})
(O/'recovery-sheets.json').write_text(json.dumps(sheets,indent=2)+'\n')
print(json.dumps({'changed':len(changed),'total':len(results),'rendered':sum(x['status']=='rendered' for x in results),'failures':[x for x in results if x['status']!='rendered']}))
