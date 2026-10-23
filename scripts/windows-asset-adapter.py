#!/usr/bin/env python3
"""Transfer a verified localization object delta onto native Windows Unity assets."""
import argparse,copy,hashlib,json,struct
from pathlib import Path
import UnityPy
import unity_legacy_metadata as legacy

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def adapt(original,localized,windows,output):
    assert not output.exists(),'Preserve previous output'
    environments=[UnityPy.load(str(p)) for p in [original,localized,windows]]
    a,b,w=[{o.path_id:o for o in e.objects} for e in environments]
    assert a.keys()==w.keys() and a.keys()<=b.keys(),'Object inventory mismatch'
    file=next(iter(w.values())).assets_file
    before={k:o.get_raw_data() for k,o in w.items()};expected=dict(before);changed=[];merged=[];references={};retargeted=[]
    if windows.name.startswith('level'):
        for pid,obj in a.items():
            if obj.type.name!='GameObject':continue
            old=obj.get_raw_data();native=before[pid];count=struct.unpack_from('<i',old)[0];end=4+16*count
            assert w[pid].type.name=='GameObject' and old[:4]==native[:4] and old[end:]==native[end:],(pid,'GameObject identity differs')
            for index in range(count):
                cls,fid,macpid=struct.unpack_from('<iiq',old,4+16*index)
                wcls,wfid,winpid=struct.unpack_from('<iiq',native,4+16*index)
                assert (cls,fid)==(wcls,wfid) and fid==0
                assert macpid not in references or references[macpid]==winpid
                references[macpid]=winpid

    for pid in a:
        old,new,win=a[pid].get_raw_data(),b[pid].get_raw_data(),before[pid]
        if old==new:continue
        if old!=win:
            # Scene component indices differ between platform builds. Append only
            # the localization component and retain every native Windows pointer.
            assert a[pid].type.name==b[pid].type.name==w[pid].type.name=='GameObject',(pid,'Conflicting non-GameObject')
            count=struct.unpack_from('<i',old)[0];end=4+16*count
            assert len(old)==len(win) and new[:4]==struct.pack('<i',count+1)
            assert new[4:end]==old[4:end] and new[end+16:]==old[end:]
            assert struct.unpack_from('<ii',new,end)==(114,0)
            assert struct.unpack_from('<q',new,end+8)[0] in b.keys()-a.keys()
            new=struct.pack('<i',count+1)+win[4:end]+new[end:end+16]+win[end:];merged.append(pid)
        w[pid].set_raw_data(new);expected[pid]=new;changed.append(pid)
    for pid in b.keys()-a.keys():
        obj=copy.copy(b[pid]);obj.assets_file=file;raw=b[pid].get_raw_data()
        if windows.name.startswith('level'):
            assert obj.type.name=='MonoBehaviour','Unexpected scene addition'
            name_length=struct.unpack_from('<i',raw,28)[0];offset=(32+name_length+3)&~3
            fid,text=struct.unpack_from('<iq',raw,offset);assert fid==0 and text in references
            target=references[text]
            # Both components must belong to the same original GameObject.
            assert a[text].type.name==w[target].type.name=='MonoBehaviour'
            assert a[text].get_raw_data()[:12]==w[target].get_raw_data()[:12]
            assert a[text].get_raw_data()[16:28]==w[target].get_raw_data()[16:28]
            raw=raw[:offset]+struct.pack('<iq',0,target)+raw[offset+12:]
            retargeted.append(dict(localizer=pid,macTextComponent=text,windowsTextComponent=target))
        obj.set_raw_data(raw)
        # Existing layout identities must match the native file's type table.
        assert any(t.class_id==obj.type_id for t in file.types),'Missing native layout'
        file.objects[pid]=obj;expected[pid]=raw
    output.parent.mkdir(parents=True,exist_ok=True);output.write_bytes(file.save())
    rb={o.path_id:o for o in UnityPy.load(str(output)).objects}
    assert rb.keys()==expected.keys(), 'Output object inventory differs'
    mismatches=[k for k,v in expected.items() if rb[k].get_raw_data()!=v]
    assert not mismatches, ('Object readback differs',[(k,len(expected[k]),len(rb[k].get_raw_data()),[(i,expected[k][i:i+4].hex(),rb[k].get_raw_data()[i:i+4].hex()) for i in range(0,min(len(expected[k]),len(rb[k].get_raw_data())),4) if expected[k][i:i+4]!=rb[k].get_raw_data()[i:i+4]][:5]) for k in mismatches[:5]])
    identities=legacy.verify_script_identities(w.values(),[rb[k] for k in w])
    if windows.name.startswith('level'):legacy.verify_script_identities(w.values(),rb.values())
    for pid in b.keys()-a.keys():
        assert legacy.entry(rb[pid])['scriptTypeIndex']==legacy.entry(b[pid])['scriptTypeIndex']
    receipt=dict(originalMacSha256=sha(original),localizedMacSha256=sha(localized),windowsSha256=sha(windows),outputSha256=sha(output),changedObjects=changed,mergedNativeComponents=merged,retargetedTextReferences=retargeted,addedObjects=sorted(b.keys()-a.keys()),readbackExact=True,originalWindowsIdentities=identities)
    output.with_suffix(output.suffix+'.json').write_text(json.dumps(receipt,indent=2)+'\n');return receipt
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for n in ['original','localized','windows','output']:p.add_argument('--'+n,type=Path,required=True)
    args=p.parse_args();print(json.dumps(adapt(args.original,args.localized,args.windows,args.output)))
