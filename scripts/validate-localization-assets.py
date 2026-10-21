#!/usr/bin/env python3
"""Validate every exported byte binding and optionally a complete translated table."""
import argparse, collections, hashlib, importlib.util, json, re
from pathlib import Path
import UnityPy
from PIL import Image
from localization_inventory import validate_ui_addendum,source_inputs,source_rows,preserved_sources

def readlines(p):return [json.loads(s) for s in p.read_text().splitlines()]
def sha(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
    return h.hexdigest()
def validate_candidate(rows,target,preserve=None):
    def require(ok,msg):
        if not ok:raise ValueError(msg)
    tokens=re.compile(r"\{[^{}]*\}|<[^<>]*>")
    require(len(target)==len(rows),'Candidate must contain every occurrence')
    seen={}
    for src,dst in zip(rows,target):
        for k in ['uid','ordinal','id','source','protectedTokens']:require(dst.get(k)==src[k],'Candidate changed '+k+' at '+src['uid'])
        require(set(dst)==set(src),'Candidate fields changed at '+src['uid'])
        for k in src:
            if k!='target':require(dst[k]==src[k],'Candidate changed '+k+' at '+src['uid'])
        require(isinstance(dst.get('target'),str),'Missing target: '+src['uid'])
        require(not src['source'] or bool(dst['target'].strip()),'Empty target triggers English fallback: '+src['uid'])
        require(collections.Counter(tokens.findall(dst['target']))==collections.Counter(src['protectedTokens']),'Protected token mismatch: '+src['uid'])
        if preserve and src['uid'] in preserve:
            require(dst['target']==preserve[src['uid']],'Owner-excluded source changed: '+src['uid'])
        if src['id'].startswith('SCENE') and ':' in src['source']:
            require(':' in dst['target'] or '：' in dst['target'],'Lost story speaker separator: '+src['uid'])
        if src['id'] in seen:require(seen[src['id']]==dst['target'],'Conflicting translations for last-wins duplicate: '+src['id'])
        seen[src['id']]=dst['target']

def main():
    root=Path(__file__).resolve().parents[1]
    ap=argparse.ArgumentParser();ap.add_argument('--assets',type=Path,default=root/'localization/assets');ap.add_argument('--candidate',type=Path);ap.add_argument('--output',type=Path);args=ap.parse_args();O=args.assets
    def require(ok,msg):
        if not ok:raise ValueError(msg)
    scope_path=root/'localization/scope.json';scope=json.loads(scope_path.read_text())
    require(all(scope[k] is False for k in ['translateCredits','translateRasterTextures','translateVectorImages']),'Owner exclusions changed; reconcile translation list before validation')
    assignments=json.loads((O/'translation-assets.json').read_text())
    require(assignments['scopeSha256']==sha(scope_path),'Translation asset list uses stale scope')
    require(assignments['translationInputs']==source_inputs(O),'Source assignment list is stale, incomplete or includes excluded resources')
    require(assignments['imageTranslationAssignments']==assignments['creditsTranslationAssignments']==0,'Images/credits must have zero translation assignments')
    require(assignments['translationInputs'][0]['sha256']==sha(O/'text/source.en.jsonl'),'Text assignment source changed')
    manifest=json.loads((O/'output-manifest.json').read_text())
    for r in manifest:require(sha(O/r['path'])==r['sha256'],'Changed or damaged export: '+r['path'])
    files=json.loads((O/'installation-files.json').read_text());data=Path('/Applications/This Is the Police.app/Contents/Resources/Data')
    for r in files:require(sha(data/r['path'])==r['sha256'],'Installation changed: '+r['path'])
    additional_ui=validate_ui_addendum(O,data)
    spec=importlib.util.spec_from_file_location('preparation',root/'scripts/prepare-localization-assets.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
    doc=json.loads((O/'text-database.original.json').read_text());e=UnityPy.load(str(data/'resources.assets'))
    obj=next(o for o in e.objects if o.path_id==39290)
    require(module.encode_text(doc)==obj.get_raw_data(),'Complete original TextDatabase bytes differ')
    original=json.loads((root/'source/extracted/english-text.json').read_text());rows=readlines(O/'text/source.en.jsonl')
    require(len(rows)==len(original)==len(doc['rows']),'Row coverage mismatch')
    require(len(set(r['uid'] for r in rows))==len(rows),'Duplicate occurrence UID')
    for row,old,raw in zip(rows,original,doc['rows']):
        require({'ordinal':row['ordinal'],'id':row['id'],'text':row['source']}==old,'Prior extraction differs: '+row['uid'])
        require((row['ordinal'],row['id'],row['source'])==(raw['ordinal'],raw['id'],raw['values'][0]),'Raw alignment differs')
    image_count=0
    for obj in json.loads((O/'objects.json').read_text()):
        if obj['type']!='Texture2D' or 'output' not in obj:continue
        with Image.open(O/obj['output']) as im:
            require(im.size==(obj['m_Width'],obj['m_Height']) and im.mode==obj['mode'],'Image dimension/mode differs: '+obj['output'])
            im.verify()
        image_count+=1
    require(not (O/'text/credits.en.jsonl').exists(),'Credits are excluded: translator-facing credits table must not exist')
    protected=readlines(O/'preserve-exactly.jsonl');checked=0;context={}
    for r in protected:
        if 'pointer' not in r:continue
        if r['file']=='context/CreditsDatabase.json':require(r['classification']=='preserve-exactly','Credits must remain protected and excluded')
        if r['file'] not in context:context[r['file']]=json.loads((O/r['file']).read_text())
        value=context[r['file']]
        for k in r['pointer'].split('/')[1:]:
            k=k.replace('~1','/').replace('~0','~');value=value[int(k)] if isinstance(value,list) else value[k]
        require(type(value)==type(r['original']) and value==r['original'],'Protected scalar differs: '+r['file']+r['pointer']);checked+=1
    candidate_result='not-supplied'
    if args.candidate:
        validate_candidate(source_rows(O),readlines(args.candidate),preserved_sources(O))
        candidate_result='passed-structure-only'
    result={'status':'passed','excludedImagesAndCredits':'passed','checkedOutputFiles':len(manifest),'checkedInstallationFiles':len(files),'textOccurrences':len(rows),'uniqueTextKeys':len(set(r['id'] for r in rows)),'contextScalarsExactlyCompared':checked,'pngIntegrityDimensionsAndModes':image_count,'allEightLanguageSlotsBinaryEquality':True,'priorEnglishExtractionEquality':True,'candidate':candidate_result,'semanticReview':'not-run','runtime':'not-run','containerReinsertion':'not-run'}
    result['additionalWorldSpaceUiObjectsExactlyCompared']=additional_ui
    result['translationSourceOccurrences']=len(source_rows(O))
    result['translationSourceFiles']=len(assignments['translationInputs'])
    result['mainTableOpeningCreditsPreservedByPolicy']=len(preserved_sources(O))
    text=json.dumps(result,indent=2)+'\n'
    if args.output:args.output.write_text(text)
    print(text,end='')
if __name__=='__main__':main()
