#!/usr/bin/env python3
"""Install a released language into GOG This Is the Police for Linux."""

import argparse
import ctypes
import fcntl
import json
import os
import platform
import shutil
import stat
import tempfile
from pathlib import Path

from patch import materialize, member, sha256, verify

HERE = Path(__file__).resolve().parent
DATA_NAME = "Police_Data"
META = ".vnrevival-police-linux"
LOCK = ".vnrevival-police-linux.lock"
HELPER = "Managed/VnrFontRuntime.dll"


def exchange(first, second):
    """Publish an entire Data directory with one Linux filesystem operation."""
    libc = ctypes.CDLL(None, use_errno=True)
    swap = libc.renameat2
    swap.argtypes = (ctypes.c_int, ctypes.c_char_p, ctypes.c_int, ctypes.c_char_p, ctypes.c_uint)
    swap.restype = ctypes.c_int
    if swap(-100, os.fsencode(first), -100, os.fsencode(second), 2):
        code = ctypes.get_errno()
        raise OSError(code, os.strerror(code), str(first))


def check_not_running(game):
    for process in Path("/proc").iterdir():
        if not process.name.isdecimal():
            continue
        try:
            if (process / "cwd").resolve(strict=True) != game:
                continue
            command = (process / "cmdline").read_bytes().split(b"\0")
        except (FileNotFoundError, ProcessLookupError, PermissionError):
            continue
        if any(os.path.basename(arg) == b"Police.x86_64" for arg in command):
            raise ValueError("Close This Is the Police before changing its language")


def read_catalog(package):
    catalog_path = package / "catalog.json"
    verify(catalog_path, (package.parent / "catalog.sha256").read_text().strip())
    catalog = json.loads(catalog_path.read_text())
    languages = catalog["languages"]
    if catalog["schemaVersion"] != 1 or len({item["siteLocale"] for item in languages}) != 24:
        raise ValueError("Invalid language catalog")
    return catalog


def select_manifest(package, locale):
    catalog = read_catalog(package)
    languages = catalog["languages"]
    if not locale:
        for language in languages:
            print(f"{language['siteLocale']:>5}  {language['displayName']}")
        return
    selected = [item for item in languages if item["siteLocale"] == locale]
    if len(selected) != 1:
        raise ValueError(f"Unknown language: {locale}")
    for name, digest in catalog["files"].items():
        verify(member(package, name), digest)
    manifest_path = member(package, selected[0]["manifest"])
    manifest = json.loads(manifest_path.read_text())
    if manifest["siteLocale"] != locale or manifest["version"] != "GOG Linux 1.1.3.0":
        raise ValueError("Language manifest does not match the selection")
    return manifest


def inspect_game(game, pins):
    for name in ("Police.x86_64", f"{DATA_NAME}/globalgamemanagers"):
        verify(member(game, name), pins[name])
    data = member(game, DATA_NAME)
    meta = member(data, META)
    originals = {name.removeprefix(DATA_NAME + "/"): digest for name, digest in pins.items()
                 if name.startswith(DATA_NAME + "/") and not name.endswith("/globalgamemanagers")}
    localized_paths = set(originals) | {HELPER}
    if meta.exists():
        state = json.loads(member(meta, "state.json").read_text())
        if state["schemaVersion"] != 1 or state["originals"] != originals or set(state["files"]) != localized_paths:
            raise ValueError("The existing backup is not owned by this installer")
        for name, digest in state["files"].items():
            verify(member(data, name), digest)
        for name, digest in originals.items():
            verify(member(meta / "originals", name), digest)
        return data, meta / "originals", originals, state
    for name, digest in originals.items():
        verify(member(data, name), digest)
    if member(data, HELPER).exists():
        raise ValueError("An existing font runtime belongs to a different mod")
    return data, data, originals, None


