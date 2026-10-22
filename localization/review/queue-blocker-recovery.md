# Romanian and Filipino queue recovery, 2026-10-22

The Romanian request ended with the explicit terminal model-capacity error. Its
native worker was absent from the process inventory. The sole coordinator consumed
one owner-authorized repair request and resumed the same model/session, preserving
all authored and committed work. New committed translations establish recovery;
the existence of a newly launched process alone does not.

Filipino stopped before ordinary translation because of two apparent source/art
conflicts. `invest0031-invest0034-source-context.json` binds the original English
groups, native database orders/arrests, and inspected image hashes. It supplies no
target wording. The locale's existing CLI author reconciles only these contracts,
retains valid phrases and performs any necessary language edits and genuine review.

- INVEST0031: the correct jeep has a church cross; the distractor does not. Both
  original hoods are dark despite the source's white-jeep wording. Retain the
  source color and the decisive cross clue; record the original discrepancy.
  Do not invent a lighting explanation, repaint art or replace the source color.
- INVEST0034: a clue describes general weapon habits, while the selected frame
  shows a spurred boot. Retain the shank/knife, whip, gun and boots/spurs details
  and original solution. An unpictured action is not grounds to replace knife
  wording with a kick or reinterpret shank as spur. Final source/runtime
  consistency is a separate check, not an asserted result of draft recovery.

The owner requires no fresh locale until both blockers are closed. The existing
coordinator keeps `repairPending` until a turn ends; a long, healthy resumed turn
can therefore unnecessarily retain idle lanes after its blocker is already fixed.
Do not edit its live execution JSON from another writer. The incident-bound helper
below verifies actual new committed work plus the normal hash-bound wording gates,
then transfers coordinator ownership while adopting every existing native request.
Its workers, session context, frozen execution helpers and monitor remain intact.

```sh
python3 scripts/resolve-localization-blockers.py
python3 scripts/resolve-localization-blockers.py --apply
```

Default mode is read-only. It rejects unchanged coverage, any remaining locale
blocker, a closed wording gate, changed source/art pins or damaged committed work.
Apply requires the exact current coordinator PID/command, records intent and a
state backup before signalling only that local coordinator, verifies its exit,
rechecks checkpoints and starts one replacement using the same frozen version.
It adopts exact worker PID/attempt/session identities; it never launches a second
request for an adopted worker. Fresh locales receive the same bounded source
clarification, read once when relevant. The monitor is not stopped or replaced.

A submitted replacement PID is not readiness: verify its execution record,
the preserved native PIDs, six actual locale requests and current monitor state.
After interruption, reconcile the existing intent/receipt and process identities
before any retry. An applied incident cannot be applied again. Original repair
requests, failed events, consumed receipts and launch logs stay local in the
existing multilingual run. No server lifecycle, model switch, publication,
glossary/source rewrite or blanket editorial approval is part of this recovery.

## Subsequent Romanian remote-compaction failure

The first resumed request committed more text (7,841 keys) before failing again,
specifically with `Error running remote compact task: Selected model is at capacity`.
That is a different boundary from the original generic capacity response. Do not
repeat the same 60,000-token launch unchanged or claim that the earlier recovery
made this later failure disappear.

The diagnosed recovery keeps the exact model/session/reasoning, and raises only
the Romanian final-draft auto-compaction trigger to 90,000 tokens for the remaining
388 keys. The session reports a 475,000-token effective model window and its last
ordinary request had 55,400 input tokens. This avoids requiring the failing remote
compaction step immediately; it does not establish that capacity has recovered.
It also does not claim reduced tokens: monitor actual usage and preserve the
additional failed attempt in accounting. All other locales retain the 60,000-token
default. No global Codex configuration or context-window claim is changed.

The [official configuration reference](https://developers.openai.com/codex/config-reference)
defines `model_auto_compact_token_limit` as the automatic compaction threshold.
The immutable v19 launcher accepts only the bounded `autoCompactTokenLimit`
override (60,000–100,000), rejecting model, reasoning and session overrides.
Offline tests verify default and scoped commands plus validation before consuming
a repair request; those tests make no model calls.

```sh
python3 scripts/resolve-localization-blockers.py --capacity-recovery
python3 scripts/resolve-localization-blockers.py --capacity-recovery --apply
```

This mode requires the exact terminal compaction error and pinned incident
evidence, rejects another unchanged scoped retry, adopts all five live requests,
and resumes Romanian with v19. Fresh language dispatch remains held until new
committed Romanian work confirms the repair. The evidence-bound handoff is an
accepted launch, not proof of continued translation: verify the new commit and
six native processes before reporting recovery.

Verified at 2026-10-22 07:48 UTC: Romanian committed 7,880 keys after the scoped
recovery, Filipino committed 3,631 keys after source-gate repair, and six exact
native requests were live. The five requests adopted into v19 retained their PIDs.
Only Romanian had the 90,000 threshold; every other active request retained 60,000.
The monitor reported six workers, no alerts and no repeated full-read violations.
Current evidence and failed-attempt accounting are in
`queue-blocker-recovery-verification-20261022.json`; these are measured checkpoint
facts, not a guarantee of later model availability or final editorial acceptance.

Regression evidence must include a negative check while Filipino remains at its
blocked checkpoint and a positive check only after reviewed gate repair and new
ordinary text. Preserve the real adoption identity set before and after handoff;
simulated subprocesses do not establish that native requests survived.
