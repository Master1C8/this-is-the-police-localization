# This Is the Police localization

[Linux GOG installation and rebuild](installer/Linux/README.md).

## RTL paragraph alignment repair — October 24, 2026

Version **1.1.3** is under `dist/1.1.3/` for macOS and Windows. The shared RTL
shaper now mirrors left/right text alignment using this game's actual legacy
TMP enum, preserves each vertical anchor and centered/justified alignment,
and restores adapter-owned alignment for LTR-only content or original languages.
It observes subsequent native alignment changes and preserves native changes
that occur before restoration. Authored text, shaping maps, font resources,
all game patches and the Serbian weight repair are unchanged. Only the Arabic,
Persian and Hebrew font helper assemblies changed from 1.1.2.

Regression: the Arabic necklace clue was correctly shaped and read right to left,
but inherited TopLeft alignment. Its short final line appeared on the left.
RTL direction alone does not mirror TMP alignment. Do not use newer TMP bit
flags here: this build uses legacy enum values 0–23. The enum metadata,
136 state checks per locale, previous-shaper negative control and complete
archive readback are in `localization/checks/rtl-layout-repair-20261024/`.
The state tests use TMP property stubs; native rendering is a separate gate.

`scripts/repair-runtime-direction.py` verifies every embedded resource against
the frozen accepted resources before recompiling. `--reuse-helpers` permits
Windows packaging to use byte-identical already-verified macOS helper outputs
only when both source files and every embedded resource match. The screenshot
bridge records actual alignment and line extents. Its optional
`--rtl-layout-contracts` run exercises real native geometry and language-change
callbacks on task-owned offscreen labels through all eight original languages;
it does not test language-picker UI.

Native acceptance passed for all three RTL locales: 21 final 1440×900 frames
directly inspected, 288 actual TMP geometry/language callback checks and 471
rendered fields matching their own packaged exact shaping-map entries. Dynamic
and fallback fields outside those exact entries are excluded from that count.
The reviewed gallery is `localization/screenshots/rtl-layout-reviewed-20261024/index.html`.
Each capture verified shutdown, temporary hook removal, storefront-library
restoration, unchanged owner profiles and no campaign save writes. Nine captured
game outputs per locale match the delivered macOS payload. Windows contains the
same helper bytes and passed complete archive readback; rendered Windows UI was
not recaptured. The owner's installed game was not changed by these QA runs.
Use the 1.1.3 installer to apply the chosen RTL language. Both platform installers
were published on VN Revival on October 24, 2026, with the release version and
changelog updated to 1.1.3. Publication receipts are in
`localization/site-publication/20261024-v1.1.3/`. The site checksum registry and
reviewed installation profiles are committed and pushed in SiteForMods as
`fd2b17df`; their public display awaits a separately authorized application
deployment. Game-source Git integration remains blocked by the missing `.git`.

## Serbian font-weight repair — October 24, 2026

The Serbian weight repair was delivered in **1.1.2**, under `dist/1.1.2-final/` on both platforms.
The earlier `dist/1.1.2/` build is an intermediate packaging checkpoint; use the
`1.1.2-final` installers, whose Serbian manifest also installs the new font licenses.
Only the Serbian font helper and its license metadata changed from 1.1.1.
All translation text, game patches and the other 23 locale manifests are unchanged.

`scripts/repair-serbian-fonts.py` derives both payloads from the frozen 1.1.1
payloads. It preserves all 33 embedded resources and adds 12 face-specific
fallback records for missing Cyrillic glyphs. Original glyphs retain priority.
The runtime selects a fallback by the original face, so Serbian Ђ/Њ/Ј match
Roboto Black or Open Sans ExtraBold in newspapers and the regular face in dates.
The game's embedded Roboto Black/Bold/Thin faces and hash-pinned upstream
Roboto, Open Sans, Lato, Roboto Slab and Marck Script inputs are recorded in
`localization/fonts/vendor/serbian-roles/provenance.json`, with their licenses.
Do not replace these role records with one Regular fallback: complete character
coverage alone previously hid the visibly thinner Serbian letters.

`scripts/visual-qa/prepare-payload-qa.py` reconstructs a disposable QA app from
the exact release payload and the installed game's verified original backups.
It verifies all nine game outputs and the original eight language columns before
the existing seven-screen runner adds its temporary bridge. The owner's game,
settings and campaign saves are not modified by capture.

Verification and attempt accounting are in
`localization/checks/serbian-weight-repair-20261024/`. The shared command sender
now waits up to 30 seconds for the same nonce; the former five-second wait could
expire during a cold map load even though the state request later returned PASS.
Timeout still stops the run without resubmitting. Preserve the failed run and
reconcile its exact response, process and cleanup receipt before any new launch.

The accepted replacement set is
`localization/screenshots/serbian-weight-repair-20261024-02/`: seven native
1440×900 frames, all directly reviewed, with actual TMP font-selection traces.
The local gallery is `localization/screenshots/serbian-weight-reviewed-20261024/index.html`.
Capture verified owner profiles unchanged, no campaign save writes, exact shutdown,
temporary hook removal and storefront-library restoration. The nine captured game
outputs match the final macOS package. Windows ships the identical corrected helper;
rendered Windows UI was not recaptured. No website upload or deployment was performed.
Canonical Git integration remains unavailable because this folder has no `.git`.

## Windows and macOS in-place installers — October 24, 2026

Previous delivery: **1.1.1** on both platforms. Choose one language, click **Install language**,
then **Launch game**. The installer applies only that language directly to the installed
GOG 1.1.3.0 game and launches that same game. It never creates a second game copy.
Both packages contain all 24 choices for offline use. Changing the selection alone does
not start installation. The last successful language and installed-game path are remembered.

- macOS universal app: `dist/1.1.1/macos/This Is the Police Languages.zip` (macOS 14+).
- Windows x64 app: `dist/1.1.1/windows/This Is the Police Languages.zip` (also Windows 11 ARM via Parallels).

Extract the entire Windows folder and keep `Resources` beside the EXE. Windows requests
administrator permission to patch games in protected directories such as `Program Files`.
On macOS choose the installed `This Is the Police.app`; it must be writable by your account.
No developer tools, model service or downloads are required by players. Packages are not notarized.

Current artifact and direction-regression evidence is recorded in
`localization/checks/direction-repair-20261024/`. Native macOS captures exercise all eight
original languages after Hebrew, Arabic and Persian, including a repeated custom/English
round trip. Windows game Mono processes all 10,297 final occurrences for each affected
locale. This does not establish rendered Windows UI coverage. The unchanged installer
transaction mechanism retains its 95 macOS assertions, two native process checks and
28 native Windows fixture cases in `localization/checks/in-place-installer-20261024/`.
Both installed GOG games were updated in place with original-backup verification.

### Official-language direction repair (1.1.1)

Leaving Hebrew, Arabic or Persian now restores each TMP object's original direction.
The former inactive shaping path returned without releasing RTL state, so native
English labels such as `LANGUAGE` rendered as `EGAUGNAL`. The shared shaper now owns
and restores only its own changes, both at language change and geometry input.
Final translations, font atlas resources and all existing game patches are unchanged.
Only the three affected font helper assemblies changed in each platform payload.

