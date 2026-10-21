#!/usr/bin/env python3
"""Generate the translation assignment list from the owner-approved scope."""
import argparse,hashlib,json
from pathlib import Path
from localization_inventory import source_inputs
R=Path(__file__).resolve().parents[1]
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--assets',type=Path,default=R/'localization/assets');args=ap.parse_args();A=args.assets
 policy_path=R/'localization/scope.json';policy=json.loads(policy_path.read_text())
 if any(policy[k] for k in ['translateCredits','translateRasterTextures','translateVectorImages']):raise ValueError('This text-only asset-list writer requires the current owner exclusions')
 inputs=source_inputs(A)
 result={'schemaVersion':1,'scopeFile':'localization/scope.json','scopeSha256':hashlib.sha256(policy_path.read_bytes()).hexdigest(),'translationInputs':inputs,'excluded':{'credits':True,'rasterTextures':True,'vectorImages':True},'imageTranslationAssignments':0,'creditsTranslationAssignments':0,'technicalReferences':'All other extracted assets are context, engine evidence or preserved originals; they are not translation assignments.','readiness':'Source/UI classification and renderer gates remain separate; inclusion is not editorial acceptance. Main-table opening credits have an explicit preserve-English policy.'}
 (A/'translation-assets.json').write_text(json.dumps(result,indent=2)+'\n')
 print(json.dumps({'textOccurrences':sum(r['occurrences'] for r in inputs),'sourceFiles':len(inputs),'imageTranslationAssignments':0,'creditsTranslationAssignments':0}))
if __name__=='__main__':main()
