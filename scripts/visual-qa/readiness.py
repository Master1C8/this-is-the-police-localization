#!/usr/bin/env python3
"""Inventory screenshot readiness without game launches or model calls.

The global font union can prove missing characters, but cannot prove that a
particular face/fallback route renders a character. Native visual review is
always required. Completion percentages measure captured frames, not editorial QA.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import unicodedata

ROOT=Path(__file__).resolve().parents[2]
def read(p):return json.loads(p.read_text())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--output',type=Path);a=p.parse_args()
 fonts=ROOT/'localization/assets/fonts/index.json';available=set();inputs={str(fonts.relative_to(ROOT)):sha(fonts)}
 for font in read(fonts):
  file=ROOT/'localization/assets'/font['output'];available.update(g['id'] for g in read(file)['m_glyphInfoList']);inputs[str(file.relative_to(ROOT))]=sha(file)
 evidence=ROOT/'localization/candidates/font-runtime-ru-48c635e69d22-02/font-runtime-evidence.json';runtime=read(evidence)
 assert sha(evidence)=='21ba77b79b0ac13157d79ead2fb87ac762460fa2c53e4f51f5655c83ed687ffe'
 assert runtime['dllSha256']=='bf565c3aff32d91652456228ed289d8969795e9674ace6a53b2e3f22655045bf'
 for arg in runtime['compilerArgs']:
  if not arg.startswith('-resource:'):continue
  file=Path(arg[len('-resource:'):].split(',')[0]);assert sha(file)==runtime['embeddedFiles'][file.name]
  inputs[str(file.relative_to(ROOT))]=sha(file)
  if file.suffix=='.json':
   d=read(file);available.update(g['id'] for g in d.get('glyphs',[d.get('glyph')]) if g)
 rows=[];identities=read(ROOT/'localization/runtime-locales.json')['locales']
 for loc in read(ROOT/'localization/multilingual/manifest.json')['locales']:
  code=loc if isinstance(loc,str) else loc['locale'];progress=read(ROOT/'localization/multilingual/locales'/code/'progress.json')
  completed=progress['translatedDistinctKeys']==progress['totalTranslatableDistinctKeys'];candidate=Path(progress['draftFile']);missing=[]
  if completed:
   assert sha(candidate)==progress['artifactHashes'][str(candidate)]
   chars={ord(c) for line in candidate.read_text().splitlines() for c in (json.loads(line)['target'] or '') if c.isalpha() or unicodedata.category(c).startswith('M')};missing=sorted(chars-available)
  captures=[]
  for path in sorted((ROOT/'localization/screenshots').glob('*/review/evidence.json')):
   report=read(path)
   if report.get('publishingLocale')==code and report.get('candidateSha256')==sha(candidate):captures.append((path,report))
  accepted=[r for _,r in captures if r.get('result')=='pass'];count=7 if accepted else max([len(r.get('screens',[])) for _,r in captures]+[0])
  staged=bool(identities[code].get('candidatePath'))
  latest=captures[-1][1] if captures else {}
  status='reviewed' if accepted else 'visual-repair-required' if latest.get('visualReview',{}).get('status')=='fail' else 'capture-review-pending' if count==7 else 'draft-incomplete' if not completed else 'staged-for-native-review' if staged else 'missing-font-characters' if missing else 'ready-for-native-probe'
  rows.append({'locale':code,'translationPercent':progress['translationPercent'],'draftComplete':completed,'candidateSha256':sha(candidate),'status':status,'capturedFrames':count,'capturePercent':round(count/7*100,1),'missingAlphabeticOrMarkCodepoints':[f'U+{c:04X}' for c in missing],'missingCharacters':''.join(chr(c) for c in missing),'captureEvidence':[str(path.relative_to(ROOT)) for path,_ in captures]})
 result={'updatedAt':datetime.datetime.now(datetime.timezone.utc).isoformat(),'scope':'23 additional draft locales. Accepted Russian seven-screen reference preserved separately.','fontUnionCount':len(available),'fontInputs':inputs,'limitation':'Union absence proves no packaged glyph. Union presence does not prove per-face fallback, shaping, wrapping or visual acceptance. All seven native frames require visual inspection.','locales':rows}
 if a.output:
  output=a.output.absolute();output.relative_to(ROOT);output.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n')
 print('Locale | Draft | Screens | Capture | Status')
 for r in rows:print(f"{r['locale']:6} | {r['translationPercent']:5.1f}% | {r['capturedFrames']}/7 | {r['capturePercent']:5.1f}% | {r['status']}"+(f" ({len(r['missingAlphabeticOrMarkCodepoints'])} absent in original fonts)" if r['missingAlphabeticOrMarkCodepoints'] else ''))

if __name__=='__main__':main()
