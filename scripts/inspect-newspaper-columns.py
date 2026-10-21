#!/usr/bin/env python3
"""Inspect newspaper decoration without decoding SVG or multilingual tables."""
import argparse
import hashlib
import json
from pathlib import Path

import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

ROOT = Path(__file__).resolve().parents[1]
DATA = Path('/Applications/This Is the Police.app/Contents/Resources/Data')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    if args.output.exists():
        raise ValueError('Preserve earlier evidence; choose a new output path')
    topology_path = ROOT / 'localization/review/evidence/newspaper-display/column-topology.json'
    topology = json.loads(topology_path.read_text())
    assert sha(DATA / topology['asset']) == topology['assetSha256']
    generator = TypeTreeGenerator('5.4.5f1')
    generator.load_local_dll_folder(str(DATA / 'Managed'))
    env = UnityPy.load(str(DATA / topology['asset']))
    env.typetree_generator = generator
    objects = {obj.path_id: obj for obj in env.objects}
    resources = UnityPy.load(str(DATA / 'resources.assets'))
    resource_objects = {obj.path_id: obj for obj in resources.objects}
    images = []
    for paper in topology['newspapers']:
        for column in paper['columns']:
            for node in column['nodes']:
                for component in node['components']:
                    if component['class'] != 'Image':
                        continue
                    obj = objects[component['pathId']]
                    tree = obj.read_typetree(check_read=True)
                    pointer = tree['m_Sprite']
                    assert pointer['m_FileID'] > 0
                    external = Path(obj.assets_file.externals[pointer['m_FileID'] - 1].path).name
                    assert external == 'resources.assets'
                    assert tree['m_Material'] == {'m_FileID': 0, 'm_PathID': 0}
                    images.append({
                        'newspaper': paper['controllerPathId'],
                        'column': column['rootGo'],
                        'imagePathId': obj.path_id,
                        'sprite': pointer,
                        'external': external,
                        'material': tree['m_Material'],
                        'color': tree['m_Color'],
                        'imageType': tree['m_Type'],
                        'rawSha256': hashlib.sha256(obj.get_raw_data()).hexdigest(),
                    })
    sprite_ids = sorted({row['sprite']['m_PathID'] for row in images})
    sprites = []
    for sprite_id in sprite_ids:
        obj = resource_objects[sprite_id]
        assert obj.type.name == 'Sprite'
        sprite = obj.read()
        pixels = sprite.image.convert('RGBA')
        opaque_colors = {rgb[:3] for rgb in pixels.getdata() if rgb[3]}
        sprites.append({
            'pathId': sprite_id,
            'name': sprite.m_Name,
            'rawSha256': hashlib.sha256(obj.get_raw_data()).hexdigest(),
            'dimensions': list(pixels.size),
            'nontransparentRgbColors': [list(c) for c in sorted(opaque_colors)],
            'onlyWhiteWhereVisible': opaque_colors == {(255, 255, 255)},
        })
    result = {
        'kind': 'bounded-newspaper-decoration-inspection-not-full-secret-message-clearance',
        'topology': {'path': str(topology_path.relative_to(ROOT)), 'sha256': sha(topology_path)},
        'assetSha256': sha(DATA / topology['asset']),
        'resourcesSha256': sha(DATA / 'resources.assets'),
        'images': images,
        'sprites': sprites,
        'allImagesUseDefaultMaterial': True,
        'allColumnSpritesContainNoText': all(s['onlyWhiteWhereVisible'] for s in sprites),
        'scope': 'Only the nine serialized ColumnVariations subtrees; no other newspaper or game surfaces inferred.',
    }
    args.output.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps({'images': len(images), 'sprites': sprites, 'allColumnSpritesContainNoText': result['allColumnSpritesContainNoText']}))


if __name__ == '__main__':
    main()
