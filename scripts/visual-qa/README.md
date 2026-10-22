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
runtime language before and after each capture. Only Russian currently has a
verified runtime adapter. A text draft does not qualify another language for capture.

Before adding a locale, prepare and verify its actual game package, runtime enum
and value, font coverage and script rendering. Register its `candidatePath` and
unhooked `qaSourceRun` in the existing locale record. Do not infer enum values from
locale order or copy the Russian value. Run languages sequentially: there is one
native desktop game session. Translation worker concurrency is independent.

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

Stop on the first failed or unresolved command. Preserve the failed run and its
process identity; reconcile status and perform exact-path cleanup before creating
a replacement. The legacy failure-frame fallback is Russian-only and best effort;
its failure never permits continuing the scene sequence. Existing evidence and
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
