# Project artifact cleanup — October 24, 2026

Owner-authorized scope: remove temporary builds and test game copies while retaining source, translations and final installers.

The initial plan records descendant identity/size/mtime inventories, retained source/metadata hashes, all protected file stats and every final installer file SHA-256. Before deletion, live file access and every selected descendant were rechecked. The first pass removed 166 roots before encountering root-owned Windows fixture directories. A noninteractive sudo attempt required a password; a read-only Parallels command confirmed the VM was stopped. No VM lifecycle change was performed. The resume plan reconciled the partial state, preserved the two blocked directories, made only task-owned selected fixture directories writable and completed the other deletions.

The project went from 653,118,048 KiB to 16,986,860 KiB according to du, a reduction of 606.66 GiB. APFS shared blocks or snapshots may make physical free-space changes differ. All 58,165 protected files retained their identity, size and mtime at cleanup verification; all 277 final installer files retained their SHA-256. Retained source/metadata backups contain 1,266 files (54,691,396 bytes), checked byte-for-byte and scanned for credential patterns before committing. The checkpoint update below is separate cleanup bookkeeping after that preservation check.

Retained final installer directories:

- dist/1.0.2/windows
- dist/1.0.1/macos-single-language

Translation exports in dist, canonical/source translations, multilingual work journals, fonts, source assets, screenshots, review/check evidence, Git history and the localization Python environment were retained. Generated game copies and intermediate builds were removed; retained metadata backups are evidence, not runnable test copies.

Remaining administrator-owned fixtures (139,468 KiB combined):

- .tooling/windows-probe/source
- .tooling/windows-probe/source-v2

Their deletion requires the owner's macOS administrator authentication, or a separately authorized running-VM route. This cleanup is partial only for those two directories. No credentials were requested or recorded.

For a future cleanup, inspect descendant ownership and write permissions during planning, before deleting any root. Keep exact root-owned exceptions explicit. Never restart a VM, broaden chmod/chown, relocate protected files, or retry an interrupted deletion without reconciling completed and partial paths against its inventory.

The execution snapshots preserve the scripts used for this exact run; they are historical evidence, not a general cleanup command. plan.json, resume-plan.json and result.json own the detailed accounting.
