#!/usr/bin/env python3
"""Package the verified GOG Linux payload and two native launchers."""

import argparse
import json
import shutil
import subprocess
import sys
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "installer/Linux"
sys.path.insert(0, str(SOURCE))
from patch import member, verify

CATALOG_SHA256 = "2fa6b819e0f105ac7d23a4a8d9482e1d37e35ebc1ecb6a407021e21aa34fff15"


def git(*args):
    return subprocess.check_output(["git", "-C", str(ROOT), *args], text=True).strip()


def check_launcher(path, machine):
    with path.open("rb") as stream:
        header = stream.read(20)
    if (header[:6] != b"\x7fELF\x02\x01" or
            int.from_bytes(header[16:18], "little") != 2 or
            int.from_bytes(header[18:20], "little") != machine):
        raise ValueError(f"Wrong launcher format or architecture: {path}")


def put(archive, name, source, executable=False):
    info = ZipInfo(name)
    info.compress_type = ZIP_DEFLATED
    info.create_system = 3
    info.external_attr = (0o100755 if executable else 0o100644) << 16
    with source.open("rb") as incoming, archive.open(info, "w") as outgoing:
        shutil.copyfileobj(incoming, outgoing)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for option in ("payload", "x86-64", "arm64", "output"):
        parser.add_argument("--" + option, required=True, type=Path)
    args = parser.parse_args()
    if git("status", "--porcelain"):
        parser.error("Build from a clean, committed source checkout")
    catalog_path = args.payload / "catalog.json"
    verify(catalog_path, CATALOG_SHA256)
    catalog = json.loads(catalog_path.read_text())
    files = sorted(catalog["files"])
    if len(catalog["languages"]) != 24 or {
        path.relative_to(args.payload).as_posix()
        for path in args.payload.rglob("*") if path.is_file()
    } != {"catalog.json", *files}:
        parser.error("Unexpected Linux payload inventory")
    for name in files:
        verify(member(args.payload, name), catalog["files"][name])
    check_launcher(args.x86_64, 62)
    check_launcher(args.arm64, 183)
    origin = git("remote", "get-url", "origin")
    provenance = {
        "schemaVersion": 1, "gameSlug": "this-is-the-police", "platform": "linux",
        "version": "1.1.3", "repositoryUrl": origin.removesuffix(".git"),
        "sourceCommit": git("rev-parse", "HEAD"), "sourceTreeClean": True,
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(args.output, "x") as archive:
        put(archive, "INSTALL.txt", SOURCE / "INSTALL.txt")
        put(archive, "This Is The Police Languages (x86-64)", args.x86_64, True)
        put(archive, "This Is The Police Languages (ARM64)", args.arm64, True)
        for name in ("install.py", "gui.py", "patch.py", "gog-1.1.3.0.json"):
            put(archive, "VN Revival/" + name, SOURCE / name)
        archive.writestr("VN Revival/catalog.sha256", CATALOG_SHA256 + "\n")
        for name in ["catalog.json", *files]:
            put(archive, "VN Revival/ModPayload/" + name, member(args.payload, name))
        archive.writestr("vnrevival-release.json", json.dumps(provenance, indent=2) + "\n")
    with ZipFile(args.output) as archive:
        if archive.testzip() is not None or json.loads(archive.read("vnrevival-release.json")) != provenance:
            raise ValueError("ZIP verification failed")
    if args.output.stat().st_size > 100_000_000:
        raise ValueError("ZIP exceeds the 100 MB limit")


if __name__ == "__main__":
    main()
