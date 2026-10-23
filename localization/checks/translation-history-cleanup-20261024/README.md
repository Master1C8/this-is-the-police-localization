# Translation history cleanup — October 24, 2026

Owner scope: retain accepted translations for every language and installer rebuild inputs; remove superseded drafts and intermediate copies.

`final-translations.json` identifies the 24 accepted files. Every file has 10,297 unique occurrences, and its SHA-256 matches both released platform manifests. The 23 multilingual candidates also match their clean independent editorial reviews. The accepted Russian file is `localization/ru/text.ru.draft.jsonl`; its historical suffix does not make it disposable.

`cleanup.py plan` reads every selected generation, comparing all fields except the deliberately discarded historical target against the accepted final occurrence. It preserves any unknown ID, changed source field, unexpected file, or symlink. The saved plan records hashes and file identities for exact selected and retained files. `apply` checks open selected files, reconciles nested contents, verifies retained files before and after deletion, and removes only the exact planned files. These are one-time execution snapshots, not commands to rerun against an evolved checkout.

The supplementary exports check verifies the Russian archive member list, glossary bytes, full source metadata, JSONL/CSV equivalence, and obsolete draft status. It also verifies the superseded 8,235-row translated-only handoff against the complete accepted source inventory. Archive manifests remain here as compact provenance.

The supplementary payload check retains the exact released macOS and Windows catalogs, verifies every catalog-listed file, and removes only seven explicitly enumerated earlier generated payloads. It rejects unique licenses, unlisted files, symlinks, unknown operations, or a dependency in maintained source code. Catalogs and build receipts preserve the historical identities without keeping obsolete patch binaries.

Retained: all accepted translations, source inventories, glossary layers, editorial review/closure inputs, source code and build recipes, fonts and licenses, release payloads, platform metadata, usage/publication receipts, and both final installer ZIPs and unpacked packages. Editorial inputs remain because later independent reviews explicitly reuse earlier evidence. Historical coordinator logs remain evidence; removed draft generations are no longer resumable authoring checkpoints.

The byte-identical released icon is now an input under `installer/Assets/`, with provenance. Both packaging recipes read that preserved asset instead of an external `/Applications` game installation. The runtime locale configuration points to accepted final translation files rather than removed generations; the accepted final text itself is unchanged.

Rebuild verification exercises fresh installer compilation, payload validation, packaging, signatures/architectures on macOS, and archive readback on both platforms. It does not rerun gameplay tests or claim regeneration of every game patch from translation text. The older full payload-generation workflow still requires original games and reconstructed QA game copies removed in the previous cleanup; packaging the preserved released payloads requires neither those QA copies nor translation history.

Execution removed 6,229 obsolete files (10,145,883,256 bytes; 9.449 GiB): 5,296 files in 2,648 generations, six old Russian exports/handoff files, and 927 files in seven superseded payloads. The main pass verified 49,265 retained files before and after deletion; supplementary and final verification records account for the additional explicitly selected removals and maintained recipe/configuration changes.

Both fresh builds passed. The macOS package was compiled for arm64 and x86_64, ad-hoc signed, strictly verified, and archived. The Windows native shell was compiled and its ZIP read back. Each archive contains 24 validated locale payloads and stays below 100 MB. `macos-rebuild-receipt.json` and `windows-rebuild-receipt.json` bind actual artifacts, sources, catalogs and validation. Those test outputs are disposable and are not replacements for the unchanged released installers; their exact disposal inventory is `temporary-rebuild-outputs.json`.

The complete 24 accepted translation files are also retained in Git, with staged bytes checked against the released source hashes. No Git history was rewritten. Current reproducible packaging commands are in the root README.

Reusable cleanup rule: identify accepted translation files from finalization state and released content hashes, never a filename suffix or directory date. Compare actual nested source content and unique work before selecting historical snapshots; use hash-set membership for open-file checks rather than repeatedly scanning every selected path.

Regression: `text.ru.draft.jsonl` is the accepted 10,297-entry release source, while `text.ru.translated.jsonl` is an obsolete 8,235-entry subset. Keep the former, remove the latter only after source-field comparison, and verify both released installers remain byte-identical.