The repair recipe is `scripts/repair-runtime-direction.py`: it extracts and verifies
all embedded resources from each retained frozen helper, then recompiles the canonical
font/shaper sources into a new payload. Existing frozen payloads remain intact.
Regression sources are `scripts/direction-tests/` and
`scripts/visual-qa/capture-direction-regression.py`; test evidence is under
`localization/checks/direction-repair-20261024/`. Native visual checks use the game's
OptionsList callback and a settled visible OtherOptions group. MainMenu.Initialized
alone precedes completion of the startup coroutine and does not prove screen readiness.

### Backups and recovery

Before the first replacement, the installer copies only the eight overwritten game files
into `.vnrevival-police/originals/` inside the installed game folder/app bundle, preserving
their relative paths. `originals.json` records the supported originals and files newly
introduced by the translation. These backups are verified and never replaced by translated
files. No full game backup is made. Do not delete this directory while the translation is
installed: language changes and recovery depend on it.

Only the selected language's nine game outputs, its licenses and installation state are
installed. Saved games, settings and unrelated mods are not edited. Files that conflict
with a translation target, changed installed translations, altered backups and unsafe
links stop installation rather than being overwritten. Close the game before installing
or switching languages. Language changes build from verified original backups, not from
already translated resources. Unchanged game files are neither recopied nor inventoried.

Prepared outputs and rollback snapshots are kept temporarily under
`.vnrevival-police/transaction/`. Each individual replacement is atomic; replacement of
the whole set is a journalled transaction, not a single filesystem operation. Exceptions
before commit restore the previous files and selected-language state. After a process
interruption, the next installation recovers that same transaction before preparing a
new language. A durable committed transaction keeps its verified new files. Unexpected
user changes during recovery are preserved and require attention. Recovery is tested for
process crashes; arbitrary power-loss/filesystem corruption is not claimed.

Older separately localized copies are not deleted or modified. The Windows legacy path
record may be read only to find the original installed game. Existing desktop/storefront
shortcuts now open the translated original as well. Earlier releases used a separate
copy; their superseded local archives and the old macOS game copy were removed after
release1.1.1. Cleanup evidence is in `localization/checks/post-repair-cleanup-20261024/`.
Current installers, final translations, source code and frozen rebuild payloads remain.

### Rebuild and verify

Accepted translation inputs are indexed in
`localization/checks/translation-history-cleanup-20261024/final-translations.json`.
There are 24 complete files, each containing 10,297 occurrences. Their hashes match
both released platform manifests. `localization/runtime-locales.json` now points to
these accepted files. The Russian final retains its historical `.draft.jsonl` suffix.
Superseded generation snapshots, draft exports and older generated payloads were
removed; editorial reviews and closure dependencies remain. The saved draft-generation
checkpoints cannot be resumed after this cleanup.
The accepted final review index for all 24 languages is
`localization/checks/editorial-work-cleanup-20261024/final-review-index.json`.
Obsolete unlinked editorial working packets were removed; final conclusions and
their required existing dependencies remain. The builder's 23 independent-review
acceptance gates were verified before and after that cleanup.
The separately reviewed 337 MiB duplicate/build-copy cleanup is complete; its
verification records are in `localization/checks/build-duplicate-cleanup-20261024/`.
Both released payload trees, their canonical font/source inputs and the final
installers remain byte-identical.

The two frozen payloads below are sufficient for rebuilding the installers.
Restore missing payloads from the checksummed stored 1.1.3 installers first:

```sh
python3 -B scripts/restore-release-payloads.py
```

The recovery recipe uses an unchanged local release archive when available, otherwise
downloads the pinned asset from the maintainer-only draft GitHub release. It verifies
the archive, catalog and every payload member, preserves existing input directories,
and requires the authenticated `Master1C8` account for private downloads. The pins are
in `scripts/release-inputs.json`; large reproducible payload copies stay outside Git.
The released icon is preserved in `installer/Assets/`, so packaging does not need an
installed game or any removed QA game copy. Use fresh output/build paths:

```sh
python3 scripts/build-ru-installer.py --version 1.1.3 --build-number 113 \
  --payload localization/candidates/direction-repair-macos-20261024-01/ModPayload \
  --build .tooling/rebuild/macos \
  --output 'dist/rebuild/macos/This Is the Police Languages.app'
python3 scripts/build-windows-installer.py --version 1.1.3 \
  --payload localization/candidates/direction-repair-windows-20261024-01/ModPayload \
  --build .tooling/rebuild/windows \
  --output 'dist/rebuild/windows/This Is the Police Languages'
```

Packaging requires Xcode Command Line Tools (Swift and macOS SDK), Python 3, and,
for Windows, Homebrew MinGW-w64 and ImageMagick at the recipe's pinned executable paths.
Full regeneration of the game patches is a separate workflow: the older
`build-multilingual-payload.py` recipe requires original game files and reconstructed
QA game copies removed by the earlier cleanup. The installer packaging commands above
use the already verified released patches.

Both apps adapt the pinned Stardew base recorded in `installer/base-provenance.json`
and `installer/Windows/base-provenance.json`. The base checkout is unchanged.
Frozen current macOS catalog SHA-256:
`64da0362429563bb0da1abb581be6c619a01e690146443444dbf04ac485973b8`.
The universal compiler, signature and archive checks run in that recipe.

For regenerating Windows game patches, capture exact original inputs with
`scripts/capture-windows-source.ps1`.
Build `scripts/windows-runtime-adapter/WindowsRuntimeAdapter.csproj`, then use
`scripts/build-windows-payload.py` with the frozen macOS payload.
`scripts/compact-windows-payload.py` losslessly compresses font helpers.
Package with `scripts/build-windows-installer.py --version 1.0.2`; the recipe verifies
catalog files, compiles the native shell, checks the archive and enforces the 100 MB limit. The runtime adapter references the
existing Mono.Cecil dependency at `scripts/runtime-adapter/bin/Debug/net8.0/Mono.Cecil.dll`;
build that prerequisite with the workstation's configured `CecilPath` before a clean adapter build.
Run guest probes through short `prlctl exec` invocations of immutable `.ps1` files;
long encoded commands hung before starting a guest PowerShell process in this environment.
Reconcile the client and guest process identities before retrying a launch. Fullscreen/normal VM surfaces
on this workstation returned frames without reliably forwarding guest input. Coherence
exposed the game's own proxy window. Attaching with `cua.getApp` to a Parallels app proxy
can itself launch the guest executable, including on an attempt that later times out.
Do not repeatedly attach as if this were read-only: reconcile the exact game path,
PID and start time after each attempt. Prefer screenshot-only reads after the initial
binding, and use one controlled windowed game instance. Regression: one running game,
two proxy attachment attempts (one timed out), two additional guest game processes and
a default `Police_Data/output_log.txt`. Account for all instances; close only verified
test processes, and move the verified task-created log to evidence before checking the
owned filename inventory. Normalize timestamp operands to UTC when comparing file times;
`DateTime.Parse` of a `Z` string can return local time while `CreationTimeUtc` is UTC.

Native Windows assemblies and platform asset metadata are retained. Scene GameObject IDs
match across these builds, but component IDs can differ: preserve native component arrays
**and remap new localizers' Text references through those arrays**. The surname text is
macOS component 1075 and Windows component 1072. Appending the macOS reference unchanged
targets the wrong Windows object. `scripts/test-windows-scene-bindings.py` independently
restores all five scene patches across all 24 languages and rejects the older bad candidate.

