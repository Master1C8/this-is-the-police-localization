#!/usr/bin/env python3
"""Export included logical UI/code sources. Publish the commit manifest last."""
import argparse,hashlib,json,re
from pathlib import Path
from localization_inventory import load_ui

ROOT=Path(__file__).resolve().parents[1]
TOKENS=re.compile(r'\{[^{}]*\}|<[^<>]*>')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write_rows(p,rows):p.write_text(''.join(json.dumps(r,ensure_ascii=True)+'\n' for r in rows))
def main():
    ap=argparse.ArgumentParser();ap.add_argument('--assets',type=Path,default=ROOT/'localization/assets');ap.add_argument('--output',type=Path);ap.add_argument('--fail-after-ui',action='store_true',help=argparse.SUPPRESS);a=ap.parse_args()
    assets=a.assets;output=a.output or assets/'text/extensions'
    ui_path=ROOT/'localization/review/ui-extra-source-candidates.json';code_path=ROOT/'localization/review/code-extra-source-candidates.json'
    ui=json.loads(ui_path.read_text())['rows'];code=json.loads(code_path.read_text())['rows']
    actual={(r['asset'],r['pathId']):r for r in load_ui(assets)}
    main=[json.loads(s) for s in (assets/'text/source.en.jsonl').read_text().splitlines()]
    ids={r['id'] for r in main};uids={r['uid'] for r in main};groups=[]
    for kind,items in [('ui',ui),('code',code)]:
        rows=[]
        for ordinal,item in enumerate(items):
            if not item.get('inclusionDecision'):raise ValueError('Source inclusion not recorded: '+item['uid'])
            uid=item['uid'];key='VNR_'+kind.upper()+'_'+re.sub(r'[^A-Za-z0-9_]','_',uid.split(':',1)[1])
            if uid in uids or key in ids:raise ValueError('Source identity collision: '+uid)
            uids.add(uid);ids.add(key)
            if kind=='ui':
                original=actual[(item['asset'],item['pathId'])]
                if original['data'][item['field']]!=item['source']:raise ValueError('UI source field differs: '+uid)
                source=item['source'];binding={'kind':'serialized-logical-text','asset':item['asset'],'pathId':item['pathId'],'field':item['field'],'hierarchy':item['hierarchy'],'renderer':original['class'],'expectedSource':source}
            else:
                source=item['sourceTemplate'];binding={'kind':item['bindingKind'],'originalLiteral':item['originalLiteral'],'runtimeValue':item['runtimeValue'],'literalEvidence':item['literalEvidence'],'context':item['context']}
            rows.append({'uid':uid,'ordinal':ordinal,'id':key,'source':source,'target':None,'protectedTokens':TOKENS.findall(source),'binding':binding})
        groups.append(rows)
    # Exclusive new directory. Partial files are retained on failure and rejected by
    # readers until source-manifest.json exists and verifies every file. This is a
    # manifest-last logical commit, not a filesystem transaction across two files.
    output.mkdir(parents=True,exist_ok=False)
    files=[]
    for i,(name,kind,rows) in enumerate(zip(['ui-source.en.jsonl','code-source.en.jsonl'],['serialized-logical-text','code-visible-text'],groups)):
        p=output/name;write_rows(p,rows);files.append({'path':name,'kind':kind,'occurrences':len(rows),'sha256':sha(p)})
        if i==0 and a.fail_after_ui:raise RuntimeError('Injected failure after UI source write; manifest intentionally absent')
    document={'schemaVersion':1,'status':'source-exported; full source/editorial/renderer acceptance remains separate','sourceLocale':'en','files':files,'inputHashes':{str(ui_path.relative_to(ROOT)):sha(ui_path),str(code_path.relative_to(ROOT)):sha(code_path),'localization/assets/text/source.en.jsonl':sha(assets/'text/source.en.jsonl')},'generatorSha256':sha(Path(__file__)),'commitBoundary':'Manifest written last; incomplete directories must not be assigned to translators. No targets authored; original installation untouched.'}
    (output/'source-manifest.json').write_text(json.dumps(document,indent=2)+'\n')
    print(json.dumps({'uiOccurrences':len(groups[0]),'codeTemplates':len(groups[1]),'commitManifest':str(output/'source-manifest.json')}))
if __name__=='__main__':main()
