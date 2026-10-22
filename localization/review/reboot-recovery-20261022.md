# Localization recovery after reboot and access change

The owner authorized continuation of the existing six-lane queue. Before recovery,
the native process inventory contained no task-owned coordinator, monitor or model
request. The prior execution JSON still reported a running coordinator; it was stale.
The previous five resume attempts failed before `thread.started` with
`failed to initialize in-process app-server client: Operation not permitted`.
Their empty event files and stderr were preserved. This was workstation isolation,
not a game-text, model-session or translation defect. Do not rewrite the localization
or repeatedly launch the same blocked process to work around that environment.

After the owner enabled full access, recovery verified the immutable inputs and
every locale's committed targets before dispatch. Each of the five failed startups
was reconciled separately: its known session's cumulative counters did not change,
giving a measured zero-token delta. The native exit code and observed thread ID
remain unknown; they are not invented from the error message or expected session.
Earlier interrupted model work retains its own separate usage records.

The recovery retains all original session IDs and source/glossary decisions:

| Locale | Verified keys before recovery |
| --- | ---: |
| fa | 7,880 |
| fil | 4,343 |
| el | 2,423 |
| bg | 517 |
| sr | 1,036 |

The immutable v22 launcher resumes these exact sessions. It does not reinitialize
their instructions or glossaries. Uncommitted authored files are reconciled by
their own wording author before new work. Existing source/art adjudication and
original control/resource identities remain unchanged. Runtime/editorial acceptance
is still separate from draft continuation.

## Coordinator-owned repair release

For each repaired task, `repairCheckpoint` binds the exact session and baseline
translated-key count. The existing `repairPending` selector guard continues to
exclude fresh locales. An idle coordinator lane calls `resolve_checkpoint_repairs`
under the same mutex that owns all execution-state writes. It releases a repair
hold only after:

1. The same locale session is still running through an explicit resume launch.
2. Coverage exceeds that repair's saved baseline.
3. The normal committed-target reader verifies every batch, review and generated
   artifact hash for that checkpoint.
4. The progress manifest is unchanged across verification.

Metadata rewrites, a PID or a `thread.started` event alone do not release the hold.
A generation being written remains held and is checked after its next commit.
Only when every repair hold is cleared and no locale needs attention can a fresh
language fill the sixth lane. This avoids another coordinator handoff or cancelling
a long-running native request merely to clear a repaired flag.

The regression test uses a real temporary committed-file graph: unchanged coverage
stays held, a damaged derived artifact stays held, a wrong launch session fails at
its own guard, and the matching new valid commit releases fresh selection. Process
inventory tests separately reject existing or unidentifiable PIDs when inventory
is restricted. Fake CLI tests exercise scheduling/session argument preservation;
they do not prove native model execution. Native checkpoint and six-process proof
must be recorded separately after launch.

## Launch and interruption recipe

Use the existing ownership workflow, not broad process-name termination:

1. Reconcile the exact execution, PID/command inventory, surviving children, launch
   receipts and terminal events. Resume live work; do not duplicate an accepted launch.
2. Verify frozen inputs and committed artifacts. Preserve partial authored work.
3. With the coordinator proven absent, hold its execution lock, back up the current
   state/control/handoff/monitor records, ledger each failed/interrupted attempt,
   and prepare the same-session repair tasks with checkpoint baselines.
4. Write a `handoff-ready` record with the absent old coordinator identity and no
   invented surviving workers. Launch one immutable coordinator and retain its PID.
5. Verify that exact coordinator has actually written `status=running` before
   launching one frozen monitor. Starting both simultaneously can make the monitor
   observe `handoff-ready` and exit normally. If this happens, verify that observer's
   PID is absent and its log confirms the transitional state; replace only the
   observer after coordinator readiness. Do not restart model requests.
6. Verify native worker PIDs and exact `thread.started` IDs, new committed progress,
   repair-release evidence and actual six-slot occupancy before reporting completion.

The accepted recovery submission and failed-start accounting are recorded locally
in `localization/multilingual/access-recovery-20261022T101819922430.json`. Its first
observer exited on the transitional state; the replacement was submitted only after
the coordinator was verified running. The monitor remains inference-free and uses
the existing token-growth and repeated-read guards. No login/startup automation,
server lifecycle, publication, deployment or translation wording was added here.

Native verification at 2026-10-22 10:25 UTC confirmed all five original session IDs,
new committed checkpoints in each repaired locale, and six live native requests.
Swahili's first fresh launch occurred after the latest repair-resolution timestamp.
The monitor reported six workers, one queued locale, no alerts and zero repeated
full-read violations. See `reboot-recovery-verification-20261022.json` for exact
PIDs, source-session IDs, checkpoint hashes and failed-start accounting. All live
model requests remain in progress; these observations do not establish their
eventual completion or final editorial/runtime quality.