`scripts/test-multilingual-installer.py` exercises in-place selected-language installation
with real system bspatch and synthetic game files. `LanguageChecks.swift` covers original
backups, repeat installation, switches, exceptions between file publications and recovery
after real child-process interruptions. `CoreChecks.swift` exercises the native process
probe with a task-owned executable and a stopped-process positive control.
`scripts/test-windows-installer.ps1` exercises the native PowerShell backend and patch
code, compressed helper readback, exact changed-language bytes, immutable backups,
unchanged save/mod file identity, first-install rollback, interrupted switch recovery,
committed recovery and protection of changed files or incomplete ownership state.
The earlier separate-copy inventory test and old receipts remain historical evidence;
they do not establish the current in-place contract.
Windows PowerShell 5.1 file replacement must pass `[NullString]::Value` to the
.NET `File.Replace` backup-path parameter. `$null` binds as an empty path in this
call and fails before publication; the fresh-install/rollback tests cover the regression.

The native Mono probes test startup locale, enum serialization and complex-script maps;
they do not prove rendered game layout. All 24 unchanged Windows adapters passed those
probes; `native-runtime-reuse.json` binds the results to the corrected payload.

macOS hash inventories use a fixed 1 MiB POSIX buffer. Repeated Foundation `FileHandle.read`
calls previously accumulated autoreleased data during multi-GB installations.
`installer/Tests/HashMemoryChecks.swift` preserves the concrete bounded-memory regression.
The selected manifest's complete deterministic fingerprint controls repeat installation;
a catalog update affecting only another locale must not reinstall the active language,
while changed selected patch metadata must invalidate the no-op path.

## Current multilingual finalization — October 23, 2026

Owner-authorized text finalization uses `scripts/finalize-localizations.py`.
The current immutable coordinator is `editorial-v10`, selected by `executionVersion`
in `localization/multilingual/finalization/state.json` and its version-specific
manifest. The historical root manifest and earlier execution snapshots remain
unchanged because prior handoffs bind them. `status` separates draft and semantic
coverage. Run the frozen entry through the literal `.venv-localization/bin/python`
path; resolving that symlink loses the virtualenv package search path.

All locales share Russian's exact source inventory, approved glossary layers and
universal semantic/correction/independent-diff procedure. Compact game lessons are
in `localization/review/multilingual-finalization-lessons.md`. Credits and all
raster/vector artwork remain excluded. The coordinator never authors translation.
Retained source, glossary, worker dependencies and audit evidence referenced by
accepted final reviews stay hash-bound; obsolete unlinked working packets were
removed by the October 24 owner-authorized cleanup.

The limit is six total CLI requests, including surviving draft workers. One locked
observer owns dispatch. Continuing work resumes its exact locale/phase session,
retaining instructions and the full compact glossary. A distinct session performs
independent review. Existing unrelated reads continue under a local guard; fresh
locales wait while an actual alert or pending repair remains. Do not fill a spare
slot by starting another language while that condition holds.

Structural checks cover all10297 occurrences. Semantic progress counts the actually
read8229 nonempty noncredit distinct keys. One full read collects findings before
consolidated corrections. The independent reviewer reads the first reproducible
closure, then exactly corrected IDs + new closure IDs + explicitly invalidated
prior IDs. Reuse verified unchanged evidence; never repeat a full read for a local
repair. Editorial acceptance, resources/package, runtime and screenshots are separate.

Finding IDs alone do not classify a finding. Original text findings require actual corrections.
Closure-only findings require an exact accepted hash-bound adjudication, unique
canonical occurrence UIDs in both closure and delta, and a reproducible hash-bound
selector/specification. Accept classification from the original finding or its
bound adjudication; preserve legacy reviews unchanged. Structured missingDependencies
must map UID and text ID to the canonical inventory. Reject unresolved/rejected/
substituted findings, missing dependencies and attempts to relabel an unchanged text
finding as structural. Explicit original `dependency-closure` and `context-evidence`
findings retain all their original fields, even when keyed by a real text ID. Their
accepted, hash-bound adjudication uses `resolutionKind: closure`; changed original
kinds or invented target edits are rejected. Both `selectorSha256` and
`selectorCodeSha256` bind the selector; conflicting aliases fail. Regression: KO's two correct buttons and PL's twelve missing
consumer/regression dependencies require closure additions, not invented wording edits.

Independent regression evidence may be an ID-keyed object or a list of explicit
unique ID records. Validate all 15 identities/results without converting dictionaries
to a set or discarding duplicates. CS's first handoff incorrectly bound the live
`active-attempt.json`; freeze its exact hash-matching historical bytes and retain the
original handoff before relocating that one provenance reference. Never ignore changed
semantic input hashes. Future semantic/correction publication freezes this marker
before launching the next phase. VI's completed independent review and ID's nine-row
evidence delta are reused without another full read or duplicate usage.

Report-boundary recovery publishes several atomic files, not one filesystem transaction.
If preparation fails before state publication, retain its intent and snapshots; reuse an
exact already-written repair request only after checking every binding. Reconcile the
unique completed attempt rather than submitting inference again. `editorial-v9` is a
preserved preparation attempt with no model requests; `editorial-v10` prevalidates the
promoted guard-only ID proposal before publishing it. Fresh locales remain excluded
while any existing repair is pending. See
`localization/review/report-boundary-repair-20261023.json` for version-bound evidence.

Read monitoring rejects repeated unchanged manuals/glossaries. Token normalization
compares complete nonoverlapping context-compaction cycles using actual cumulative
usage and committed same-session/same-cohort source receipts. Short packet windows
at different context/cache positions are not comparable. Mixed/insufficient cycles,
post-full-read correction work and cycles crossing a verified guard-recovery epoch
are excluded only from the ordinary-reading denominator; all measured request usage
and original cycle counters remain. Historical comparison values receive explicit
applicability annotations. Total1.5x, uncached1.35x and three sustained-cycle thresholds
are unchanged. One cache miss is an expense, not three sustained comparable cycles.
The incremental journal cursor reads at most8MiB, preserves partial records and
rejects journal identity changes; transcript text is never sent to workers.

Before dispatch, import the real frozen validator and its dependencies. A native
negative control proves that system Python without UnityPy stops before any state
mutation or inference; the project interpreter passes. Completed terminal results
are revalidated against their unique original attempt/session/usage record without
rerunning inference or counting usage twice. Observer handoffs verify exact process
commands and preserve all surviving children and their later-loaded helpers. Use OS
process state for a macOS zombie; its transient command/parent change is not PID reuse.
A partial handoff intent requires exact reconciliation before a replacement observer.

`localization/review/ko-closure-guard-repair-20261023.json` and
`localization/review/zh-cost-window-repair-20261023.json` retain concrete proofs,
request identities, recovery receipts and measurement limits. Historical incident
commands are narrowly version-bound; do not rerun them against another state.
Fourteen offline runner tests cover six overlapping fake children, exact coverage,
changed/closure deltas, legacy adjudication, preserved live requests, environment
preflight, exact-once terminal reconciliation, genuine versus single-cycle cost
growth, recovery epochs, incremental telemetry and macOS exit-state handling.
Mocks establish only their stated runner boundary; real language quality, native
runtime and live token behavior require their own receipts. Cached input and
reasoning are subsets; unknown coordinator usage is not zero or an invented estimate.

