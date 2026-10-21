#!/usr/bin/env python3
"""Exercise legacy header preservation with source roundtrip and known bad control."""
import hashlib
import json
import sys
import tempfile
from pathlib import Path
import UnityPy
import unity_legacy_metadata as legacy

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path('/Applications/This Is the Police.app/Contents/Resources/Data/resources.assets')
BAD = ROOT/'localization/candidates/ru-unhooked-1b31ca900e66-01/Police RU Probe.app/Contents/Resources/Data/resources.assets'
FIXED = ROOT/'localization/candidates/ru-metadata-fixed-1b31ca900e66-01/Police RU Probe.app/Contents/Resources/Data/resources.assets'

def load(path):
    return {o.path_id:o for o in UnityPy.load(str(path)).objects}

def identities(source, candidate):
    assert set(source) <= set(candidate), 'Missing source objects'
    return [pid for pid,obj in source.items()
            if legacy.entry(obj)['scriptTypeIndex'] != legacy.entry(candidate[pid])['scriptTypeIndex']]

def main():
    source = load(SOURCE)
    assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == '79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c'
    with tempfile.TemporaryDirectory(prefix='police-legacy-roundtrip-') as tmp:
        output=Path(tmp)/'resources.assets'
        output.write_bytes(next(iter(source.values())).assets_file.save())
        roundtrip=load(output)
        assert not identities(source,roundtrip), 'Roundtrip changed script identity'
        assert set(source)==set(roundtrip)
        assert all(o.get_raw_data()==roundtrip[pid].get_raw_data() for pid,o in source.items())
    bad=load(BAD); mismatches=identities(source,bad)
    assert 52538 in mismatches
    assert legacy.entry(source[52538])['scriptTypeIndex']==66
    assert legacy.entry(bad[52538])['scriptTypeIndex']==242
    fixed=load(FIXED)
    assert not identities(source,fixed), 'Repaired candidate retains corrupt script identity'
    assert set(bad)==set(fixed)
    assert all(o.get_raw_data()==fixed[pid].get_raw_data() for pid,o in bad.items())
    result={'status':'pass','boundary':'Per-object script identity, not shared layout metadata',
            'sourceObjects':len(source),'noOpRoundtripAllPayloadsExact':True,
            'noOpRoundtripAllScriptIndicesExact':True,'negativeControlMismatchCount':len(mismatches),
            'negativeControlSiren':{'pathId':52538,'expected':66,'observed':242},
            'repairedAllOriginalScriptIndicesExact':True,'repairedAllObjectPayloadsExact':True,
            'runtimeAcceptance':'separate native-game test required',
            'recipeSha256':hashlib.sha256(Path(__file__).read_bytes()).hexdigest()}
    (ROOT/'localization/checks/ru-legacy-metadata-regression-01.json').write_text(json.dumps(result,indent=2)+'\n')
    print(json.dumps(result))

if __name__=='__main__':main()
