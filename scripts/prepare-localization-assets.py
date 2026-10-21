#!/usr/bin/env python3
"""Read-only, version-pinned localization export; never writes to the installation."""
import argparse, collections, hashlib, json, os, re, shutil, struct, subprocess, sys
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from PIL import Image, ImageDraw

DATA = Path('/Applications/This Is the Police.app/Contents/Resources/Data')
ROOT = Path(__file__).resolve().parents[1]
PIN = json.loads((ROOT/'source/extracted/manifest.json').read_text())
TOKENS = re.compile(r'\{[^{}]*\}|<[^<>]*>')
def sha(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
    return h.hexdigest()
def dump(p,v):
    p.parent.mkdir(parents=True,exist_ok=True)
    p.write_text(json.dumps(v,ensure_ascii=True,indent=2)+'\n')
def lines(p,rows):
    p.parent.mkdir(parents=True,exist_ok=True)
    p.write_text(''.join(json.dumps(r,ensure_ascii=True)+'\n' for r in rows))
def parse_text(raw,expected_slots=8):
    pos=28
    def integer():
        nonlocal pos
        n=struct.unpack_from('<i',raw,pos)[0];pos+=4;return n
    def string():
        nonlocal pos
        n=integer();assert 0<=n<=len(raw)-pos
        s=raw[pos:pos+n].decode('utf-8');pos=(pos+n+3)&~3;return s
    name=string();assert name=='TextDatabase'
    rows=[]
    for ordinal in range(integer()):
        key=string();n=integer();assert n==expected_slots
        rows.append({'ordinal':ordinal,'id':key,'values':[string() for _ in range(n)]})
    langs=[integer() for _ in range(integer())];default=integer();assert pos==len(raw)
    return {'headerHex':raw[:28].hex(),'name':name,'rows':rows,'languages':langs,'defaultLanguage':default}
def encode_text(doc):
    out=bytearray.fromhex(doc['headerHex'])
    def integer(n):out.extend(struct.pack('<i',n))
    def string(s):
        b=s.encode('utf-8');integer(len(b));out.extend(b);out.extend(b'\0'*((-len(out))%4))
    string(doc['name']);integer(len(doc['rows']))
    for row in doc['rows']:
        string(row['id']);integer(len(row['values']))
        for s in row['values']:string(s)
    integer(len(doc['languages']))
    for n in doc['languages']:integer(n)
    integer(doc['defaultLanguage']);return bytes(out)
def main():
    ap=argparse.ArgumentParser();ap.add_argument('--data',type=Path,default=DATA);ap.add_argument('--output',type=Path,default=ROOT/'localization/assets');ap.add_argument('--code',type=Path,required=True);ap.add_argument('--reuse',type=Path);args=ap.parse_args()
    D=args.data;O=args.output
    if O.exists():raise SystemExit('Use a new output folder; evidence is never overwritten.')
    for item in PIN['inputs']:
        p=D/Path(item['path']).relative_to(DATA)
        assert sha(p)==item['sha256'],str(p)+' changed; review source version first'
    O.mkdir(parents=True)
    script_env=UnityPy.load(str(D/'globalgamemanagers.assets'))
    scripts={o.path_id:o.read().m_ClassName for o in script_env.objects if o.type.name=='MonoScript'}
    generator=TypeTreeGenerator('5.4.5f1');generator.load_local_dll_folder(str(D/'Managed'))
    catalog=[];files=[];bindings=[];ui=[];font_index=[];svg_index=[];failures=[];counts={};thumbs=[];sheet_index=[];protected=[]
    for p in sorted(D.rglob('*')):
        if p.is_file():files.append({'path':str(p.relative_to(D)),'bytes':p.stat().st_size,'sha256':sha(p)})
    dump(O/'installation-files.json',files)
    if args.reuse:
        assert json.loads((args.reuse/'installation-files.json').read_text())==files, 'Reuse input identity mismatch'
    selected=[p for p in sorted(D.iterdir()) if p.suffix=='.assets' or p.name=='globalgamemanagers' or re.fullmatch(r'level\d+',p.name)]
    for p in selected:
        print('Reading',p.name,flush=True)
        env=UnityPy.load(str(p));env.typetree_generator=generator
        counts[p.name]=dict(collections.Counter(o.type.name for o in env.objects))
        for o in env.objects:
            typ=o.type.name;loc=f'{p.name}:{o.path_id}';base={'asset':p.name,'pathId':o.path_id,'type':typ,'bytes':o.byte_size}
            if typ=='MonoBehaviour':
                raw=o.get_raw_data();fid,pid=struct.unpack_from('<iq',raw,16)
                external=o.assets_file.externals[fid-1].path if 0<fid<=len(o.assets_file.externals) else ''
                cl=scripts.get(pid,'') if Path(external).name=='globalgamemanagers.assets' else ''
                if cl not in ['TMP_FontAsset','TMP_Settings','UITextLocalizer','TextMeshProUGUI','TextMeshPro','Text','SVGDocumentAsset','SVGAsset']:continue
                if cl=='SVGAsset':
                    # Generated reader stalls on this layout. Parse only verified
                    # name/timestamp/PPtr prefix; retain every original byte.
                    n=struct.unpack_from('<i',raw,28)[0];assert 0<=n<len(raw)-32
                    name=raw[32:32+n].decode('utf-8');pos=(32+n+3)&~3
                    timestamp,df,dp,mf,mp=struct.unpack_from('<qiqiq',raw,pos)
                    rel=f'vector-bindings/{p.name}/{o.path_id}.bin';(O/rel).parent.mkdir(parents=True,exist_ok=True);(O/rel).write_bytes(raw)
                    dump(O/(rel+'.json'),dict(base,name=name,output=rel,sha256=sha(O/rel),documentAsset={'m_FileID':df,'m_PathID':dp},sharedMesh={'m_FileID':mf,'m_PathID':mp},remainingFields='preserved as exact raw bytes; semantic parser not accepted'))
                    continue
                try:t=o.read_typetree(check_read=True)
                except Exception as ex:failures.append({'locator':loc,'class':cl,'error':str(ex)});continue
                # GeneratorAPI misreads MonoBehaviour m_Script endianness. Correct only
                # the known header using raw bytes; all other serialized fields retained.
                t['m_Script']={'m_FileID':fid,'m_PathID':pid}
                if cl=='UITextLocalizer':bindings.append(dict(base,**{'class':cl,'data':t}));continue
                if cl in ['TextMeshProUGUI','TextMeshPro','Text']:
                    ui.append(dict(base,**{'class':cl,'data':t,'classification':'needs-review','reason':'Serialized initial value; runtime may overwrite. Do not translate blindly.'}));continue
                if cl=='TMP_FontAsset':
                    rel=f'fonts/{p.name}/{o.path_id}.json';dump(O/rel,t)
                    font_index.append(dict(base,name=t['m_Name'],output=rel,glyphs=len(t.get('m_glyphInfoList',[])),atlas=t.get('atlas'),fallback=t.get('fallbackFontAssets')))
                elif cl=='TMP_Settings':dump(O/'fonts/tmp-settings.json',t)
                elif cl=='SVGDocumentAsset':
                    rel=f'vectors/{p.name}/{o.path_id}.svg';(O/rel).parent.mkdir(parents=True,exist_ok=True);(O/rel).write_bytes(t['_svgFile'].encode('utf-8'))
                    svg_index.append(dict(base,output=rel,sha256=sha(O/rel),hasTextElement=bool(re.search(r'<(?:\w+:)?text(?:\s|>)',t['_svgFile'])),classification='needs-visual-review',reason='Outlined lettering is not detectable by text-element search.'))
                else:
                    # Preserve baked vector geometry and SVGDocumentAsset links.
                    rel=f'vector-bindings/{p.name}/{o.path_id}.json';dump(O/rel,t)
                continue
            if typ=='TextMesh':
                ui.append(dict(base,**{'class':'TextMesh','data':o.read_typetree(check_read=True),'classification':'needs-review','reason':'Native world-space text; runtime may overwrite.'}))
                continue
            if typ not in ['Texture2D','Sprite','Font','TextAsset','AudioClip']:continue
            t=o.read_typetree();base['name']=t.get('m_Name','')
            if typ=='Texture2D':
                base.update({k:t.get(k) for k in ['m_Width','m_Height','m_TextureFormat','m_StreamData']})
                if t['m_Width']==0 and t['m_Height']==0 and not t.get('image data') and t['m_StreamData']['size']==0:
                    rel=f'empty-textures/{p.name}/{o.path_id}.bin';(O/rel).parent.mkdir(parents=True,exist_ok=True);(O/rel).write_bytes(o.get_raw_data())
                    base.update(rawOutput=rel,sha256=sha(O/rel),classification='not-applicable',reason='Zero dimensions, zero inline image bytes and zero streamed payload; no pixels to export.')
                    catalog.append(base);continue
                rel=f'images/{p.name}/{o.path_id}.png'
                try:
                    (O/rel).parent.mkdir(parents=True,exist_ok=True)
                    if args.reuse and (args.reuse/rel).is_file():
                        with Image.open(args.reuse/rel) as check:check.verify()
                        im=Image.open(args.reuse/rel);im.load()
                        assert im.size==(t['m_Width'],t['m_Height'])
                        os.link(args.reuse/rel,O/rel)
                    else:
                        im=o.read().image;im.save(O/rel)
                    base.update(output=rel,sha256=sha(O/rel),mode=im.mode,classification='needs-visual-review')
                    th=im.convert('RGBA');th.thumbnail((120,100));thumbs.append((loc,base['name'],th.copy()))
                    if len(thumbs)==100:
                        sheet_index.append(save_sheet(O,thumbs,len(sheet_index)));thumbs=[]
                except Exception as ex:failures.append({'locator':loc,'type':typ,'error':str(ex)})
            elif typ=='Sprite':
                base['data']=t # rect, atlas references, UV/pivot/borders and original geometry
            elif typ=='Font':
                raw=bytes(t.pop('m_FontData',[]));rel=f'fonts/{p.name}/{o.path_id}.ttf'
                if raw:(O/rel).parent.mkdir(parents=True,exist_ok=True);(O/rel).write_bytes(raw);base.update(output=rel,sha256=sha(O/rel))
                base.update(data=t,fontDataBytes=len(raw))
            elif typ=='TextAsset':
                raw=t['m_Script'];raw=raw.encode('utf-8','surrogateescape') if isinstance(raw,str) else bytes(raw)
                rel=f'embedded/{p.name}/{o.path_id}-'+re.sub(r'[^\w. -]','_',base['name'])
                (O/rel).parent.mkdir(parents=True,exist_ok=True);(O/rel).write_bytes(raw)
                base.update(output=rel,sha256=sha(O/rel),classification='video-review-pending' if base['name'].endswith('.avi') else 'preserve-exactly')
            elif typ=='AudioClip':base['data']=t # metadata and external stream ranges, no audio transcoding
            catalog.append(base)
        if p.name=='resources.assets':
            obj=next(o for o in env.objects if o.path_id==39290);raw=obj.get_raw_data();doc=parse_text(raw)
            assert encode_text(doc)==raw,'No-op binary reconstruction differs'
            dump(O/'text-database.original.json',doc)
            rows=[{'uid':f'TextDatabase/{r["ordinal"]:05d}','ordinal':r['ordinal'],'id':r['id'],'source':r['values'][0],'target':None,'protectedTokens':TOKENS.findall(r['values'][0])} for r in doc['rows']]
            lines(O/'text/source.en.jsonl',rows)
            dump(O/'text/duplicate-keys.json',json.loads((ROOT/'source/extracted/duplicate-keys.json').read_text()))
            protected.append({'locator':'resources.assets:39290','classification':'preserve-exactly-except-English-slot','original':'text-database.original.json','rules':['headerHex','name','ordered row ordinal and id','all seven existing non-English values','languages','defaultLanguage','source token multisets in English slot']})
            # Binary substitution probe only; no asset container/game launch.
            probe=json.loads(json.dumps(doc));probe['rows'][0]['values'][0]='SYNTHETIC e\u0301 العربية हिन्दी ไทย 日本語 {0}'
            decoded=parse_text(encode_text(probe));assert decoded==probe
            dump(O/'checks/text-roundtrip.json',{'noOpExactBytes':True,'allRowsAndAllLanguageValuesCompared':True,'bytes':len(raw),'rawSha256':hashlib.sha256(raw).hexdigest(),'syntheticUtf8BinaryReadBack':True,'containerReinsertion':'not-run','runtime':'not-run'})
    if thumbs:sheet_index.append(save_sheet(O,thumbs,len(sheet_index)))
    dump(O/'objects.json',catalog);dump(O/'object-counts.json',counts);dump(O/'ui-localizers.json',bindings);dump(O/'ui-initial-values.json',ui);dump(O/'fonts/index.json',font_index);dump(O/'vectors/index.json',svg_index);dump(O/'image-contact-sheets/index.json',sheet_index);dump(O/'unprocessed.json',failures)
    # Owner excludes credits from translation. Retain their exact original values
    # only as protected context; never generate a translator-facing credits table.
    excluded_credits=0
    for p in sorted((ROOT/'source/extracted').glob('*Database.json')):
        d=json.loads(p.read_text());dest='context/'+p.name;dump(O/dest,d)
        def walk(v,path):
            if isinstance(v,dict):
                for k,x in v.items():walk(x,path+'/'+str(k).replace('~','~0').replace('/','~1'))
            elif isinstance(v,list):
                for i,x in enumerate(v):walk(x,path+'/'+str(i))
            else:
                protected.append({'file':dest,'pointer':path,'classification':'preserve-exactly','original':v,'reason':'Owner excluded credits from translation' if p.stem=='CreditsDatabase' else 'Context database/runtime control; not a translation surface'})
        walk(d,'')
        if p.stem=='CreditsDatabase':excluded_credits=len(d['data']['Items'])
    lines(O/'preserve-exactly.jsonl',protected)
    needed=['TextDatabase','TextData','BaseDatabase','BaseData','DataAssetManager','UITextLocalizer','OptionsManager','GameSettings','StoryTextField','StoryScene','TextQuest','TextQuestData','TextQuestAnswers','SideQuest','CityHallSideQuest22Assignment','Credits','CreditsData','CreditsFormats','GangInterrogation','GangInterrogationQuestionPack','StaticInvestigation','RGInvestigation','SerialKillerData','Employee','Vinyl','PsychoTestQuestion','SerialKillerMurder','NewspaperManager','SerialKillerDatabase','TextQuestDatabase','InvestigationDatabase','GangInterrogationQuestion']
    for name in needed:
        p=args.code/(name+'.cs')
        if p.exists():(O/'code').mkdir(exist_ok=True);shutil.copyfile(p,O/'code'/p.name)
    for name in ['TMP_FontAsset','TMP_Text','TMP_Settings','TextMeshProUGUI']:
        p=args.code/'TMPro'/(name+'.cs')
        if p.exists():(O/'code/TMPro').mkdir(parents=True,exist_ok=True);shutil.copyfile(p,O/'code/TMPro'/p.name)
    dump(O/'summary.json',{'schemaVersion':1,'game':'this-is-the-police','sourceLocale':'en','unityVersion':'5.4.5f1','textRows':len(rows),'uniqueTextKeys':len(set(r['id'] for r in rows)),'sourceWordsWhitespaceSplit':sum(len(r['source'].split()) for r in rows),'creditsRows':0,'excludedCreditsRows':excluded_credits,'imageTranslationAssignments':0,'visualAssetsRole':'technical-reference-only; excluded by owner','cataloguedObjects':len(catalog),'uiLocalizers':len(bindings),'uiInitialValues':len(ui),'fontAssets':len(font_index),'vectors':len(svg_index),'textureExports':sum('output' in x and x['type']=='Texture2D' for x in catalog),'failures':len(failures),'emptyTextures':sum(x.get('classification')=='not-applicable' for x in catalog),'dependencies':{'UnityPy':UnityPy.__version__,'TypeTreeGeneratorAPI':'0.0.10'},'translationReadiness':'needs-review','runtime':'not-run','containerReinsertion':'not-run'})
    subprocess.run([sys.executable,str(ROOT/'scripts/write-translation-asset-list.py'),'--assets',str(O)],check=True)
    dump(O/'output-manifest.json',[{'path':str(p.relative_to(O)),'bytes':p.stat().st_size,'sha256':sha(p)} for p in sorted(O.rglob('*')) if p.is_file()])
    print((O/'summary.json').read_text())
def save_sheet(O,thumbs,n):
    im=Image.new('RGB',(1400,1300),'#555555');draw=ImageDraw.Draw(im)
    for i,(loc,name,th) in enumerate(thumbs):
        x=(i%10)*140;y=(i//10)*130;im.paste(th,(x+(140-th.width)//2,y),th)
        draw.text((x+2,y+101),loc.replace('.assets','')[:25],fill='white')
        draw.text((x+2,y+114),name.encode('ascii','replace').decode()[:22],fill='white')
    rel=f'image-contact-sheets/{n:03d}.jpg';(O/rel).parent.mkdir(parents=True,exist_ok=True);im.save(O/rel,quality=86)
    return {'output':rel,'objects':[x[0] for x in thumbs],'status':'needs-visual-review'}
if __name__=='__main__':main()