After a workstation restart, use `scripts/recover-localization-restart.py` first
without `--apply`. It locks both coordinators and the draft monitor, proves that
no exact task-owned request survives (including orphaned children), validates
the frozen inputs and committed checkpoints, and distinguishes interrupted from
terminal requests. `--apply` preserves preimages and records each interrupted
attempt's own-session usage delta once before queuing the same session. It never
starts inference or kills a process. Start the existing frozen draft coordinator
first, verify its reservations, then the monitor and editorial coordinator. Do
not rerun an old historical handoff script tied to another revision. Recovery
writes are individually atomic, not a multi-file transaction; an incomplete
intent requires reconciliation, never blind replay. The focused recovery tests
cover surviving orphan requests, reused unrelated PIDs, wrong sessions and a
terminal-outcome rejection with an interrupted positive control.

The owner-authorized multilingual draft queue is in `localization/multilingual/`.
It reuses the Russian process's exact shared English asset inventory and the 23
accepted non-Russian glossary layers. The coordinator never authors translation.
Six isolated CLI processes use GPT-6.1 Sol, medium, without inherited parent history;
each writes only its assigned locale. Artwork and credits retain the existing exclusions.
The owner explicitly deferred script rendering verification until after drafts.

Inspect actual progress with `python3 scripts/localization-cli.py status`.
The percentage is reviewed authored nonempty distinct keys / 8,229 per locale;
exact empty sources and five protected credit occurrences are excluded from that
linguistic denominator. This is draft coverage, not full editorial or release acceptance.
Each accepted batch has a hash-bound author-edit receipt; full semantic and independent
diff/delta audits remain separate. Derived generations are immutable and `progress.json`
is written last as the multi-output publication boundary. An interrupted generation
does not change the previously committed progress; the assembler can resume it.

Process binding: `scope` uses the owner-selected inventory/scope hashes; `probe`
retains the explicit owner draft-risk decision and unverified per-script rendering;
`source` uses the shared pinned three-file export with source-role discovery still
pending; `glossary` uses accepted canonical 80-entry layers and resolved decisions;
`translate-edit` uses locale batches and `assemble-locale-draft.py`; `editorial`
requires the universal semantic/independent-diff/delta protocol; `resources`, `package`
and `runtime` remain pending; `delivery` requires canonical integration (currently
blocked because this game folder has no Git repository). None of these statuses is
silently promoted by a translation percentage. The run manifest pins the process
manuals, tooling, source and glossary files.

The owner stopped the first execution on October 21, 2026 after diagnosis confirmed
that fresh sessions repeatedly loaded the same manuals, glossaries and case registry.
The original frozen tooling and attempt logs remain historical evidence. That runner
must not be relaunched. `stop-process-snapshot.json` records the exact stopped process
tree; `stop-usage.json` counts completed turns and the last measured own-session totals
of interrupted attempts once, with their unknown tails disclosed.

The first historical repair was `localization/multilingual/revisions/context-reuse-v2/`.
`python3 scripts/localization-cli.py prepare-resume` prepares it without inference.
Dispatch stays disabled after preparation. Only a separately owner-authorized resume
may execute the frozen revision's `localization-cli.py resume` command. No automatic
restart, replacement queue, new goal, user task or model probe is part of this repair.

Regression contract: one new session per locale, with no inherited parent conversation;
every subsequent turn resumes that exact locale ID. Never use `--last` with parallel
lanes or fall back to a fresh session after a resume failure. Mandatory rules and the
complete compact glossary are loaded once per continuing context, retained through
compaction, and reread only for a concrete missing/changed section. Continuation prompts
contain the next bounded context packet and no repeated bootstrap/manual payload.
The shared registry is parsed locally; `context --locale <code>` returns at most 16
whole case groups by default (hard maximum 24), their bound source rows, dependency
references, existing targets and interrupted files. It never prints the whole registry
or decision history. Case declarations select work; they do not establish editorial
acceptance. A declaration whose wording is not committed remains pending. Ordinary
text requires the existing complete special-scene wording gate.

A completed batch is a checkpoint, not an instruction to end the turn. Workers
continue multiple coherent packets, preserving their own context. A partial return
must give a concrete blocker or context-limit checkpoint bound to the launch packet.
Only new verified translated keys permit automatic continuation; metadata rewrites
do not. Interrupted target files without completed reviews remain uncredited and must
be reconciled in the same locale session. No existing translation is discarded.
Use nonoverlapping before/after session-usage deltas on resumed sessions; raw event
usage and cumulative snapshots are not added again. Unknown telemetry remains unknown.

Offline regressions in `scripts/test-localization-cli.py` exercise six simultaneous
fake CLI children, fresh-to-resumed and already-resumed session identity, wrong-session
rejection without fallback, bounded case selection, interrupted wording recovery and
usage accounting. These replace model inference and assembler acceptance at the runner
boundary; they do not prove real Codex context retention or measured token savings.
`scripts/test-locale-draft.py` separately checks the real static assembler, protected
tokens, review binding and interrupted multi-output generation recovery. No publication,
deployment, server lifecycle action or new repository is part of these commands.

Ongoing execution uses immutable `context-reuse-v18` with the same model, medium
reasoning, own locale sessions and shared source inventory. Automatic compaction
is now 60,000 tokens. Real journal receipts show that the previous 90,000 threshold
worked, but allowed 80–90k request inputs between compactions. Compaction does not
mean restarting the locale or reloading unchanged instructions/glossaries.

The ordinary selector previously stopped when the nonnumeric part of a key changed.
Named UI labels therefore became singleton packets: 58 of Italy's last60 batches
contained one key. The repaired selector combines independent labels within one
bounded packet (soft targets: 180 rows / 2,500 source words; complete scene groups stay whole), retains complete consecutive numeric
scene families and keeps the special-scene gate. Actual consumer/scene review is
still required. Same-state Italy comparison: old1 row/1 word, new180 rows/2,379 words.
An actual Polish packet subsequently committed180 reviewed keys/1,121 source words.
This is verified batching improvement, not yet a controlled aggregate token-saving
benchmark. Requests also batch independent image views and avoid unchanged duplicate
dumps; required image inspection and genuine wording review remain mandatory.

Every frozen helper now reads its own `technical-context.json` snapshot. The initial
v7 handoff mistakenly changed the shared pointer while v6 helpers still depended on
its pinned hash; Korean/Vietnamese/Indonesian workers safely blocked with authored
translations preserved. v8/v9 snapshots repair that dependency boundary. Historical
attempts and genuine cost holds remain unchanged. Existing native requests are
adopted by exact PID/command/session/output identity before any new dispatch; native
exit status unavailable to the adopter is unknown, never fabricated. Coordinator
handoffs do not resend existing requests. Source/scripts outside frozen revisions may
be maintained, but never edit live frozen helpers or dependencies they may read later.
Regression: mutate a checkout supplement after freezing; the frozen helper continues
using its original snapshot, while mutation of the referenced evidence is rejected.

The sole coordinator can consume explicit evidence-bound repair requests from
`localization/multilingual/repair-requests/`: exact locale, own session, failed attempt,
material reason and source-evidence hashes are mandatory. This only queues the same
locale session; it neither supplies target wording nor grants review acceptance.
Use the pinned packet context for translation. Ordinary/semantic/source blockers need
actual evidence first; no unchanged blind retry or direct concurrent execution-state edit.

