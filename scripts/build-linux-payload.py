#!/usr/bin/env python3
"""Port all released VN Revival locales to the pinned GOG Linux 1.1.3.0 build."""

import argparse
import importlib.util
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "installer/Linux"))
from patch import materialize, member, sha256, verify

WINDOWS_CATALOG = "d5eac15cccdeaecede0499fe6055abbdd8dcae118b959fec67541472d0eb17a9"
LINUX_PINS = ROOT / "installer/Linux/gog-1.1.3.0.json"


def json_write(path, value):
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def windows_builder():
    spec = importlib.util.spec_from_file_location("windows_builder", ROOT / "scripts/build-windows-payload.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def build(args, payload, scratch, pins):
    source_catalog = args.windows_payload / "catalog.json"
    verify(source_catalog, WINDOWS_CATALOG)
    catalog = json.loads(source_catalog.read_text())
    for name, digest in catalog["files"].items():
        verify(member(args.windows_payload, name), digest)
    for name, digest in pins.items():
        verify(member(args.linux_game, name), digest)
    builder = windows_builder()
    for name in ("blobs", "manifests"):
        (payload / name).mkdir(parents=True)
    shutil.copytree(args.windows_payload / "LICENSES", payload / "LICENSES")
    cache = {}
    base_resource = None
    for number, language in enumerate(catalog["languages"], 1):
        manifest = json.loads(member(args.windows_payload, language["manifest"]).read_text())
        locale = language["siteLocale"]
        if manifest["siteLocale"] != locale:
            raise ValueError(f"Conflicting locale: {locale}")
        entries = []
        with tempfile.TemporaryDirectory(prefix=locale+"-", dir=scratch) as lane:
            work = Path(lane)
            for entry in manifest["entries"]:
                name = entry["path"]
                donor = member(args.windows_originals, name)
                original = member(args.linux_game, name)
                key = (name, entry["outputSha256"])
                if entry["operation"] == "new-file":
                    blob = member(args.windows_payload, entry["payload"])
                    destination = member(payload, entry["payload"])
                    if not destination.exists():
                        shutil.copyfile(blob, destination)
                    result = entry
                elif key in cache:
                    result = cache[key]
                else:
                    filename = Path(name).name
                    restored = work / ("windows-" + filename)
                    native = work / filename
                    materialize(args.windows_payload, entry, donor, restored, scratch)
                    is_asset = native.suffix != ".dll"
                    if is_asset:
                        builder.asset.adapt(donor, restored, original, native)
                    else:
                        subprocess.run(["dotnet", str(args.adapter), str(donor), str(restored),
                                        str(original), str(native), pins[name], "--linux"], check=True)
                    digest = sha256(native)
                    blob = payload / "blobs" / (digest + ".zip")
                    if filename == "resources.assets" and base_resource:
                        base_path, base_entry = base_resource
                        result = builder.patch(base_path, native, blob, True, True)
                        result.update(base=base_entry, sourceSha256=pins[name])
                    else:
                        result = builder.patch(original, native, blob, serialized=is_asset)
                    result["path"] = name
                    cache[key] = result
                    if filename == "resources.assets" and base_resource is None:
                        base_path = scratch / filename
                        native.replace(base_path)
                        base_resource = (base_path, dict(result))
                entries.append(result)
        manifest.update(entries=entries, version="GOG Linux 1.1.3.0",
                        sourceAppIdentity={"executableSha256": pins["Police.x86_64"],
                                           "globalGameManagersSha256": pins["Police_Data/globalgamemanagers"]})
        json_write(payload / language["manifest"], manifest)
        print(f"{number}/{len(catalog['languages'])} {locale}: Linux patches verified", flush=True)
    catalog["files"] = {f.relative_to(payload).as_posix(): sha256(f)
                        for f in sorted(payload.rglob("*")) if f.is_file()}
    json_write(payload / "catalog.json", catalog)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for flag in ("windows-payload", "windows-originals", "linux-game", "adapter", "output"):
        parser.add_argument("--" + flag, required=True, type=Path)
    args = parser.parse_args()
    if args.output.exists():
        parser.error("The output path already exists")
    pins = json.loads(LINUX_PINS.read_text())
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="police-linux-", dir=args.output.parent) as temporary:
        work = Path(temporary)
        distribution = work / "distribution"
        build(args, distribution / "ModPayload", work, pins)
        for path in (ROOT / "installer/Linux").glob("*.py"):
            shutil.copyfile(path, distribution / path.name)
        for name in ("build-app.sh", "launcher.c"):
            shutil.copyfile(ROOT / "installer/Linux" / name, distribution / name)
        shutil.copyfile(LINUX_PINS, distribution / LINUX_PINS.name)
        catalog = distribution / "ModPayload/catalog.json"
        (distribution / "catalog.sha256").write_text(sha256(catalog) + "\n")
        distribution.rename(args.output)
        print(f"Payload catalog SHA-256: {sha256(args.output / 'ModPayload/catalog.json')}")


if __name__ == "__main__":
    main()
