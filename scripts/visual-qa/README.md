# Seven-screen localization capture

Run from the canonical project folder:

```sh
python3 scripts/visual-qa/capture-locale.py --list
python3 scripts/visual-qa/capture-locale.py --locale ru --output localization/screenshots/ru-new-run
```

Use a new output directory for every attempt. The command prepares a disposable
app, launches it with an isolated profile, captures seven native 1440×900 PNGs,
stops only that app, checks owner profiles byte-for-byte, and removes the temporary
QA hook from the stopped copy. It refuses to run while another game session is
open. Keep the desktop unlocked until cleanup finishes.

The shared controller makes no model calls and generates no translations. A native
Unity bridge is used because this project already exposes exact source IDs,
localized text and game-thread state; this avoids coordinate-dependent navigation.
Each run freezes its controller, later-loaded helpers, recipe and runtime mapping.
The native bridge is compiled into a unique run directory. Never ship QA hooks.

For current release payloads after historical QA app cleanup, use
`prepare-payload-qa.py --locale sr --payload <macOS-ModPayload> --output
localization/candidates/<fresh-name>`, then pass that output to
`capture-locale.py --source-run`. This projects exact patched outputs from the
verified installed original backups; it does not install into the owner's game.
The original eight text columns are verified before the shared capture path runs.

The nonce-bound command sender waits up to 30 seconds by default. A cold native
map load exceeded the former five-second observer while the same state request
later returned PASS and `stage=map, ready=True`. A pending response still stops
capture; reconcile its exact nonce and cleanup before a new run. Never resend it
or send a different diagnostic command while its outcome remains unresolved.

Serbian uses optional face-specific fallback records built by
`scripts/repair-serbian-fonts.py`. Review Ђ/Њ/Ј in both heavy newspaper headlines
and regular dates, plus the opening subtitle and serif investigation text.
Check the actual selected runtime font names as well as glyph coverage. A single
Noto Sans Regular fallback passed coverage while producing visibly lighter letters.

For RTL layout repairs, add `--rtl-layout-contracts` to `capture-locale.py`.
After the menu frame, the bridge tests real TMP geometry on three task-owned
offscreen labels, including repeated geometry, pure-LTR values, centered text
and restoration through all eight original TextDatabase language callbacks.
The labels are destroyed and the installed language restored before continuing.
This verifies native language callbacks, not language-picker UI. Preserve the
separate property-stub tests and previous-shaper negative control as narrower
state-machine evidence. Native glyph traces now include alignment and per-line
extents; inspect the actual PNG as well, particularly the final short RTL line.
Use the game's legacy alignment enum, never modern TMP bit masks. Do not mirror
centered text, overwrite a later native layout change or leave RTL alignment on
an LTR-only name/date after the direction flag has been released.

## Required scenes

| Order | Native target | Readiness evidence |
| --- | --- | --- |
| 01 | Opening: good manners | Native `IntroVideoMovie`, subtitle source `SINTRO`, seek 80.25 seconds, active `SCENE1677_TEXT` rendered before freezing |
| 02 | Main menu | Initialized menu, opening and startup screen absent |
| 03 | Three newspapers | Day 16, all three newspaper objects active, continue button ready |
| 04 | Shift roster | Initialized first-day roster, current shift nonempty, exact employee-card count, start button ready |
| 05 | Expanded music catalog | Native catalog open, page 1, page turn completed |
| 06 | City, officers and main interface | Native map, no modal, rendered officer IDs equal the nonempty working-shift officer set |
| 07 | Necklace investigation | `INVEST0006`, second clue selected, native title and clue equal localized `INVEST0006_TITLE` and `INVEST0006_CLUE2` |

`SINTRO` is a subtitle source ID, not a `StoryScenePlayer` resource. The fixture
uses day 16 and seed 1541. It initializes the first native day before advancing
the day number. Procedural absences and complaints are neutralized only in
disposable memory. The investigation reproduces the reference video's solved
sequence from source data. These fixtures exercise localization rendering, not
campaign progression or puzzle completion. Owner saves are never loaded, campaign
save writes are disabled, and no checkpoint is claimed.

## Additional languages

Routes and filenames are shared across locales. The publishing code is resolved
through `localization/runtime-locales.json`; the controller verifies the active
runtime language before and after each capture. The same manifest contains the
explicit identities for Russian and23 additional locales. A registered identity
without `candidatePath` and `qaSourceRun` is deliberately not launchable.

Inspect readiness and approximate captured-frame percentages:

```sh
python3 scripts/visual-qa/readiness.py --output localization/review/multilingual-screenshot-readiness-20261022.json
```

