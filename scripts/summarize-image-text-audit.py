#!/usr/bin/env python3
"""Bind authored visual decisions to every source image and report reproducible counts."""
import collections,csv,hashlib,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];A=R/'localization/assets';O=R/'localization/review/text-image-audit'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def load(p):return json.loads(p.read_text())
def save(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n')
objects=load(A/'objects.json');rasters=[x for x in objects if x['type']=='Texture2D' and 'output' in x];vectors=load(A/'vectors/index.json');rendered={x['locator']:x for x in load(O/'vectors-final-rendered.json')}
fonts=load(A/'fonts/index.json');atlas=set()
for f in fonts:
 ref=f['atlas'];assert ref['m_FileID']==0
 atlas.add(f"{f['asset']}:{ref['m_PathID']}")
# Unity Font texture is separate from the TMP atlas set.
for obj in objects:
 if obj['type']=='Font':
  ref=obj['data'].get('m_Texture')
  if ref and ref['m_PathID']:
   assert ref['m_FileID']==0
   atlas.add(f"{obj['asset']}:{ref['m_PathID']}")
manual={}
for family in ['raster','vector']:
 rows=list(csv.DictReader((O/(family+'-decisions.tsv')).open(),delimiter='\t'))
 assert len(rows)==len({x['locator'] for x in rows})
 manual[family]={x['locator']:x for x in rows}
# All source sheet objects were viewed, with close-up decisions on candidates.
sheets=load(A/'image-contact-sheets/index.json');assert set(x for s in sheets for x in s['objects'])=={f"{x['asset']}:{x['pathId']}" for x in rasters}
text_classes={'text','text-fragment','letter-logo','control-labels','card-letter'};numeric_classes={'digits-only','card-number'}
inventory=[]
for family,rows in [('raster',rasters),('vector',vectors)]:
 assert set(manual[family]) <= {f"{x['asset']}:{x['pathId']}" for x in rows}
 for x in rows:
  loc=f"{x['asset']}:{x['pathId']}";d=manual[family].get(loc)
  classification='font-atlas' if family=='raster' and loc in atlas else d['classification'] if d else 'no-text'
  evidence='manual-raster-candidate-close-up' if family=='raster' and d else 'manual-vector-candidate-close-up' if family=='vector' and d else 'complete-contact-sheet-review'
  r={'family':family,'locator':loc,'source':x['output'],'sourceSha256':x['sha256'],'classification':classification,'notes':d['text_or_reason'] if d else 'No textual letterforms observed in complete contact-sheet review','evidence':evidence,'hasAlphabeticText':classification in text_classes,'hasOnlyNumbers':classification in numeric_classes,'ordinaryArtworkText':classification in {'text','text-fragment'},'translationAssignment':False,'translationScope':'excluded-by-owner; preserve original artwork','runtimeReachability':'not-verified'}
  if family=='vector':
   rr=rendered[loc];assert rr['status']=='rendered';r['preview']=str(Path(rr['path']).relative_to(R));r['previewSha256']=rr['sha256'];assert sha(Path(rr['path']))==rr['sha256']
   if 'renderingRoute' in rr:r['renderingRoute']=rr['renderingRoute']
  inventory.append(r)
first=load(O/'vectors-rendered.json');successful={x['locator'] for x in first if x['status']=='rendered'}
preview={f"{x['asset']}:{x['pathId']}" for x in vectors[:400]} & successful
final_sheets=load(O/'vector-sheets/index.json')
viewed=preview | {x for sheet in final_sheets[3:] for x in sheet['locators']}
assert successful<=viewed, 'Unviewed vector sheet range'
recovered={x['locator'] for x in load(O/'vectors-final-rendered.json') if 'renderingRoute' in x}
assert set(rendered)==viewed|recovered
counts={}
for family in ['raster','vector']:
 r=[x for x in inventory if x['family']==family];positive=[x for x in r if x['hasAlphabeticText'] or x['hasOnlyNumbers']]
 counts[family]={'examined':len(r),'alphabeticText':sum(x['hasAlphabeticText'] for x in r),'numbersOnly':sum(x['hasOnlyNumbers'] for x in r),'ordinaryArtworkWithText':sum(x['ordinaryArtworkText'] for x in r),'withTextOrNumbers':len(positive),'uniqueSourceHashesWithTextOrNumbers':len({x['sourceSha256'] for x in positive}),'fontAtlases':sum(x['classification']=='font-atlas' for x in r),'ambiguous':sum(x['classification']=='ambiguous' for x in r),'classifications':dict(collections.Counter(x['classification'] for x in r))}
counts['combined']={k:counts['raster'][k]+counts['vector'][k] for k in ['examined','alphabeticText','numbersOnly','ordinaryArtworkWithText','withTextOrNumbers','fontAtlases','ambiguous']}
summary={'schemaVersion':1,'game':'this-is-the-police','sourceManifest':'localization/assets/output-manifest.json','sourceManifestSha256':sha(A/'output-manifest.json'),'scope':'All exported raster textures and SVG documents. Assets count separately by asset file and path ID. Fonts, source-only reference images and ambiguous lettering are classified separately.','counts':counts,'translationScope':'All raster/vector images are excluded by owner; this is a technical content survey, not a translation assignment list.','imageTranslationAssignments':0,'method':'Assigned assistant visually reviewed all raster sheets, SVG sheets/previews, all recovered SVG previews, and enlarged candidates. Native OCR failed and was not used as evidence for absence.','definition':'Alphabetic text includes words, signatures, partial typography, single-letter branding, controller labels and card ranks. Ordinary artwork excludes isolated brand letters, control-label sprites and card ranks. Solid pseudo-text strokes and nonletter pictograms are excluded. Numbers are reported separately.','limits':['Counts describe observed asset content; not every asset is proven reachable in gameplay.','One raster cover resembles East Asian lettering; it remains ambiguous and is excluded from confirmed counts.','This counts asset occurrences, not unique translation phrases or deduplicated scenes. Raster and vector variants may represent the same artwork.','Small or heavily occluded wording may be untranscribable; visible letterforms still count.','No runtime launch or localized artwork production performed.'],'rendering':{'svgSources':1171,'finalRendered':len(rendered),'failures':0,'recovery':'31 original ImageMagick failures resolved with inline CSS and exclusion of image nodes matching SVGParser.OnNode. Original SVG files unchanged.','evidence':'code/SVGParser.cs'},'ocrAttempts':[{'route':'default, sandboxed','inputs':2467,'successful':0,'result':'nilError for every image'},{'route':'default, outside sandbox','inputs':1,'result':'hung; exact task-owned PID 55592 terminated'},{'route':'CPU-only, sandboxed','inputs':1,'successful':0,'result':'nilError'},{'route':'CPU-only, outside sandbox','inputs':1,'result':'hung; exact task-owned PID 56935 terminated'}],'coverage':{'rasterSheets':list(range(25)),'vectorPreviewSourceRange':[0,400],'vectorFinalSheets':list(range(3,len(final_sheets))),'recoveredPreviewAssets':len(recovered),'allSourceLocatorsAccountedFor':True},'inventory':'image-text-inventory.json','decisionFiles':{n:sha(O/n) for n in ['raster-decisions.tsv','vector-decisions.tsv']}}
save(O/'image-text-inventory.json',inventory);save(O/'summary.json',summary)
# A compact browseable list of every confirmed textual asset.
positives=[x for x in inventory if x['hasAlphabeticText'] or x['hasOnlyNumbers']]
with (O/'text-bearing-images.csv').open('w') as f:
 w=csv.DictWriter(f,fieldnames=['family','locator','source','classification','translationAssignment','notes']);w.writeheader();w.writerows({k:x[k] for k in w.fieldnames} for x in positives)
print(json.dumps(counts,indent=2))