The frozen local supervisor is `monitor-tooling-v11/monitor.py`; its current report is
`localization/multilingual/monitor.json`. It makes no model/API requests. Every30 seconds
it checks verified slots, session identities, incremental instruction-read events and
nonoverlapping rate windows (at least3,000 source words and3 accepted batches).
Three consecutive windows over1.5x total-token rate or1.35x uncached-input rate hold
further dispatch; thresholds are unchanged. Active requests may checkpoint. Prior
holds are retained in `monitor.before-v7.json` and `monitor.before-v8.json`.
Comparisons across text quests, image investigations and short UI labels are different
workloads; they detect operational regression, not causal savings or billed cost.
`report-localization-efficiency.py --output <receipt>` records exact own-session deltas,
new committed keys/words/batches and unknown coordinator/reporting tails. Cache is a
subset of input and reasoning a subset of output. Live intervals include unfinished work.

Supervisor regression: prose such as `Refined cat cuddling` inside Python here-docs is
not a shell `cat` command. Parse shell command positions and exclude here-doc bodies;
do not search arbitrary command text for the substring `cat `. A previous false-positive
hold and report remain as `monitor-hold.false-positive.json` and
`monitor.false-positive.json`. The corrected detector passed the exact recorded command
and its focused offline tests before dispatch was restored. Targeted bounded lookups
and local hashing do not establish repeated full context loading.

Further regression coverage distinguishes a shell `cat > helper.py <<EOF` write from
a context read. Startup clipping is determined from actual model-visible tool-output
receipts, rather than the full raw command log: one recovery of proven unread initial
material is recorded separately, while resumed-session full rereads still trigger the
guard. Fresh sessions must perform initial mandatory reads before applying the
continuation-only instruction. Read manuals individually and emit `result.output` with
a sufficient outer tool budget; concatenating large manuals under the default outer
cap caused avoidable recovery reads. Holds leave the six lane threads available and
preserve pending locales; dispatch can resume after actual regression reconciliation.
Existing adopted requests take priority over all queued work so handoff never adds
new requests above the six-lane limit.

Investigation context now includes the verified shared
`localization/review/investigation-resource-map.json` supplement, generated by
`scripts/map-investigation-resources.py`. It resolves original
`globalgamemanagers` ResourceManager paths through typed Sprite/Texture pointers to
the existing unchanged PNG exports: 62 investigations and 794 images. Identical
`Frame01` basenames in different investigations must not be used as identity. All
required frames, exact PNG fingerprints and original order/arrest records were
verified. Wording authors still inspect the relevant actual frames; this is neither
semantic acceptance nor runtime QA. `technical-context.json` is pinned with the current
runner and referenced in every new bounded packet. A recorded resource blocker is
retried only when this concrete input changed; retries keep the same locale session.

Current offline coverage: eight queue/orchestration tests, six supervisor tests and
the separately verified four static assembler tests. The queue tests replace inference
and native session handling with fake CLI children; live identity/read telemetry is
checked separately. All historical frozen runners, handoff receipts and false-positive
reports remain preserved.

Full-context read detection must compare the actual emitted content with canonical
document/glossary values. A script may locally open the whole JSON to print three
relevant terms; its unrelated batch output can be large without exposing the full
glossary. Filename presence and output length alone are not evidence of a full reread.
The detector requires at least 95% canonical content coverage before treating such a
dump as full context exposure; targeted lookups remain permitted. The exact false
positives are preserved in `monitor.lookup-false-positive.json`. A replay of 812 real
completed commands found zero genuine full rereads and two proven truncated-startup
recoveries. The supervisor tests include a large unrelated output plus a three-entry
lookup and a matching full-dictionary positive control.

Current work: an original Russian localization authored directly from English,
bound to our 80-entry [Russian glossary](source/glossary-ru.json). Our locale is
the separate ninth option **Русский (VN Revival)** (`RussianVNRevival`, 1000);
all eight built-in slots, including Russian, must remain exact. Credits and
artwork remain excluded. The 155 authored batches contain 8,231 distinct keys
(8,235 source occurrences; 8,233 nonempty). All 10,297 inventory occurrences have
a target or exact-preservation value. Source/UI closure, the full author read,
the accepted independent dependency delta, structural checks and bounded native
runtime checks are complete. The verified local installer is
[This Is the Police RU Installer.zip](dist/This%20Is%20the%20Police%20RU%20Installer.zip),
with byte-level delivery evidence in [ru-local-delivery-manifest.json](dist/ru-local-delivery-manifest.json).
The Russian delivery is integrated locally on `main`, using the owner's provided
GitHub identity `Master1C8` and email in repository-local configuration. No remote
repository or publication was created. Generated game copies, toolchains and
unrelated multilingual work remain outside this commit; pinned source inventories,
Russian text, implementation, review evidence and final archives are tracked.

Native checks cover the ninth-language menu and restart, both S05 choice
callbacks, representative text-quest choice permutations, employee-card message
parsing/queue/history, save/load error captions and callbacks, and the newspaper
note including handwritten layout and state-dependent ratings. These are
bounded shared-mechanism checks, not a full campaign playthrough. Historical
backlog entries retain the rendered text already stored in the owner's save.
Do not infer missing graphics from repeated image previews: compare original
PNG pixels and a full OS observation. The apparent missing corruption-dialog
buttons were present in the saved PNGs; [the reconciliation](localization/checks/ru-error-png-pixel-reconciliation-04.json)
supersedes that provisional diagnosis. Production text and fonts were unchanged.

The prepared asset package and mechanism report are in [localization/MECHANISM.md](localization/MECHANISM.md). Current asset preparation status is [localization/checkpoint.json](localization/checkpoint.json). Original glossary evidence below is preserved separately.

# This Is the Police glossary preparation

Active translation inputs: [localization/assets/translation-assets.json](localization/assets/translation-assets.json): 10,235 main-table occurrences, 47 logical UI fields and 15 code-display templates (10,297 occurrences; 10,272 distinct keys). Five opening-credit occurrences in the main table are covered by an exact-English preservation policy. Credits and all raster/vector artwork remain excluded under [localization/scope.json](localization/scope.json). Source completeness, editorial acceptance and renderer feasibility remain separate gates.

Additional text sources are reproduced after base extraction with
`python3 scripts/prepare-extra-text-sources.py --assets <assets-folder>` and then
`python3 scripts/write-translation-asset-list.py --assets <assets-folder>`.
The extension directory must be new. Its manifest is written last; readers reject
interrupted or changed exports. Existing source versions must be retained when
revising the source inventory. Authored targets are in `localization/ru/batches/`; bound source/target JSONL and the
combined partial draft are rebuilt with `scripts/assemble-ru-draft.py`. Untranslated nonempty
rows remain null; all 2,059 exact empty sources remain empty, and five excluded
credit occurrences retain exact English.

Author UTF-8 target JSON files directly. Long Cyrillic Python stdin payloads
have failed before execution in this environment; use direct file patches
instead of retrying the same payload. Reconcile file existence and saved
progress before resubmission, then run the assembler after a valid file is saved.

Protected currency templates such as ${0} must remain literal in saved JSON.
JavaScript backtick interpolation consumes that sequence before a patch is sent;
use non-interpolating strings or structured file data and inspect the saved target.
Regression: the final-score target must retain both the dollar sign and {0},
while the two CD-player mode labels must each contain exactly seven characters.
Assembler progress distinguishes complete authoring from semantic and release acceptance.


Resolve ambiguous location labels against linked English incidents and
investigations before choosing a translation. For example, LOCATION0046
River Bank links to the bank robbery CRIME0023 and INVEST0053: it is a bank
brand and must match the incident wording, rather than describe a river shore.

