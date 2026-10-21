#!/usr/bin/env python3
"""Build display-only contact sheets for the confirmed alphabetic-text inventory."""
import hashlib,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
R=Path(__file__).resolve().parents[1];A=R/'localization/assets';O=R/'localization/review/text-image-audit';G=O/'gallery';G.mkdir(exist_ok=True)
all_rows=json.loads((O/'image-text-inventory.json').read_text());rows=[r for r in all_rows if r['hasAlphabeticText']]
main=[r for r in rows if r['ordinaryArtworkText']];other=[r for r in rows if not r['ordinaryArtworkText']]
assert len(rows)==108 and len(main)==86 and len(other)==22
font=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf',20);small=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf',16)
index=[];ordinal=0
for group,items in [('artwork',main),('other',other)]:
 for first in range(0,len(items),12):
  batch=items[first:first+12];sheet=Image.new('RGB',(1590,1760),'#777777');draw=ImageDraw.Draw(sheet);records=[]
  for i,r in enumerate(batch):
   ordinal+=1;p=R/r['preview'] if r['family']=='vector' else A/r['source'];expected=r['previewSha256'] if r['family']=='vector' else r['sourceSha256'];assert hashlib.sha256(p.read_bytes()).hexdigest()==expected
   im=Image.open(p).convert('RGBA');im.thumbnail((510,388),Image.Resampling.LANCZOS)
   x=i%3*530;y=i//3*440;sheet.paste(im,(x+(530-im.width)//2,y+(394-im.height)//2),im)
   draw.text((x+10,y+397),f"{ordinal:03d}  {r['family']}  {r['locator']}",font=font,fill='white')
   note=r['notes'];draw.text((x+10,y+423),note[:63],font=small,fill='white')
   records.append({'number':ordinal,'locator':r['locator'],'family':r['family'],'original':str(p)})
  p=G/f'{group}-{first//12+1:02d}.jpg';sheet.save(p,quality=94)
  index.append({'group':group,'path':str(p),'records':records,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
assert ordinal==108
(G/'index.json').write_text(json.dumps(index,ensure_ascii=False,indent=2)+'\n')
print(json.dumps({'images':ordinal,'sheets':len(index),'paths':[x['path'] for x in index]},indent=2))
