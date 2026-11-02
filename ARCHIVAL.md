# Source-only archival

Keep the 24 final authored translation files and glossaries, source text/role inventory, editable vendor fonts/licenses, current code and build tools. `ARCHIVAL-EVIDENCE.json` pins every final source file to its released candidate SHA-256 and indexes historical audit evidence from Git `36a60a30fa5e32d719d6e6df30057fd4d47801ee`. Canonical code is in the root installer/scripts trees; historical job snapshots and generated font/runtime variants are not separate source checkouts.

## Restore and build

```sh
python3 -B scripts/restore-release-payloads.py
python3 -B scripts/build-ru-installer.py --version 1.1.3 --build-number 113 --payload localization/candidates/direction-repair-macos-20261024-01/ModPayload --build .tooling/rebuild/macos --output 'dist/rebuild/macos/This Is the Police Languages.app'
python3 -B scripts/build-windows-installer.py --version 1.1.3 --payload localization/candidates/direction-repair-windows-20261024-01/ModPayload --build .tooling/rebuild/windows --output 'dist/rebuild/windows/This Is the Police Languages'
```

Use new output/build paths. Requires macOS Swift/Command Line Tools, Python 3.9+, MinGW-w64 and the image/resource tools declared by the Windows recipe. Both normal builds passed on 2026-11-03 (`police-macos-build`, `police-windows-build`). Authenticated restoration and complete catalog verification reproduced all 287 input files; all 24 authored source hashes match the released manifests. Frozen inputs and accepted 1.1.3 installers remain in the checksummed private draft described in `RECOVERY-STORAGE.md`.

Current scripts and authored data support later changes; regenerating changed Unity patches additionally requires the matching original game and the owning font/patch workflow. Historical audit/attempt data can be read with `git show REV:path` or restored at exact prerequisite paths from the indexed revision. They are not authority to resume historical model/game jobs. Original games, saves and credentials are not redistributed by this archive.

After verification remove restored ModPayloads, generated candidate/extraction data, `.tooling/`, `dist/`, caches and historical review intermediates again. Preserve authored source, editable fonts/assets, compact acceptance indexes and normal Git metadata. No publication, deployment or new game launch is part of this archive.

## Remaining privileged cleanup

All verified writable generated outputs were removed after the current source-only
restore and macOS/Windows rebuilds. Two obsolete root-owned QA trees remain:
`localization/checks/windows-installer-20261023/native-runtime` and
`localization/checks/in-place-installer-20261024/windows-real` (32 files,
32,227 logical bytes). No ordinary user write access and no noninteractive sudo
permission were available. Final archival remains pending their narrow removal;
they were not relocated. The audit supplies a fingerprinted administrator cleanup
helper in ProjectStorageAudit. Original saves/game data are not selected.

Historical screenshot reviews and old delivery metadata remain in Git
`b03f10a4adb97b9f99fef8432677ad82c6a5eea6`; current compact acceptance/index pins
remain here and original evidence stays recoverable from the existing draft.

Canonical additional-locale glossary translations, decisions, explicit corrections
and compact review summaries under `source/locales/` are now retained in Git.
Old glossary worker queues and raw excluded artwork/font extraction are not
editable translation inputs. Recreate vanilla extraction when needed with
`scripts/prepare-localization-assets.py` against the matching original game;
the retained installation/output manifests pin its inputs. Current source text,
final authored translations and editable vendor fonts remain in this checkout.