For news headlines, reuse the existing place labels and keep identical English
headlines identical across branches. A role or personal name alone does not
establish gender. Check explicit facts in our source glossary first: Emma is
female, while Kruchinsky remains unknown even though the doctor has a wife.
Keep natural past tense when gender is established; otherwise use historical
present or an impersonal construction.

Bind a pronoun to its actual referent before accepting character evidence.
Regression: PALMER says he is a joker in SCENE0830 about Jack; it does not establish
Palmer pronouns. Jack names Palmer in SCENE0973 and refers back to him in
SCENE0976. Preserve the supported glossary fact and repair the evidence link,
rather than changing character facts from a misleading nearby pronoun.
 Regression examples: the pilot in NEWS0362,
the pupil in NEWS0193, and the prosecutor in NEWS0025. Preserve explicit source
gender where supplied. Invitations must not become invented named events:
NEWS0258 invites people to show their own sportscars.

Music catalog fields are visible game text, distinct from excluded credit rolls
and cover artwork. Keep ensemble brands and stage names exact when appropriate;
record every unchanged nonempty field rather than treating it as an English
fallback. The provisional Sweet Ginger Green title and ambiguous title/review
readings are tracked in localization/review/ru-vinyl-decisions.draft.json.
Do not replace a narrator's chosen action with an obligation merely to avoid
gender: VINYL0040_REVIEW must retain the decision to save the tape first.

Bind story text to StorySceneDatabase scene IDs before reviewing continuity.
Adjacent source ranges can be alternatives: S05-1 and S05-2 contain different
answers, while S06 and S07 deliberately disagree about Kendrick's family.
Keep meaning-equivalent repeated dialogue identical across branches. Surface-equal
phrases can have different senses: SCENE0360 asks about another journey stop,
while SCENE1191 identifies an envelope. Bind exact-ID contextual exceptions to
source/context/target hashes in localization/review/ru-contextual-repeat-decisions.draft.json;
continue rejecting unexplained variants. Preserve the first colon after the
translated speaker label for StoryTextField. Narration and dialogue
have different rendering paths; static checks do not establish final layout.

Keep violence severity and action completion tied to the supplied wording.
SCENE0337 describes completed causative killings, SCENE0402 specifies a rifle,
and SCENE0519 describes a severe beating without establishing near death.
Preserve these distinctions when editing rhetoric or replacing an English idiom.

Keep source speaker prefixes exact in the inventory, while localized display
labels follow confirmed identities. SCENE0895 has PALME in the English source
inside Palmer's continuous S24 speech; its Russian display label uses the
canonical Palmer surname. Record such aliases explicitly rather than treating
arbitrary shortened names as interchangeable.

The current story contract preserves source colons in narration as well as
speaker lines; SCENE1090 is a regression example. Do not loosen this contract
without completing the text-field role audit. The assembler validates and writes
bound batches sequentially: a later validation failure can leave a new bound
batch while progress and combined files still describe the previous run.
Treat the progress hash list as the publication boundary, reconcile partial
outputs and complete a successful assembly before handoff. This is not rollback
or an atomic transaction across every output file.

The accepted complete Russian file is `localization/ru/text.ru.draft.jsonl` (10,297 entries).
The superseded 8,235-entry translated-only handoff and old draft exports were removed
on October 24. `localization/ru/progress.json` remains historical authoring evidence.

Canonical game folder: `/Users/antonkrutov/Desktop/This is police`.
Website master: `/Users/antonkrutov/Desktop/SiteForMods`.
Current source glossary: `source/glossary.draft.json` (draft; not accepted).
Read `source/glossary-sources.md` and `source/glossary-checkpoint.json` before resuming.

Reproduce read-only source extraction with Python 3.9, UnityPy 1.25.4 and
TypeTreeGeneratorAPI 0.0.10. The temporary verified environment is
`/private/tmp/police-assets-env`; .NET 8 is at
`/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec`.

```sh
DOTNET_ROOT=/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec \
  /private/tmp/police-assets-env/bin/python scripts/extract-glossary-evidence.py \
  --output /private/tmp/police-new-extraction
```

Use a new output folder and compare its complete contents with `source/extracted`.
Do not overwrite evidence for a different installation. No game launch, game-file
modification, reinsertion, translation, production publication or deployment has
been performed in this glossary phase.

When checking category references, separate blank source placeholders from missing
nonempty text IDs. The eight blank CrimeType rows have exact empty descriptions
and reports; they must not be reported as eight missing labels. An unresolved
nonempty code must still fail the reference check.

The mandatory Russian regression catalog is `localization/review/mandatory-regressions.json`.
`GenericMessageWindow.ProcessMessage` interprets square brackets as employee-card
serialization. Run `python3 scripts/check-message-brackets.py --candidate <corpus>
--output <new-receipt>` before correction application; any candidate requires actual
sink review. Zero bracket candidates proves only absence of literal brackets, not
valid dynamic IDs or actual C# execution. Runtime suffixes remain outside authored text.

Message-window caller discovery uses `scripts/message-callers/MessageCallers.csproj`.
It uses only SDK-bundled Roslyn references and project-local empty NuGet sources.
Always reconcile recursive scanned-input hashes against the full pinned code inventory;
a top-level scan misses nested namespaces. Preserve historical discovery outputs.
Reuse method review only when method text and upstream dependencies remain identical.

Confirmation caller review must include serialized typed fields as well as singleton
receivers. Missing optional INFACE _Yes/_No keys intentionally fall back to localized
Yes/No; inspect that fallback before labeling a missing generated key an omission.
Cashout returns remaining poker money,not necessarily profit. Preorder availability
labels describe when content becomes available,not its first sale. Preserve these
meaning distinctions in future builds; corrections are stored in authored batches.

For code-literal review use `scripts/view-code-review.py`,not raw discovery dumps.
Credential-bearing transport files and URL/query fragments must be withheld before
printing; inspecting only variable names does not catch embedded query credentials.
Review receipts store hashes for those technical values. Excluding unused library UI
requires both source-call and serialized-instance evidence; MonoScript presence alone
does not establish an active screen. Optional UI checks are reproduced with
`scripts/inspect-optional-ui-components.py`.

Owner correction, October21: a blocked locale must never be replaced by a new language.
Existing live requests are reconciled first; already-started locale work may continue
within the existing six-slot maximum. Fresh locales are ineligible while any locale
needs attention. A coordinator handoff preserves an existing dispatch hold. Six is
capacity, not permission to evade a blocker by starting another locale.

Interrogation packets now close the actual GangInterrogationDatabase GangId/PackIndex
unit, including questions beyond the ordinary case/word target. The frozen revision
includes its own database snapshot. Regression: a packet ending at INTERQ0038 in
GANG0006/PackIndex3 must also contain INTERQ0039/0040 and all four question/answer rows.
A worker's explicit blocked result is handled before whole-directory assembly;
verify the previous committed generation and retain the unreviewed draft without
fabricating a review receipt or masking the real source dependency as Assembly failed.

During activation the prior coordinator and all six native workers were absent from
the verified process inventory; their event streams had no terminal completion or
result file. The replacement reconciled them as interrupted/failed with unknown native
exit status and preserved measured own-session usage, committed output and partial
files. No fresh model request was submitted. Dispatch remains held; do not report
saved running statuses as live processes.