def stage_mod(package, manifest, stage, source, originals, scratch):
    expected = set(originals) | {HELPER}
    manifest_paths = [Path(entry["path"]) for entry in manifest["entries"]]
    if len(manifest_paths) != len(expected) or {path.as_posix() for path in manifest_paths} != {
        f"{DATA_NAME}/{name}" for name in expected
    }:
        raise ValueError("Mod paths do not match the supported build")
    metadata = member(stage, META)
    if not metadata.exists():
        for name, digest in originals.items():
            original = member(source, name)
            backup = member(metadata / "originals", name)
            backup.parent.mkdir(parents=True, exist_ok=True)
            os.link(original, backup)
            verify(backup, digest)
        shutil.copytree(package / "LICENSES", metadata / "licenses")
    outputs = {}
    for entry, path in zip(manifest["entries"], manifest_paths):
        name = path.relative_to(DATA_NAME).as_posix()
        target = member(stage, name)
        if target.exists():
            target.unlink()
        materialize(package, entry, member(source, name), target, scratch)
        if name in originals:
            target.chmod(stat.S_IMODE(member(source, name).stat().st_mode))
        outputs[name] = entry["outputSha256"]
    state_path = member(metadata, "state.json")
    if state_path.exists():
        state_path.unlink()
    with state_path.open("x") as output:
        json.dump({"schemaVersion": 1, "siteLocale": manifest["siteLocale"],
                   "runtimeLocale": manifest["runtimeLocale"], "originals": originals,
                   "files": outputs}, output, indent=2)
        output.write("\n")


def game_lock(game):
    lock = member(game, LOCK)
    return os.open(lock, os.O_CREAT | os.O_RDWR | os.O_NOFOLLOW, 0o600)


def launch_game(game, arguments):
    executable = member(game, "Police.x86_64")
    with os.fdopen(game_lock(game), "rb") as handle:
        fcntl.flock(handle, fcntl.LOCK_SH | fcntl.LOCK_NB)
        os.set_inheritable(handle.fileno(), True)
        os.chdir(game)
        if platform.machine() in ("aarch64", "arm64"):
            os.execvp("box64", ["box64", str(executable), *arguments])
        os.execv(executable, [str(executable), *arguments])


def change_game(game, pins, package, manifest):
    if not game.is_dir():
        raise ValueError(f"Game folder not found: {game}")
    with os.fdopen(game_lock(game), "rb") as handle:
        fcntl.flock(handle, fcntl.LOCK_EX | fcntl.LOCK_NB)
        check_not_running(game)
        data, source, originals, state = inspect_game(game, pins)
        if manifest:
            selected = manifest["siteLocale"]
            target_hashes = {Path(entry["path"]).relative_to(DATA_NAME).as_posix(): entry["outputSha256"]
                             for entry in manifest["entries"]}
            if state and state["siteLocale"] == selected and state["files"] == target_hashes:
                print(f"{selected} is already installed and verified")
                return
        elif state is None:
            print("Original game files are already in place")
            return
        with tempfile.TemporaryDirectory(prefix=".vnrevival-stage-", dir=game) as work:
            scratch = Path(work)
            stage = scratch / DATA_NAME
            shutil.copytree(data, stage, symlinks=True, copy_function=os.link)
            if manifest:
                stage_mod(package, manifest, stage, source, originals, scratch)
            else:
                for name in originals:
                    target = member(stage, name)
                    target.unlink()
                    os.link(member(source, name), target)
                member(stage, HELPER).unlink()
                shutil.rmtree(member(stage, META))
            check_not_running(game)
            os.link(member(game, "Police.x86_64"), scratch / "Police.x86_64")
            inspect_game(scratch, pins)
            inspect_game(game, pins)
            exchange(data, stage)
        print(f"Installed and verified: {selected}" if manifest else "Original game files restored")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game", type=Path,
                        default=Path.home() / "GOG Games/This Is The Police/game",
                        help="folder containing Police.x86_64")
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument("--locale")
    action.add_argument("--list", action="store_true")
    action.add_argument("--restore", action="store_true")
    action.add_argument("--launch", nargs=argparse.REMAINDER, metavar="GAME_ARGUMENT")
    args = parser.parse_args()
    package = HERE / "ModPayload"
    try:
        if args.launch is not None:
            launch_game(args.game.resolve(), args.launch)
            return
        if args.list:
            select_manifest(package, None)
            return
        manifest = select_manifest(package, args.locale) if args.locale else None
        pins = json.loads((HERE / "gog-1.1.3.0.json").read_text())
        change_game(args.game.resolve(), pins, package, manifest)
    except (OSError, ValueError, KeyError) as error:
        parser.exit(1, f"{error}\n")


if __name__ == "__main__":
    main()