For a completed immutable draft with source-font coverage, prepare its isolated
QA package using `.venv-localization/bin/python scripts/visual-qa/prepare-locale.py
--locale <locale> --output localization/candidates/<new-run>`. Preparation validates
all10297 target occurrences, XML enum persistence, original eight slots, exact
resource-object boundaries and the locale-specific culture/literal/font gates.
Each isolated app has its own ninth locale slot; this is not a unified installer.

For missing characters or complex scripts, use the approved additive font path:

```sh
.venv-localization/bin/python scripts/visual-qa/prepare-fonts.py --locale <locale> --output localization/fonts/candidates/qa-<new-run>
python3 scripts/visual-qa/build-locale-font-runtime.py --fonts localization/fonts/candidates/qa-<new-run> --output localization/candidates/font-runtime-qa-<new-run>
.venv-localization/bin/python scripts/visual-qa/prepare-locale.py --locale <locale> --font-runtime localization/candidates/font-runtime-qa-<new-run> --output localization/candidates/<new-run>
python3 scripts/visual-qa/capture-locale.py --locale <locale> --output localization/screenshots/<new-run>
```

The runtime value is read from the canonical manifest. To replace a prepared
source, supply its exact `--replace-source-run` value, prepare a new immutable
directory, and require no running game. Never overwrite an earlier candidate.
The owner explicitly authorized missing glyph and script-rendering repairs on
2026-10-22. This does not authorize translation editing, publication or deployment.

Pinned OFL inputs and provenance live in `localization/fonts/vendor/noto-qa`.
The vendored Sonic HarfBuzz recipe is a hash-bound module, not an independent
entry point. Shape only derived geometry buffers: logical text properties,
source IDs and authored drafts remain unchanged. Include native culture strings
for dates, preserve Gregorian story dates, retain positive spaces, keep numeric
runs LTR, preserve supported rich-text tags, and reject unprepared script spans.
This legacy TMP searches direct fallback assets only; a glyph hidden in a
second-level fallback is unreachable. Cache the shared atlas, retain source
glyphs, and return the actual additive glyph asset directly.

An unrelated source face containing a character does not establish reachable
fallback coverage. Simple-script font preparation includes the complete corpus
alphabet, while native glyphs take precedence. Regression: Korean menus and
newspapers render, but RobotoSlab necklace text becomes spaces. Compare logical
geometry input with the post-render native buffer and reject non-ASCII letters
replaced by spaces; keep glyph evidence even on rejection.

Arabic catalog font metrics exceed the fixed native row budget. An explicit
`--catalog-scale` may reduce only catalog text sizes, preserving prices, artwork,
anchors and all wording. Accept a scale only after viewing the actual native
catalog at1440×900. Prices are identified by the actual CatalogItem fields,
not child object names (the price child is named `2`). Keep the native short
title on one line so its tight horizontal layout does not introduce another
row. Sizes and wrapping are restored on leaving the locale.
All custom-locale catalog titles retain a single line in the native title/by
horizontal row, including locales with scale1. Hebrew's third title wrapped
above its row when the no-wrap rule was incorrectly inside the scaled-font
branch. Preserve and restore the original wrapping flag independently of scale.

ResourceCard `Title` uses native auto-size up to its original font size and
down to8px; preserve its fixed rectangle and restore original settings on locale
exit. Regression: Spanish `Unidad táctica especial` at12px overflowed the120px
header; the same native map frame now fits the complete text inside that card.
Fixed Button/Text captions use native auto-size down to16px, retaining their
original maximum, without changing wording or anchors. Inspect actual ink as
well as preferred width; Filipino's complete newspaper caption remains very
tight against the native button edges (no cropped letters or adjacent collision).

Badge title labels use a preferred-width HorizontalLayoutGroup. Auto-sizing alone
cannot contain a long label because its rectangle grows with the text. For the
exact `Badges` localizer, cap the child's preferred width at its existing window
width minus native title padding, then use the same native auto-sizing. Preserve
and restore any original LayoutElement settings; remove only the component added
by the adapter on locale exit. Regression: unchanged Swahili `Badges` text ran
off the screen in the shift roster; require the complete title within its panel
in the replacement native capture. Earlier accepted evidence remains immutable.

Mixed RTL fallback runs keep a leading label separator (`:`, comma or semicolon)
with its RTL label instead of reversing it with the following Latin/numeric
value. Preserve its whitespace, reverse the value once, and keep numeric suffixes
such as percent inside that run. Build-time maps and runtime fallback use the
same rule. Regression: Hebrew version `גרסה: 1.1.3.0` collapsed its space and
moved the colon when the whole `: 1.1.3.0` tail was reversed. Compiled-runtime
controls cover version/name separators, percentages and existing rich-text/PUA
cases; actual native RTL menus and catalogs must also be reviewed.