Validation runtime recovery: multilingual draft validation uses the permanent project
`.venv-localization/bin/python`, not `/private/tmp/police-assets-env`. Dependencies are
pinned in `localization/runtime-requirements.lock`. To recreate while no task uses it:
`python3 -m venv .venv-localization` then
`.venv-localization/bin/python -m pip install -r localization/runtime-requirements.lock`.
A fresh-request preflight checks interpreter availability and UnityPy/Pillow imports
before inference. Missing imports are a technical blocker, not a reason to restart a
locale, reread instructions, weaken review or begin another language. The frozen
assembler/validator and all source/glossary fingerprints remain unchanged.
Actual recovery validated and committed351 already-reviewed keys with no new wording.
Supervisor capacity now excludes fresh queued locales when blockers make them
ineligible; it must not demand replacement languages to fill six slots.

Psycho/serial visual-context repair (October22): `scripts/map-puzzle-resources.py`
binds40 exact original ResourceManager SVGAsset entries through verified raw-header
document PPtrs to existing SVGDocumentAsset exports and source-hash-bound PNG previews.
It checks all10 PSYCHO images and6 images for each MURDER1–5. Typed duplicates are
preserved; no basename inference, game modification, new translation assets or artwork
translation. The immutable output is `localization/review/puzzle-context/resource-map.json`.
Use only current case keys; do not print the whole map. Original assembly IL metadata
is read using the existing ConsumerInspect helper, including generated iterator bodies
for PsychoTestScreen.Start/ShowPicture and actual Investigation.CheckSolution/arrest
methods. Metadata is not game execution or runtime acceptance.

`scripts/trace-lead-ui-context.py` follows original GameObject/RectTransform parents
and component script identities from all3 Lead localizers. Native Slots siblings are
LeadDetectiveSlot/LeadDetective. The context index binds this evidence, image maps,
source-faithful provisional adjudications and per-locale routes to138 input hashes.
Frozen v12 verifies nested hashes and uses its own pointer snapshot; older live helpers
and evidence are preserved. A concise repair delta now reaches the resumed model prompt,
and already-started repairs take priority after live-request adoption. Source/glossary
files are unchanged, and the coordinator never authors translated wording.

To reproduce exact consumer metadata, run the existing
`/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/dotnet`
with `scripts/ru-consumer-inspect/bin/Debug/net8.0/ConsumerInspect.dll`, the original
`/Applications/This Is the Police.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll`
and selector `body:ExactType` (including exact generated nested type for iterators).
Set DOTNET_ROOT to that libexec directory. Save a new receipt, never overwrite frozen evidence.

Spanish reached8229/8229 draft keys. Full semantic/independent editorial, rendering,
packaging and release remain separate. Exact visual linkage only supplies author context;
it must not be credited as genuine image/puzzle wording review by itself.

Preservation clarification: preserve correct committed wording, never known source/visual
fidelity errors. Existing owner repair authorization covers objective corrections; a
blanket preservation sentence must not cause repeated approval requests. The assigned
CLI model authors/reviews every replacement. Require exact original full-file backups,
full old/new targets, affected review/decision hashes, unchanged-neighbor equality and
immediate assembler validation; preserve backups and restore exact original authored
inputs/progress on failure or interruption before continuing. Final independent review
remains pending. Korean SCENE0939 explicitly says half a million in the same source line;
its later five is an ellipsis for five hundred thousand, not five currency units.

`repairPending` keeps fresh languages ineligible while a queued/running repair is still
being validated. Only validated continuation with genuine progress or complete draft
clears it. Supervisor expected capacity applies the same predicate, so a blocked fresh
language is never demanded to fill an empty slot. Regression: one running repair and
one fresh queued language yield expected capacity1; fresh remains unselectable until
repair acceptance. The bounded clarification file is version-pinned in frozen v13.

RGI/cost-cohort repair: `scripts/map-rgi-resources.py` resolves exact typed Sprite ->
Texture pointers for all5 actual RGIDatabase records. The original RGInvestigation
consumer fixes the frame universe at16; all85 main/frame PNGs are mapped without
inventing randomized order. RGI0004_FRAME10 is the original sport motorcycle at
resources.assets/305.png. The same Traditional Chinese session completed its last
caption after actual image inspection. The immutable all-locale source index adds
these bindings and carries routes for every configured locale, without modifying old
live snapshots, artwork, source rows or glossary layers.

Arabic's old guard compared3 long investigation batches (7241 source words) with6
short name/UI batches (3802 words). Raw per-word growth was real but workloads differed;
see exact hashes in `cost-guard-cohort-reconciliation.json`. New guard references are
calibrated independently by actual committed source category and ordinary/mixed
cohorts. Transitions reset the comparison window, retaining each cohort baseline.
Numeric1.5x/1.35x thresholds and three-window rule remain unchanged. Short cohorts may
not supply a cost window; telemetry totals still include all work. Old holds/usage
remain historical evidence. This change does not claim overall token savings.

Queued fresh work temporarily barred by a pending repair must wait without discarding
an executor lane. Regression: a first selection returning no eligible locale followed
by eligibility must still run and finish the same queued fake-worker assignment.
After the final existing blocker clears, available lanes may start the next locales
from the fixed authorized queue and again fill the six-request capacity.


Token-efficiency repair (October 22): retain raw authoring packets unchanged, but use
`context --locale <locale> --output <absolute-locale-packet.json>` to write them and
print a compact JSONL view once. `view --locale <locale> --packet <path>` displays an
already saved packet. Every source string, protected token, existing target and case
membership is retained; repeated exact case contracts are interned once. Do not dump
the raw packet and then repeat its source rows, generated helper code or completed
batches. Actual author fidelity/native review and all original assembler gates remain.
Same-input display comparisons reduced UTF-8 output bytes by 29–39%; these are byte
measurements, not billed token savings or a controlled end-to-end model benchmark.

Investigation selection has a soft 24-image budget from the exact original map,
keeping each whole investigation indivisible. A single larger investigation remains
whole. The held mixed packet previously selected nine investigations/99 images; the
new first packet selects two/20 images plus the three outstanding text quests. The
remaining cases stay pending. The `bindings` command verifies the original map and
all selected PNG hashes locally, writes every selected image path/hash and complete
database record, and prints only counts. Authors still inspect every actual image;
Sprite/Texture/rect graphs are opened only for a concrete unresolved binding.

