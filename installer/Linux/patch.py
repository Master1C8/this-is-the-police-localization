"""Read the released VN Revival copy/literal patch format."""

import hashlib
import shutil
import struct
from pathlib import Path
from zipfile import ZipFile

BUFFER_SIZE = 1024 * 1024
CONTROL = struct.Struct("<Bqq")


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(BUFFER_SIZE), b""):
            digest.update(block)
    return digest.hexdigest()


def verify(path, digest, size=None):
    if (size is not None and path.stat().st_size != size) or sha256(path) != digest:
        raise ValueError(f"Checksum or size mismatch: {path}")


def apply_patch(original, patch, destination, output_size):
    with ZipFile(patch) as archive:
        if sorted(archive.namelist()) != ["control", "literal"]:
            raise ValueError(f"Invalid patch archive: {patch}")
        with (archive.open("control") as controls,
              archive.open("literal") as literals,
              original.open("rb") as source,
              destination.open("xb") as output):
            original_size = original.stat().st_size
            written = 0
            while entry := controls.read(CONTROL.size):
                if len(entry) != CONTROL.size:
                    raise ValueError("Incomplete patch instruction")
                kind, offset, amount = CONTROL.unpack(entry)
                written += amount
                if min(offset, amount) < 0 or kind not in (0, 1) or written > output_size:
                    raise ValueError("Invalid patch instruction")
                if kind == 0:
                    if offset + amount > original_size:
                        raise ValueError("Patch reads past the original")
                    source.seek(offset)
                input_file = literals if kind else source
                while amount:
                    block = input_file.read(min(amount, BUFFER_SIZE))
                    if not block:
                        raise ValueError("Truncated patch input")
                    output.write(block)
                    amount -= len(block)
            if written != output_size or literals.read(1):
                raise ValueError("Patch length differs from the manifest")


def member(root, name):
    relative = Path(name)
    if relative.is_absolute() or not relative.parts or ".." in relative.parts:
        raise ValueError(f"Unsafe relative path: {name}")
    path = root
    for part in relative.parts:
        path = path / part
        if path.is_symlink():
            raise ValueError(f"Unexpected symbolic link: {path}")
    return path


def materialize(root, entry, original, destination, scratch):
    """Restore one manifest member against the verified platform original."""
    blob = member(root, entry["payload"])
    size = entry["outputBytes"]
    if entry["operation"] == "new-file":
        if entry.get("compressed"):
            verify(blob, entry["payloadSha256"])
            with ZipFile(blob) as archive:
                if archive.namelist() != ["file"] or archive.getinfo("file").file_size != size:
                    raise ValueError("Invalid compressed helper")
                with archive.open("file") as incoming, destination.open("xb") as output:
                    shutil.copyfileobj(incoming, output)
        else:
            verify(blob, entry["outputSha256"], size)
            with blob.open("rb") as incoming, destination.open("xb") as output:
                shutil.copyfileobj(incoming, output)
    elif entry["operation"] == "patch":
        verify(original, entry["sourceSha256"])
        verify(blob, entry["patchSha256"])
        if base := entry.get("base"):
            restored = scratch / (base["outputSha256"] + ".base")
            if not restored.exists():
                materialize(root, base, original, restored, scratch)
            else:
                verify(restored, base["outputSha256"], base["outputBytes"])
            original = restored
        apply_patch(original, blob, destination, size)
    else:
        raise ValueError(f"Unknown patch operation: {entry['operation']}")
    verify(destination, entry["outputSha256"], size)
