# Raw log cleanup — October 24, 2026

Owner scope: remove raw logs, retain final reports and everything needed for rebuilding; preserve sources, accepted final translations and final installers.

Selection is based on contents and location. Worker event streams must be native JSON events under multilingual attempts or the independently checked Ukrainian reconciliation lane. Each stream's event-type counts, malformed-line count, source hash and native completed-turn usage objects remain in `worker-event-summary.json`. These copied per-turn counters are provenance, not a newly aggregated or complete model-usage total. Existing final usage/publication receipts remain untouched.

Raw engine console traces, controller traces, worker stderr, empty/debug launcher logs and ordinary diagnostic output outside final check/publication evidence are disposable. Conversely, a `.log` suffix does not make a final result disposable: structured JSON receipts, explicit PASS/FAIL results and all final check/publication logs remain. Their paths and preservation reasons are in `preserved-log-reports.json`.

The compressed `plan.json.gz` records exact selected hashes and file identities, plus every retained project file outside Git and this new evidence directory. Compression avoids replacing deleted logs with a large repeated inventory. The execution verifies retained files, selected contents, symlink-free paths and current file users before deletion. It removes individual raw log files and verifies every retained file again afterward. No directory is deleted wholesale. Packaging code is checked for exact selected input dependencies. Fresh compilation and gameplay tests are not repeated because application code, source inputs and released payloads remain byte-identical.

The first planning guard rejected the Ukrainian reconciliation stream because it was outside the usual attempts lane. After reading its actual thread-started event and verifying its location, the corrected plan explicitly includes that worker lane. A second guard found an empty event stream. A complete scan then identified exactly five zero-byte streams; every nonempty stream has the native thread/turn/item protocol. Neither planning failure deleted anything. Both guard versions and failure records remain here; no failed apply was repeated.

Older cleanup inventories and runtime evidence remain historical reports. References to deliberately removed raw logs record their prior identities; those logs are no longer available to resume or reanalyse old worker/game runs. Final editorial reports, source inventories, fonts, license files, build recipes, payloads, build receipts and installers remain available. This cleanup does not remove external Codex session history or touch production services.

Reusable regression: native runtime PASS results and structured process-cleanup receipts may have `.log` filenames. Preserve them as reports; discard raw `events.jsonl`/stderr/engine output only after content and dependency checks. A reconciliation worker can use the same verified native event protocol outside the normal attempts lane.

These are one-time execution snapshots, not a reusable instruction to run against a later checkout.

Execution completed: 863 raw log files removed (356,160,740 logical bytes). All 48,492 retained files passed before/after verification, including 433 preserved report/receipt logs. The measured project reduction during deletion was 341.297 MiB. No application source, accepted final translation, font/license input, released payload or final installer changed.