Cost guards now consume `usage-boundaries-<execution-version>.jsonl`, sampled when a
worker requests the next packet after assembly or completes its turn. Live cumulative
usage remains visible diagnostically but cannot be divided by lagging committed words
to stop dispatch. Source cohorts keep separate baselines; unchanged 1.5x total/1.35x
uncached-input thresholds still require three nonoverlapping high windows. The old
hold and attempt usage remain preserved. Compaction can reduce prefix cache reuse
(official reference: https://developers.openai.com/api/docs/guides/prompt-caching),
so cache-hit percentage alone is not a measure of monetary cost or useful work.

During this repair's live verification `control.json` sets `allowNewLocales:false`.
The coordinator and supervisor both honor it even when six-process capacity is not
available. Resume the exact existing sessions; never start a fresh language merely
to fill a slot while this explicit hold or a real blocker remains. Existing native
requests retain their original frozen dependencies through an exact identity handoff.
Regressions cover source/contract preservation, changed PNG rejection, whole-case
image budgeting, fresh-locale exclusion, aligned cost windows and six actual fake
CLI children. Fake inference proves orchestration only; verify real packets and
usage separately before claiming an end-to-end saving.


Shared From source binding (October22): `scripts/trace-from-ui-context.py` reads the
original checksummed level8/resources assets, all10 exact UITextLocalizer bindings,
GameObject/Transform ancestry and adjacent original text, then exports six original
consumer method bodies through the existing metadata-only inspector. It never runs
or patches the game. Outputs are immutable: `localization/review/from-ui-context.json`,
`from-consumer-bodies.json` and the bounded `from-label-context.json`. Existing evidence
causes a pre-write rejection; preserve all three files after a partial failure rather
than overwriting them. Verified all10 native paths against the previous UI-consumer
index and checked the immutable-output rejection without changing any saved hashes.

Every From label adjoins a person/organization sender field (original examples:
Sender's Name, Chief, Dentist and City Hall). Native consumers set the associated
value from a message sender, assignment sender, payment sender or leading detective
surname. This source finding resolves the sender/origin versus starting-value ambiguity;
it supplies no translated phrase. All future v18 packets include the same bounded
source supplement, rather than making each language rediscover this input. Existing
workers retain their immutable helpers and own sessions; context is a source dependency,
not permission to reread unchanged manuals/glossaries or to claim editorial/runtime
acceptance. Turkish uses its exact existing session for the one missing reviewed row.
No fresh language is eligible while that repair remains pending.

Editorial finding reconciliation (October 23): a correction author may propose
rejecting an objectively unsupported independent finding. This is a bounded
reviewer handoff, not an automatic owner-approval requirement. Preserve the blocked
checkpoint and every original review. Run
`.venv-localization/bin/python scripts/reconcile-editorial-rejections.py start --locale uk`
only for the existing hash-bound proposed-rejection checkpoint. It resumes the
original independent reviewer, loads only disputed complete rows and evidence,
and occupies one of the six total native CLI slots. It never translates or
changes the candidate. Include this separately recorded slot when reporting
concurrency while the original guarded coordinator is still draining workers.

After that request and the original coordinator's workers exit, `finish --locale uk`
checks the terminal session identity, unchanged hashes, every disputed occurrence,
explicit retain/withdraw decisions with evidence, and instruction-reread guard.
Only independently withdrawn findings are removed in a NEW superseding review;
the original full-closure evidence is retained explicitly, not credited as a new
full read. Unrelated findings remain byte-identical. The author then resumes
against the narrowed correction request; normal exact-delta review is mandatory.
The same native session's measured usage delta is appended once to the ledger.

Publication of the superseding review, repair request and state uses separate
atomic file replacements, not a multi-file transaction. A failure between writes
must be reconciled against `reconciliations/0001/state.before.json` and
`repair-request.before.json`; never blindly repeat `start` or overwrite original
checkpoint files. Unknown or unchanged findings stay blocked. Regression:
one author disputes a grammar-only finding while an unrelated objective finding
remains; independent withdrawal removes only the former, preserves all prior
review rows/regressions and leaves the latter queued. Missing, extra, duplicate
or substituted findings/reads and decisions without evidence are rejected.
Run `scripts/test-editorial-reconciliation.py` for these deterministic guards;
these tests do not establish model quality, game rendering or runtime readiness.

Explicit model-capacity recovery (October 23):
`scripts/finalize-localizations.py resume-capacity-failures` accepts only a recorded
native `turn.failed` with the exact model-capacity message, original session,
unique failed-attempt ledger and unchanged source/target packet prefix. It verifies
every saved semantic receipt against its immutable packet, actual canonical rows,
candidate fingerprint and session. A generic network error, unknown outcome,
changed source, duplicate ledger or instruction reread remains blocked. No model
is changed and no previous usage is discarded or counted twice.

Recovery freezes a new complete runner/dependency version before handing over only
the exact local observer. Surviving native requests retain their PIDs, sessions
and old immutable helpers. The new observer resumes failed locales in their own
sessions, leaving a fully read locale to finish its recorded findings/handoff and
a partly read locale to request its next unread packet. It also continues existing
queued work within the shared six-slot limit. Fresh locales remain barred until
each recovered session records new semantic progress or a validated full semantic
handoff. A new failure is guarded again; there is no automatic retry loop.

`capacity-recovery-*/intent.json`, `state.before.json`, `receipt.json` and
`observer-launch.json` preserve the observer/request identities and saved evidence.
State publication is one atomic replacement after immutable evidence preparation;
these files are not a filesystem transaction. If preparation or launch fails,
inspect the version/receipt/state and exact surviving PIDs before any retry. An
existing execution version refuses blind repetition. Regression: a 100%-read
locale and a 26%-read locale both fail from capacity while two other workers live;
resume the same sessions with intact usage/coverage, adopt both survivors, and
prevent a fresh-language launch until both recovery progress gates pass.

Mutable request provenance (October 23): `queue_correction` archives the exact
current `repair-request.json` bytes before replacement and archives the new
request under `repair-request-history/<sha256>/repair-request.json`. Authors must
bind those immutable paths instead of the operational pointer. Historical
handoffs remain byte-identical. `verify_bound_file` resolves only the exact
locale-root request pointer to a hash-identical archived request; every other
bound file, including target candidates, still requires its actual matching
hash. Do not restore an old request over the current pointer or waive a mismatch.

For the verified Serbian v11 incident, `resume-request-provenance` reconstructs
the original request from the actual native command output and requires the
exact old SHA-256. It preserves that evidence, validates the author's blocked
cycle-03 proposal and its exact one-occurrence delta, then promotes only the
operational readiness status in a new current handoff. The old handoff, review,
candidate and closure are unchanged. A frozen v12 observer adopts the surviving
Hebrew request and resumes the original distinct reviewer; no repeated full
semantic read or additional author translation is needed. Unknown history or
any unrelated guard remains blocked.

Handoff promotion and coordinator state are separately atomic replacements,
not a multi-file transaction. The recovery directory retains the old current
handoff and state; an interrupted preparation must be reconciled using those
files and the frozen-version receipt before any repeat. The prepared proposal
and failed attempt's measured usage are retained. Regression: a second correction
request replaces a pointer referenced by cycle-02; cycle-03 validates against the
exact archived first request without changing cycle-02 bytes, while a changed
candidate, corrupt archive, wrong request hash or nested lookalike path is rejected.

Legacy untyped selector findings (October 23): the v13 closure guard accepts an
untyped real-ID metadata finding only when the original independent report already
contains its exact structured missing UID/text-ID map, the accepted adjudication
retains every original finding field, and its closure UID list matches that map
exactly. The anchor targets must be unchanged; neither before nor after may be
an actual target unit. That original report must have exactly one eligible metadata
finding to own the legacy global dependency evidence. Explicit text findings,
ambiguous ownership, changed anchor wording, missing/mismatched evidence and extra
dependency entries remain rejected. No wording/keyword heuristic classifies a
finding, and final independent delta acceptance is still required.

`resume-legacy-dependency` validates the original Hebrew author's unchanged prepared
cycle-02 proposal and its exact 40-record delta (one corrected unit plus 39 new
dependencies), freezes v13, and resumes the original distinct reviewer. It never
edits the original independent report or the approved location target, repeats
the full semantic read, or credits a validator as editorial acceptance. Regression:
a real location ID anchors an untyped reverse-join finding whose before/after are
selector descriptions; allow its exact evidenced dependency repair while refusing
to relabel an actual target-text correction as closure-only work.
