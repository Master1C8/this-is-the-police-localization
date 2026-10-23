# Reviewed duplicate cleanup — October 24, 2026

Owner authorization: delete the previously reviewed safe 252 MiB selection; preserve sources, final translations and installers. This execution does not expand the prior selection.

`reviewed-selection.json` is the exact read-only audit approved by the owner. `duplicate-evidence.json` preserves its byte-hash duplicate groups. The execution plan rechecks all 2,841 selected paths against current bytes and retained counterparts, validates the superseded nested payload and both current release catalogs, and inventories every other project file outside Git and this new evidence directory.

Categories: 110 duplicate generated build files, 133 files in the superseded nested payload, 2,449 duplicate partial-export files, and 149 repeated archived runtime configuration files. Authored code and font source files are excluded. Duplicate source assets and final translation files remain at their canonical retained paths. All licenses in the old nested payload are preserved by the current released payload.

The estimated reclaimable allocation is 263,995,392 bytes (251.765625 MiB). This is deliberately smaller than the sum of selected file sizes: most partial-export images are hard links to retained source assets. Removing those extra names does not release their shared inode's storage. Actual free disk space can also depend on APFS shared extents and snapshots. The before/after project `du` measurement is recorded separately.

Before deletion, the helper verifies retained-file hashes/identities, current selected file contents, exact selected subtree contents, and live file users. It deletes individual selected files, then only empty ancestor directories. After deletion it verifies every retained file and duplicate keeper again. It does not remove parent trees containing unselected files.

These are immutable one-time execution records, not a generic cleanup command to rerun against a changed checkout. Older cleanup inventories remain historical evidence; this later owner-authorized deletion supersedes their retained copies only for the exact paths recorded here. No Git history is rewritten.

No application code or final payload changes are required. The fresh macOS and Windows packaging checks from the preceding cleanup remain applicable to unchanged source and payload hashes. This operation verifies file preservation rather than repeating compilation or game runtime tests.

Reusable regression: a 365 MiB partial extraction can consist mostly of hard links to retained canonical images. Count selected links per inode and account for surviving links; never promise its apparent full directory size as freed storage. Verify the retained canonical image bytes after unlinking the duplicate names.

Execution completed: all 2,841 selected files were removed; 49,347 retained files and 2,491 retained duplicate keepers passed before/after verification. The measured project reduction during deletion was 251.76171875 MiB. No application sources, accepted final translations, released payloads or installers changed. Raw worker/debug logs were outside this selection and remain.

The owner separately authorized local Git history removal, explicitly retaining GitHub history. After committing and normally pushing the verified cleanup, the local checkout is to be shallow at the current commit, expire local reflogs and reclaim unreachable historical objects. Existing Codex tree snapshot refs are preserved rather than discarding potential uncommitted source snapshots. No branch history is force-pushed or rewritten on GitHub.