Culture acceptance in .NET8 does not prove legacy Unity Mono support. Compile
`LegacyCultureProbe.cs` against the installed game's mscorlib and run it through
the x86_64 `LegacyCultureHost.c` with that game's libmono. The host initializes
only Mono/corelib, never Unity, game assemblies, profiles or scenes. `list:sr`
enumerates matching native culture names; an empty list proves none exist.
Before preparing a new identity, require a native PASS for its runtime culture.
The native screenshot bootstrap also rejects a wrong-language MainMenu at once.

Regression: fil-PH exists in modern ICU but not this game's Mono (neither do
fil, tl or tl-PH). Filipino uses supported en-PH numeric culture plus ordered
standard Filipino date names and patterns from modern fil-PH, configured by
`cultureDataLocale`. The locale adapter clones the culture and injects those
standard arrays into only the custom language branch; it preserves all original
eight paths and authored translation rows. Native newspapers/map must show
Hulyo/Martes and retain FilipinoVNRevival1018. Serbian likewise uses supported
hr-HR numeric formatting plus sr-Cyrl-RS
standard date data. The native Mono probe and modern Serbian control agree for
N2, negative N0 and P1, separators and negative pattern; this is a bounded game
format compatibility check, not exhaustive CultureInfo equivalence. See
`localization/review/serbian-culture-compatibility-20261023.json`. Require actual
Cyrillic dates in the newspaper and map frames; do not treat modern CultureInfo
validation as runtime evidence.

Run languages sequentially, stop at the first automated or visual failure, and
skip accepted evidence by default. Translation worker concurrency is independent.

Create a local delivery bundle only from accepted evidence:

```sh
python3 scripts/visual-qa/bundle-reviewed.py --evidence localization/screenshots/<accepted-run>/review/evidence.json --output localization/screenshots/<new-bundle>
```

Repeat `--evidence` for additional locales. The bundler validates all seven frame
hashes, native dimensions, visual acceptance and cleanup before copying. Each
locale gets exactly seven PNGs in `upload/`, plus evidence outside that directory.
The complete review receipts and glyph traces are copied into each `review/`.
Supply `--readiness <snapshot.json>` to include unfinished draft percentages in
the local `index.html` gallery. All thumbnail links open the unchanged PNG files.
It publishes the complete directory by rename and refuses overwrite. A copy
failure between frame writes removes staging and exposes no partial bundle.
The local bundle does not transfer files to the website.

## Startup, timing and request regressions

Use the fresh game-thread bootstrap marker, not a potentially buffered Unity
log, to verify the exact enum value/name and culture. Keep startup and scene
timeouts separate. An exact owned-process sample identified GOG SDK startup
waiting in `gethostbyname`; the screenshot clone uses the game's original
missing-SDK fallback by holding its two pinned glue libraries outside that app.
Restore them after verified shutdown. This tests native offline rendering,
not storefront authentication, achievements, networking or SDK compatibility.
The owner installation and unhooked source remain byte-exact.

The frozen native process-activity helper applies only to the disposable app,
without activating windows or changing persistent/system sleep preferences.
Its PID-bound activity receipt is required before capture proceeds.

Movie seeking does not rewind the native subtitle cursor, which advances only
one item per frame. Initialize `SINTRO`, select `SCENE1677` through the native
`UpdateSubtitles` path, then seek80.25s. Its original interval is80–89s;
`EndTime=0` means until the next item, not time zero. Do not queue overlapping
hide/show tweens for every skipped caption. Keep `MoviePlayer` enabled for its
native `OnGUI` framebuffer and freeze only after the real caption has settled.

Publish a complete nonce request through an atomic no-overwrite hard link.
Creating the visible request before closing a buffered writer let the bridge
consume an empty payload and lose its nonce. The bridge must never consume an
incomplete request. One sender holds its lock through acknowledgement and PNG
verification. An unresolved outcome stops the controller without submitting a
different diagnostic command. `test-command-publication.py` exercises the real
filesystem boundary, reproduces the legacy empty-file window, and proves that
an existing unresolved request is preserved.

## Evidence and review

`upload/` is flat and contains only seven unmodified native PNGs named
`<publishing-locale>-01-opening-good-manners.png` through
`<publishing-locale>-07-necklace-investigation.png`. No crop, resize, captions,
watermarks or comparison graphics may be applied to these files.

