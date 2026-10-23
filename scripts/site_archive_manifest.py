#!/usr/bin/env python3
"""Declare verified locale payloads without changing existing installer entries."""
import argparse
import hashlib
import json
import zipfile
from pathlib import Path, PurePosixPath


def digest(data):
    return hashlib.sha256(data).hexdigest()


def add_manifest(archive, platform):
    archive = Path(archive)
    before_sha = digest(archive.read_bytes())
    with zipfile.ZipFile(archive) as z:
        names = z.namelist()
        assert len(names) == len(set(names)), 'Duplicate archive entries'
        assert 'vnrevival-locales.json' not in names, 'Archive already has site metadata'
        catalogs = [n for n in names if n.endswith('/ModPayload/catalog.json') and not n.startswith('__MACOSX/')]
        assert len(catalogs) == 1
        catalog_name = catalogs[0]
        prefix = catalog_name[:-len('catalog.json')]
        catalog = json.loads(z.read(catalog_name))
        for name, expected in catalog['files'].items():
            assert '..' not in PurePosixPath(name).parts and not name.startswith('/')
            assert digest(z.read(prefix + name)) == expected, name
        locales = {}
        for language in catalog['languages']:
            code = language['siteLocale']
            assert code not in locales
            manifest_name = prefix + language['manifest']
            manifest = json.loads(z.read(manifest_name))
            assert manifest['siteLocale'] == code
            required = [catalog_name, manifest_name]
            for entry in manifest['entries']:
                required.append(prefix + entry['payload'])
            required = list(dict.fromkeys(required))
            assert all(name in names and z.getinfo(name).file_size > 0 for name in required)
            locales[code] = {'requiredPaths': required}
        assert len(locales) == 24
        # Include resource-fork files and attributes in the unchanged-entry proof.
        before = {i.filename: (digest(z.read(i)), i.external_attr, i.date_time) for i in z.infolist()}
    site = {'schemaVersion': 1, 'gameSlug': 'this-is-the-police', 'platform': platform, 'locales': locales}
    with zipfile.ZipFile(archive, 'a', zipfile.ZIP_DEFLATED) as z:
        z.writestr('vnrevival-locales.json', json.dumps(site, indent=2) + '\n')
    with zipfile.ZipFile(archive) as z:
        assert set(z.namelist()) == set(before) | {'vnrevival-locales.json'}
        for name, expected in before.items():
            i = z.getinfo(name)
            assert (digest(z.read(i)), i.external_attr, i.date_time) == expected, name
        assert z.testzip() is None
    return {'platform': platform, 'previousArchiveSha256': before_sha,
            'archiveSha256': digest(archive.read_bytes()), 'archiveBytes': archive.stat().st_size,
            'unchangedExistingEntries': len(before), 'locales': list(locales),
            'verification': 'All catalog files verified; every original entry content, attributes and date unchanged; exactly one root locale manifest added.'}


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('platform', choices=['windows', 'macos'])
    parser.add_argument('archive', type=Path)
    parser.add_argument('--receipt', type=Path, required=True)
    args = parser.parse_args()
    result = add_manifest(args.archive, args.platform)
    args.receipt.write_text(json.dumps(result, indent=2) + '\n')
    args.archive.with_suffix(args.archive.suffix + '.sha256').write_text(result['archiveSha256'] + '  ' + args.archive.name + '\n')
    print(json.dumps(result))
