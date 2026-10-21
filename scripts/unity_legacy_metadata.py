"""Preserve Unity 11–16 per-object script indices when UnityPy writes assets.

UnityPy 1.25 shares SerializedType between objects and overwrites its script
index while reading each object header. Different scripts may share one layout
type: writing the last index for every object changes their runtime identity.
Keep a private SerializedType copy for each legacy ObjectReader instead.
"""
import copy
import struct
from UnityPy.files.ObjectReader import ObjectReader

_entries = {}
_original = ObjectReader.from_reader.__func__

def _preserve(cls, assets_file, reader):
    obj = _original(cls, assets_file, reader)
    version = assets_file.header.version
    if 11 <= version < 17:
        end = reader.Position
        offset = end - (3 if version in (15, 16) else 2)
        reader.Position = offset
        index = reader.read_short()
        reader.Position = end
        if obj.serialized_type is None:
            raise ValueError('Legacy object has no serialized type')
        obj.serialized_type = copy.copy(obj.serialized_type)
        obj.serialized_type.script_type_index = index
        _entries[id(obj)] = {'offset': offset, 'scriptTypeIndex': index,
                             'endian': reader.endian}
    return obj

def entry(obj):
    """Return the actual header value, not the shared layout's final value."""
    return dict(_entries[id(obj)])

def verify_script_identities(source_objects, output_objects):
    """Reject changed script identity, including appended localizer components."""
    source = {o.path_id:o for o in source_objects}
    output = {o.path_id:o for o in output_objects}
    if not set(source) <= set(output):
        raise ValueError('Missing original objects')
    pointers = {}
    for obj in source.values():
        if obj.type.name == 'MonoBehaviour':
            pointer = struct.unpack_from(entry(obj)['endian']+'iq', obj.get_raw_data(), 16)
            pointers.setdefault(pointer,set()).add(entry(obj)['scriptTypeIndex'])
    for pid,obj in output.items():
        actual = entry(obj)['scriptTypeIndex']
        if pid in source:
            original = source[pid]
            if obj.class_id != original.class_id or obj.type_id != original.type_id:
                raise ValueError('Changed object class/layout: '+str(pid))
            expected = entry(original)['scriptTypeIndex']
        else:
            if obj.type.name != 'MonoBehaviour':
                raise ValueError('Unexpected appended object: '+str(pid))
            pointer = struct.unpack_from(entry(obj)['endian']+'iq', obj.get_raw_data(), 16)
            matches = pointers.get(pointer,set())
            if len(matches) != 1:
                raise ValueError('Unresolved appended script identity: '+str(pid))
            expected = next(iter(matches))
        if actual != expected:
            raise ValueError('Script identity mismatch: '+str(pid)+' expected='+str(expected)+' actual='+str(actual))
    return {'originalObjects':len(source),'appendedObjects':len(output)-len(source),
            'allPerObjectScriptIdentitiesExact':True}

ObjectReader.from_reader = classmethod(_preserve)
