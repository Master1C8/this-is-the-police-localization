# This Is the Police on Linux

This build targets the GOG Linux offline installer `gog_this_is_the_police_2.16.0.19.sh`,
game version 1.1.3.0. The files in `gog-1.1.3.0.json` identify the original game.
The installer carries the 24 existing VN Revival translations from release 1.1.3.

## Graphical installer

On the installed Ubuntu system, open **This Is The Police Languages** in the
game folder. The window shows the installed language and lets you install a
different one or start the game. Installation uses the same verified backend
as the command-line interface.

To build only the graphical launcher on Ubuntu, use the installed package
directory (the folder containing `gui.py` and `ModPayload`):

```sh
sh build-app.sh "../This Is The Police Languages"
```

The build needs a C compiler. The application needs Python 3, PyGObject and
GTK 3 (Ubuntu packages `python3-gi` and `gir1.2-gtk-3.0`). Compiling or
updating the interface does not require rebuilding the language payload.

## Package the Linux ZIP

Build both launchers from `launcher.c`. Use the native Ubuntu compiler for
ARM64 and a Linux x86-64 compiler for the Intel/AMD launcher. The packaging
recipe checks both ELF architectures, the exact Linux payload catalog and every
payload file. Run it from the clean committed checkout.

```sh
python3 -B scripts/package-linux-installer.py \
  --payload /path/to/verified/ModPayload \
  --x86-64 /path/to/x86-64-launcher \
  --arm64 /path/to/arm64-launcher \
  --output dist/This-Is-The-Police-Languages-Linux-1.1.3.zip
```

## Install and launch

From the built package, run these commands as the owner of the game files.
The default path is `~/GOG Games/This Is The Police/game`. For a different
installation, pass `--game /path/to/game` before the action.

```sh
python3 -B install.py --list
python3 -B install.py --locale ru
python3 -B install.py --launch
```

Close the game before installing a different language. Use `--restore` to put back
the verified original Unity files. The installer stages a replacement
`Police_Data` directory on the game filesystem and atomically exchanges it with the
active directory. Its backups are kept inside that directory. The Linux kernel and
game filesystem must support `renameat2(RENAME_EXCHANGE)`. The launcher uses the game
directly on x86-64 Linux and requires Box64 on ARM64. It holds a shared installation
lock. Save files and game settings live outside the patched directory.

The Parallels ARM64 smoke test used Box64 v0.4.5 (commit `76a690cf6`) and Ubuntu's
`libsdl2-2.0-0`. Keep the selected Box64 on `PATH` to use it with `--launch`.

## Rebuild

Keep both GOG originals off Git. The Linux input is the directory containing
`Police.x86_64` from the offline installer. The Windows donor is the original
GOG Windows 1.1.3.0 data, either from a clean installation or from the prior
installer's verified `.vnrevival-police/originals` directory. Only the eight
paths in the Windows locale manifests are required. Have both sets available
before building. The rebuild checks the Windows files against the archived
release manifest and the Linux ones against the pinned checksums.

Recover the released donor payload with `python3 -B scripts/restore-release-payloads.py
--platform windows` from the canonical checkout. Use .NET SDK 8, Mono.Cecil
0.11.6 and Python with UnityPy 1.25.4.

```sh
dotnet build scripts/windows-runtime-adapter -p:CecilPath=/path/to/Mono.Cecil.dll
python3 -B scripts/build-linux-payload.py \
  --windows-payload localization/candidates/direction-repair-windows-20261024-01/ModPayload \
  --windows-originals /path/to/windows-originals \
  --linux-game /path/to/extracted/game \
  --adapter scripts/windows-runtime-adapter/bin/Debug/net8.0/WindowsRuntimeAdapter.dll \
  --output dist/linux
```

This recipe replays the released Windows patches against their recorded originals.
It transplants their object and method changes into the native Linux files,
preserving Linux script identities and remapping the added scene localizers
to their native text component references. Methods in the Linux assemblies
outside the translation delta are checked after serialization. Every Linux
patch is replayed against its exact Linux original and the rebuilt output is
compared byte for byte.

## Verified delivery

The December 8, 2026 build passed native Linux patch replay for all 24 locales.
The installed package occupies 78,316,104 bytes and its catalog SHA-256 is
`2fa6b819e0f105ac7d23a4a8d9482e1d37e35ebc1ecb6a407021e21aa34fff15`.
On the Ubuntu 24.04 ARM64 guest, runtime verification reached the introductory
scene with Russian subtitles. Installer checks exercised repeat installation,
Russian-to-Italian switching, restore, an unrelated helper file, an injected
exchange failure, and the running game's installation lock. The actual Russian
installation matches the same catalog outputs.