The CLI displays completed screens and approximate progress, from 0/7 to 7/7.
PNG decoding rejects wrong dimensions and nearly uniform images before copying
them into `upload/`. This inexpensive guard does not replace visual review.

`review/evidence.json` records candidate/recipe/mapping hashes, source IDs,
per-screen states, timings, dimensions and PNG hashes. Raw before/after state,
launch, command and cleanup logs remain in `review/`. Automatic capture success
leaves visual review pending. Inspect every final image for requested content,
wrapping, missing glyphs, clipping and unintended overlays before recording a
visual pass. Contact sheets belong in `review/`, never `upload/`.

The scene fixture resumes a native pause menu through its real Close method,
logs that action in the isolated run, and requires the overlay GameObject to be
inactive before readiness. A populated shift alone does not prove an unobscured
frame. Regression: a pause menu and blur appeared over a fully populated shift;
the old readiness markers incorrectly accepted it. The overlay trigger was not
established, so do not attribute it to owner input or focus without evidence.
The controller exercises a matching native negative/positive control on the
shift: open the real pause menu, require readiness rejection, close through the
native path and await the same unobscured shift. Keep `pause-guard-test.json`
with its evidence hash; no cropped or blurred test frame enters `upload/`.

Stop on the first failed or unresolved command. Preserve the failed run and its
process identity; reconcile status and perform exact-path cleanup before creating
a replacement. Failure-frame capture is best effort and requires a resolved command state;
its failure never permits continuing the scene sequence. Failure frames use the
explicit publishing/runtime mapping and remain outside `upload/`. Existing evidence and
screenshots are never overwritten. No upload, publication or deployment occurs.

## Verified pilot and regressions

The accepted Russian pilot is
`localization/screenshots/seven-screen-ru-20261022-06/`: seven captures, 93.259
seconds from controller start through cleanup, 34.896 seconds in the seven scene
steps. Preparation/compilation is outside that controller timing. Review notes
and the independent repeat are retained beside the accepted screenshots. The
independent repeat (run 07) captured all seven in 96.301 seconds, with 36.905
seconds in scene steps. A transient black tool preview was resolved by opening
the original PNG separately and inspecting its decoded pixels: the PNG was valid.
Do not change game code based on a preview discrepancy without checking the file.
The final guarded run is `localization/screenshots/seven-screen-ru-20261022-08/`:
98.241 seconds including launch and cleanup; 37.188 seconds in scene steps.
All three runs preserved owner profiles exactly and created no campaign saves.

Preserve these regressions when changing the protocol:

- Closing the QA window unexpectedly must stop progression, preserve failure
  evidence, verify surviving exact-path children and restore isolated profiles.
- Skipping first-day initialization produces an empty roster; reject it rather
  than accepting a visually empty shift.
- Procedural absence dialogs must not enter the accepted shift capture.
- Map readiness must inspect `ResourceCard` employee IDs against source state;
  an arbitrary card threshold or only `EmployeeCard` does not prove readiness.
- Opening capture must seek the native movie and verify the actual subtitle;
  loading `SINTRO` as a story resource cannot reproduce this frame.
- Retain native movie drawing while freezing its delta-time playhead. Check the
  actual PNG when preview and runtime state disagree; use a controlled synthetic
  black frame to test blank-image rejection, with a real caption as positive control.

## Official-language direction regression

`capture-direction-regression.py` projects a hash-verified payload into a unique APFS
QA clone and uses the existing nonce-bound game-thread bridge. Never run it while an
owner game is open. It isolates the native profile, holds only that clone's GOG glue
libraries, restores them after exact process shutdown, and verifies owner profiles.
Use a new output path and compile the current bridge with `build-extension-contract-bridge.py`.
The helper must never enter a player package.

The native `MainMenu.Initialized` flag becomes true before its initialization coroutine
finishes. A later `ShowInitialGroup` can replace a requested options screen. Require the
actual `currentGroup`, its `IsVisible` animation parameter and completed animation before
clicking and capturing. The first direction run was rejected because it captured the
main menu despite successful settings callbacks. Do not credit those frames as options QA.

For every installed RTL helper, select its ninth language, then all eight original
languages, then the installed language and English again through `OptionsList`'s native
callback. Capture the same settled Others-options panel. Require no active native label
to retain RTL mode, restore original font objects, and inspect every frame for letter
order. Include native-direction true and unowned-object controls in the isolated code
tests: restoring the adapter's changes must not erase pre-existing native direction.
The canonical shaper releases owned direction both on locale change and at the geometry
boundary, even for a null geometry buffer. Keep packaged resources and logical strings exact.
