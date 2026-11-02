# Source and output recovery

The owner selected the existing local source as canonical on 2026-11-03. Missing source dependencies were restored from GitHub without replacing existing files. Authored data, fonts, licenses, build recipes and retained review metadata stay in Git.

Original pre-cleanup revision: `752508206d71f7d5bd818ee7dba35f0dd14bd408`. Git history is preserved.

Existing installers and original screenshot evidence are stored in the unpublished draft release `storage-recovery-2026-11-03` in `Master1C8/this-is-the-police-localization`. No screenshot was recompressed or visually re-reviewed. Every screenshot archive member was verified against its original Git blob.

Screenshot archive: `Police-Original-Screenshot-Evidence.zip`

SHA-256: `732c5c03ebd5058bc8d39ca446f90b56c65efa530adcc2e945d366674f93c5ce`

From the canonical project root, restore missing originals with an authenticated account:

```sh
mkdir -p .recovery
gh release download storage-recovery-2026-11-03 --repo Master1C8/this-is-the-police-localization --pattern "Police-Original-Screenshot-Evidence.zip" --dir .recovery
echo "732c5c03ebd5058bc8d39ca446f90b56c65efa530adcc2e945d366674f93c5ce  .recovery/Police-Original-Screenshot-Evidence.zip" | shasum -a 256 -c -
unzip -n ".recovery/Police-Original-Screenshot-Evidence.zip" -d .
```

`unzip -n` preserves existing files; reconcile them separately before claiming an exact historical restore. Git clone does not automatically download draft assets. Other historical inputs remain recoverable with `git restore --source=<revision> --worktree -- <exact-path>`. The original installed game and toolchain may still be required for full patch regeneration. Storage verification does not establish a new runtime, signing, editorial or visual acceptance.

## Installer build inputs

Run `python3 -B scripts/restore-release-payloads.py` before the README packaging
commands. It restores both frozen `ModPayload` directories from the exact stored
1.1.3 installer archives. The helper verifies pinned archive/catalog/member hashes
before publishing a new input directory and validates existing directories without
overwriting them. It uses the local original archives when available and the private
GitHub draft assets otherwise. `--platform macos --download` explicitly exercises
the authenticated download path. This restores packaging inputs; generating new
game patches still needs the original game and its applicable build workflow.
Each platform is verified and published independently. If the second platform
fails, an already restored first platform remains available; no partial failing
payload directory is published.
