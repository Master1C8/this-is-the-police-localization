"""Read the shared UI inventory, including version-pinned extraction addenda."""
import json
import hashlib
import struct

def source_inputs(assets):
    """Only manifest-committed source extensions are translation inputs."""
    main=assets/'text/source.en.jsonl'
    rows=[json.loads(s) for s in main.read_text().splitlines()]
    result=[{'path':'text/source.en.jsonl','kind':'game-text','sourceLocale':'en',
             'occurrences':len(rows),'sha256':hashlib.sha256(main.read_bytes()).hexdigest()}]
    extension=assets/'text/extensions'
    if extension.exists():
        for record in validate_source_extensions(extension):
            result.append(dict(record,path='text/extensions/'+record['path'],sourceLocale='en'))
        from pathlib import Path
        root=Path(__file__).resolve().parents[1]
        expected={str(p.relative_to(root)):hashlib.sha256(p.read_bytes()).hexdigest()
                  for p in [root/'localization/review/ui-extra-source-candidates.json',
                            root/'localization/review/code-extra-source-candidates.json']}
        expected['localization/assets/text/source.en.jsonl']=hashlib.sha256(main.read_bytes()).hexdigest()
        document=json.loads((extension/'source-manifest.json').read_text())
        if document['inputHashes']!=expected:
            raise ValueError('Source extension authoring inputs changed; regenerate and review dependencies')
    return result

def validate_source_extensions(directory):
    manifest=directory/'source-manifest.json'
    if not manifest.is_file():
        raise ValueError('Source extension commit manifest is missing')
    document=json.loads(manifest.read_text())
    files=document['files']
    if [r['path'] for r in files]!=['ui-source.en.jsonl','code-source.en.jsonl']:
        raise ValueError('Unexpected source extension file set')
    for record in files:
        file=directory/record['path']
        if hashlib.sha256(file.read_bytes()).hexdigest()!=record['sha256']:
            raise ValueError('Source extension file hash mismatch: '+record['path'])
        if len(file.read_text().splitlines())!=record['occurrences']:
            raise ValueError('Source extension row count mismatch: '+record['path'])
    return files

def source_rows(assets):
    rows=[]
    for item in source_inputs(assets):
        rows.extend(json.loads(s) for s in (assets/item['path']).read_text().splitlines())
    if len({row['uid'] for row in rows})!=len(rows):
        raise ValueError('Overlapping source occurrence IDs')
    return rows

def preserved_sources(assets):
    from pathlib import Path
    root=Path(__file__).resolve().parents[1]
    policy=json.loads((root/'localization/review/intentional-source-preservation.json').read_text())
    main=assets/'text/source.en.jsonl'
    if hashlib.sha256(main.read_bytes()).hexdigest()!=policy['sourceSha256']:
        raise ValueError('Preservation policy source version differs')
    lookup={r['uid']:r for r in source_rows(assets)}
    result={}
    for item in policy['rows']:
        source=lookup[item['uid']]
        if source['id']!=item['id'] or hashlib.sha256(source['source'].encode()).hexdigest()!=item['sourceSha256']:
            raise ValueError('Preserved source binding differs: '+item['uid'])
        result[item['uid']]=source['source']
    return result

def load_ui(assets):
    rows = json.loads((assets/'ui-initial-values.json').read_text())
    addendum = assets/'ui-additional-initial-values.json'
    if addendum.exists():
        rows += json.loads(addendum.read_text())
    identities = [(row['asset'], row['pathId']) for row in rows]
    if len(set(identities)) != len(identities):
        raise ValueError('Overlapping UI extraction identities; reconcile the addendum')
    return rows

def validate_ui_addendum(assets, data):
    """Compare every supplemental field with its pinned original serialized object."""
    path = assets/'ui-additional-initial-values.json'
    if not path.exists():
        return 0
    import UnityPy
    from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
    receipt = json.loads((assets/'ui-additional-extraction.json').read_text())
    if hashlib.sha256(path.read_bytes()).hexdigest() != receipt['outputSha256']:
        raise ValueError('UI addendum differs from extraction receipt')
    if hashlib.sha256((assets/'installation-files.json').read_bytes()).hexdigest() != receipt['installationManifestSha256']:
        raise ValueError('UI addendum installation identity differs')
    rows = json.loads(path.read_text())
    load_ui(assets)  # Enforce disjoint base/addendum object identities.
    if len(rows) != receipt['additionalObjects']:
        raise ValueError('UI addendum object count differs')
    generator = TypeTreeGenerator('5.4.5f1')
    generator.load_local_dll_folder(str(data/'Managed'))
    environments = {}
    for row in rows:
        asset = row['asset']
        if asset not in environments:
            env = UnityPy.load(str(data/asset));env.typetree_generator = generator
            environments[asset] = {o.path_id:o for o in env.objects}
        obj = environments[asset][row['pathId']]
        tree = obj.read_typetree(check_read=True)
        if row['class'] == 'TextMeshPro':
            fid,pid = struct.unpack_from('<iq',obj.get_raw_data(),16)
            tree['m_Script'] = {'m_FileID':fid,'m_PathID':pid}
        if tree != row['data'] or obj.byte_size != row['bytes'] or obj.type.name != row['type']:
            raise ValueError('UI addendum object differs: '+asset+':'+str(row['pathId']))
    return len(rows)
