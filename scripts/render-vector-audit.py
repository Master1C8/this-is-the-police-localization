#!/usr/bin/env python3
"""Render immutable SVG sources for text discovery; original game assets untouched."""
import concurrent.futures,hashlib,json,subprocess
from pathlib import Path
from PIL import Image,ImageDraw
R=Path(__file__).resolve().parents[1];A=R/'localization/assets';O=R/'localization/review/text-image-audit';V=O/'rendered-vectors';V.mkdir(parents=True,exist_ok=True)
items=json.loads((A/'vectors/index.json').read_text())
def render(item):
 loc=f"{item['asset']}:{item['pathId']}";p=V/item['asset']/(str(item['pathId'])+'.png');p.parent.mkdir(parents=True,exist_ok=True)
 out={'locator':loc,'sourceSha256':item['sha256'],'source':item['output'],'path':str(p),'status':'rendered'}
 try:
  proc=subprocess.run(['magick','-background','none','-font','/System/Library/Fonts/Supplemental/Arial.ttf',str(A/item['output']),'-resize','1200x1200>',str(p)],capture_output=True,text=True,timeout=25)
  if proc.returncode:raise ValueError(proc.stderr[:800])
  with Image.open(p) as im:out['size']=im.size;im.verify()
  out['sha256']=hashlib.sha256(p.read_bytes()).hexdigest()
 except Exception as e:out.update(status='error',error=str(e))
 return out
results=[]
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
 for i,out in enumerate(pool.map(render,items)):
  results.append(out)
  if i%100==0:print('Rendered',i+1,'/',len(items),flush=True)
(O/'vectors-rendered.json').write_text(json.dumps(results,indent=2)+'\n')
valid=[x for x in results if x['status']=='rendered'];sheets=[]
for first in range(0,len(valid),100):
 batch=valid[first:first+100];sheet=Image.new('RGB',(1600,1500),'#777777');d=ImageDraw.Draw(sheet)
 for i,r in enumerate(batch):
  im=Image.open(r['path']).convert('RGBA');im.thumbnail((150,120));x=(i%10)*160;y=(i//10)*150;sheet.paste(im,(x+(160-im.width)//2,y),im);d.text((x+2,y+122),r['locator'].replace('.assets','')[:25],fill='white')
 p=O/'vector-sheets'/f'{first//100:03d}.jpg';p.parent.mkdir(exist_ok=True);sheet.save(p,quality=90)
 sheets.append({'path':str(p),'locators':[x['locator'] for x in batch]})
(O/'vector-sheets/index.json').write_text(json.dumps(sheets,indent=2)+'\n')
print(json.dumps({'total':len(items),'rendered':len(valid),'failed':len(items)-len(valid)}))
