# Reviewed build duplicate cleanup — October 24, 2026

Owner authorization: execute the previously identified 337 MiB duplicate/old build-copy selection, retaining both released payloads, everything needed for installer packaging, sources, accepted final translations and final installers. This execution does not broaden that selection.

The exact reviewed list is `reviewed-selection.json`: 1,397 generated duplicate files and 17 obsolete build translation copies. The prior read-only recipe is `original-audit.py`. Every selected path must still exist, retain its reviewed SHA-256 and have its retained keeper available. Generated duplicates require byte-identical keeper hashes and sizes. Each obsolete translation copy must contain 10,297 unique occurrences and match every non-target field of the accepted canonical translation; only obsolete historical target wording may differ.

Both released `ModPayload` trees are excluded from deletion. Before and after deletion their exact published catalog hashes and every catalog-listed file are checked. All 24 canonical translation hashes must match the corresponding locale manifest in both platform payloads. Current packaging source and documentation are checked for exact selected paths; generated duplicate run directories referenced by maintained inputs are also excluded. Canonical font sources and prepared keeper copies remain outside the selection.

`plan.json.gz` records exact selected hashes/identities, retained duplicate keepers and all other project files outside Git and this new evidence directory. This compressed final verification record avoids recreating a large plain-text inventory. The execution checks retained files, selected path ancestors, current open-file users and selected contents before deleting individual files. Every retained file and keeper is checked again afterward; unselected siblings and parent directories are left alone.

Allocated space is computed by inode and surviving hard-link count. The approved estimate is 353,595,392 bytes (337.21484375 MiB); apparent logical sizes are not substituted for reclaimable allocation. Actual project-size reduction is measured separately. APFS shared extents/snapshots can affect the change in system free disk space.

No application source or released payload is changed. Prior verified fresh Windows/macOS packaging checks therefore remain applicable to the identical source and payload hashes; compilation and gameplay are not repeated. Old QA/build directories deliberately lose obsolete duplicate working outputs and are not promised as complete historical replay environments. The current installer rebuild inputs remain intact.

Reusable regression: a working file named `candidate.jsonl` is not a canonical final translation merely because its target wording is complete. Resolve the accepted source from the final index and platform manifests, preserve it, and compare all non-target occurrence fields before deleting a superseded build copy. Conversely, current release `ModPayload` files must remain even when byte-identical copies exist inside the finished installers.

These are one-time execution snapshots; do not rerun them against a changed checkout. GitHub history and production services are not rewritten.

Execution completed: all 1,414 selected files removed, comprising 1,397 generated duplicates and 17 old build translation copies. All 39,429 retained files and 551 duplicate keepers passed before/after verification. Both exact released payloads and all 24 accepted translation/manifest bindings passed again. Measured project-size reduction during deletion: 337.21484375 MiB. Sources, final reports, fonts/licenses, packaging recipes, current payloads and final installers remain unchanged.
