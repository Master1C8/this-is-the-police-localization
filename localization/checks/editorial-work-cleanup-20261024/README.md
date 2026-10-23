# Editorial work cleanup — October 24, 2026

Owner scope: remove obsolete editorial working materials while retaining final conclusions, hashes of accepted translations and necessary related checks. Sources, final translations and installers remain protected. This does not authorize deleting the separate generated-artifact candidates from the preceding audit.

`final-review-index.json` indexes the accepted text and final review evidence for all 24 languages, including Russian's retained acceptance and semantic-coverage reports. The existing finalization state and canonical independent-review handoffs stay unchanged.

Selection is limited to the draft locale work directories and multilingual finalization locale directories. Russian review/source-analysis records, extracted game inputs, fonts, source inventories, final packages and current released payloads are outside this deletion scope. Authored code, instructions, source/glossary/policy records and accepted final translations are explicitly retained. Working JSONL files with unique or differing source inventory are also retained rather than assuming they are obsolete.

The preserved dependency graph starts at the accepted final candidates, their final independent reviews, canonical handoffs required by the builder, supporting final reports and maintained delivery inputs. It follows currently existing structured file references, hash-map keys and literal project path references recursively. A referenced source selector is inspected for literal input paths even when its source file was already protected. Therefore a final delta review retains the earlier review/input files on which its claims rely. The graph does not execute historical selector or coordinator scripts.

Unreferenced packets, intermediate review rows, abandoned construction/preflight copies and unused contextual previews are candidates for deletion. Final conclusions and required linked inputs remain. The graph's unresolved path mentions are a baseline containing historical removals and planned output paths; they are not claimed as newly introduced missing dependencies or as a count of failing checks. The older generation and raw-log cleanups had already made historical authoring runs non-resumable. This operation does not claim complete replay of those old runs.

`dependency-graph.json.gz` and `plan.json.gz` are compressed to retain verification evidence without large repeated plain-text inventories. The execution rechecks exact selected hashes/identities, selected path ancestors, current file users, and all retained project files before removing individual files. Every retained file is verified again afterward.

Before and after deletion, the helper exercises the actual editorial acceptance boundary used by `build-multilingual-payload.py`: all 23 additional languages must have the accepted candidate, a clean independent review without findings, matching handoff candidate bytes and matching closure-ID hashes. All 24 canonical translation hashes must remain exact. Application code and frozen installer payloads remain unchanged, so compilation/gameplay tests are not repeated for this cleanup.

Reusable regression: an accepted delta review may reuse previous semantic coverage. Keep its recursively referenced earlier evidence rather than deleting an entire older cycle by date or name. A selector already classified as protected source still needs its referenced input paths traversed when linked by a final review.

These are one-time execution records, not a generic cleanup command to rerun on an evolved checkout. No GitHub history or production service is rewritten.

Execution completed: 7,668 obsolete work files removed; all 40,835 retained files passed before/after hash and identity checks. All 24 accepted final translations and all 23 independent review/candidate/handoff/closure gates remained valid. Measured project reduction during deletion: 148.945312 MiB. Additional source/instruction files retained conservatively: 242. The separate 337 MiB generated-artifact audit selection was not executed.
