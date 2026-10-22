#!/usr/bin/env python3
"""Copy only reviewed, hash-bound native frames into an immutable local bundle."""
import argparse
import datetime
import hashlib
import html
import json
import os
from pathlib import Path
import shutil
import tempfile

ROOT = Path(__file__).resolve().parents[2]

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--evidence', type=Path, action='append', required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--readiness', type=Path, help='Optional frozen progress table including unfinished drafts')
    args = parser.parse_args()
    output = args.output.absolute()
    output.relative_to(ROOT / 'localization/screenshots')
    if output.exists():
        raise ValueError('Bundle output already exists')
    plans = []
    locales = set()
    readiness = json.loads(args.readiness.read_text()) if args.readiness else None
    # Validate every input before creating any deliverable.
    for path in args.evidence:
        path = path.absolute()
        path.relative_to(ROOT / 'localization/screenshots')
        data = json.loads(path.read_text())
        locale = data['publishingLocale']
        if locale in locales or data['result'] != 'pass' or data['visualReview']['status'] != 'pass':
            raise ValueError('Duplicate locale or unreviewed evidence: ' + str(path))
        if not data['cleanupPassed'] or not data['cleanup']['allOwnerProfilesExact']:
            raise ValueError('Cleanup not verified')
        screens = data['screens']
        if len(screens) != 7 or sorted(s['order'] for s in screens) != list(range(1, 8)):
            raise ValueError('Seven ordered frames required')
        for screen in screens:
            name = screen['file']
            source = path.parent.parent / 'upload' / name
            if Path(name).name != name or not name.startswith(locale + '-') or not name.endswith('.png'):
                raise ValueError('Unexpected filename')
            if screen['visualReview'] != 'pass' or (screen['width'], screen['height']) != (1440, 900):
                raise ValueError('Frame not accepted at native resolution')
            if sha(source) != screen['sha256']:
                raise ValueError('Frame changed since review')
        plans.append((path, data))
        locales.add(locale)
    staging = Path(tempfile.mkdtemp(prefix='.' + output.name + '-', dir=output.parent))
    try:
        manifest = {'createdAt': datetime.datetime.now(datetime.timezone.utc).isoformat(),
                    'method': 'Byte-exact copies of visually accepted native 1440x900 PNGs. No image transforms or site upload.',
                    'locales': {}}
        for path, data in plans:
            target = staging / data['publishingLocale']
            (target / 'upload').mkdir(parents=True)
            shutil.copyfile(path, target / 'evidence.json')
            (target / 'review').mkdir()
            review_hashes = {}
            for source in sorted(path.parent.iterdir()):
                if not source.is_file() or source.is_symlink() or source.suffix not in ['.txt', '.log', '.tsv', '.json']:
                    raise ValueError('Unexpected review artifact: ' + str(source))
                destination = target / 'review' / source.name
                shutil.copyfile(source, destination)
                digest = sha(source)
                if sha(destination) != digest:
                    raise ValueError('Review copy hash differs')
                review_hashes[source.name] = digest
            for screen in data['screens']:
                destination = target / 'upload' / screen['file']
                shutil.copyfile(path.parent.parent / 'upload' / screen['file'], destination)
                if sha(destination) != screen['sha256']:
                    raise ValueError('Copied frame hash differs')
            manifest['locales'][data['publishingLocale']] = {
                'sourceEvidence': str(path.relative_to(ROOT)), 'evidenceSha256': sha(path),
                'candidateSha256': data['candidateSha256'],
                'reviewFiles': review_hashes,
                'frames': {s['file']: s['sha256'] for s in data['screens']}}
        (staging / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n')
        page = ['<!doctype html><meta charset="utf-8"><title>Localization screenshots</title>',
                '<style>body{font:16px system-ui;max-width:1500px;margin:30px auto;background:#181b20;color:#eee}a{color:#9bc6ff}table{border-collapse:collapse;width:100%}td,th{padding:12px;border-bottom:1px solid #454b55;text-align:left}img{width:150px;height:auto;vertical-align:middle}h1{font-size:26px}</style>',
                '<h1>Localization screenshots</h1><p>Seven reviewed native 1440 × 900 PNGs per locale. Click a frame for its original file. Draft translations; visual acceptance does not replace editorial review.</p>',
                '<table><tr><th>Locale</th><th>Draft</th><th>Screens</th><th>Progress</th><th>Frames 01–07</th></tr>']
        for locale, entry in manifest['locales'].items():
            frames = ' '.join('<a href="'+html.escape(locale+'/upload/'+name,quote=True)+'"><img loading="lazy" alt="'+html.escape(name,quote=True)+'" src="'+html.escape(locale+'/upload/'+name,quote=True)+'"></a>' for name in entry['frames'])
            page.append('<tr><td>'+html.escape(locale)+'</td><td>100%</td><td>7/7</td><td>100%</td><td>'+frames+'</td></tr>')
        if readiness:
            for row in readiness['locales']:
                if row['locale'] in manifest['locales']:
                    if row['candidateSha256'] != manifest['locales'][row['locale']]['candidateSha256']:
                        raise ValueError('Progress table refers to another accepted draft')
                    continue
                page.append('<tr><td>'+html.escape(row['locale'])+'</td><td>'+str(row['translationPercent'])+'%</td><td>0/7</td><td>0%</td><td>Awaiting completed draft and native review</td></tr>')
            shutil.copyfile(args.readiness, staging / 'readiness.json')
            manifest['readinessSha256'] = sha(args.readiness)
            (staging / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n')
        page.append('</table>')
        (staging / 'index.html').write_text('\n'.join(page)+'\n')
        os.rename(staging, output)
    except BaseException:
        shutil.rmtree(staging)
        raise
    print(json.dumps({'bundle': str(output), 'locales': len(plans), 'frames': len(plans) * 7}))

if __name__ == '__main__':
    main()
