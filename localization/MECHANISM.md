# This Is the Police: localization mechanism and prepared assets

Current scope: author and locally deliver an original Russian standard localization directly from English, using our own glossary and a separate ninth language option. Preserve the eight built-in translations, credits, raster/vector artwork, original installation and owner saves. Publication and deployment are outside the request. The earlier asset-preparation evidence below is retained; renderer and source gates must pass before mass translation.

## Build and evidence

The actual installation is `/Applications/This Is the Police.app/Contents/Resources/Data`. Unity reports `5.4.5f1`; this is the engine version, not a verified commercial game release number. `assets/installation-files.json` pins every file under Data by relative path, byte count and SHA-256. `source/extracted/manifest.json` contains the earlier three-file identity; the preparation script rejects a mismatch before extraction. Existing glossary evidence is preserved.

## Runtime path

`DataAssetManager.LoadOrCreateDataAsset` calls `Resources.Load("Data/TextDatabase")`. The resource is a serialized MonoBehaviour in `resources.assets`, path ID **39290**. It contains 10,235 ordered records with eight strings per record. There are 10,210 distinct lookup keys. `BaseDatabase.TryGetValue` inserts items into a dictionary in order; **the last occurrence wins**. All 25 duplicate English values match in this build. Do not deduplicate the occurrence inventory or allow different translations for duplicate lookup keys.

The serialized order is:

| Index | Unity SystemLanguage | Value | Locale |
| --- | --- | --- | --- |
| 0 | English | 10 | en |
| 1 | German | 15 | de |
| 2 | Russian | 30 | ru |
| 3 | French | 14 | fr |
| 4 | Portuguese | 28 | pt-BR |
| 5 | Spanish | 34 | es |
| 6 | Chinese | 6 | zh |
| 7 | Japanese | 22 | ja |

The culture mapping identifies the Portuguese slot as Brazil and the Chinese slot as Simplified Chinese. Both ChineseSimplified and ChineseTraditional system settings map to Chinese in `GetPossibleLanguage`; this does not establish Traditional Chinese content support.

`OptionsManager` constructs the settings language list from the array and uses `LocalizedLanguageName` in each slot. `GameSettings.ApplyOtherOptions` calls `ApplyLanguageChange`. `UITextLocalizer` resolves its exact `TextId` into TextMeshProUGUI text on enable and on language change. Many gameplay classes call `GetLocalizedText` directly using constructed keys. A missing ID returns an empty string. An empty selected translation falls back to slot zero, English. An unsupported language index falls back to zero, but `ChangeCulture` throws for languages outside its eight explicit cases.

Consequently, adding a new slot requires a scoped runtime/locale adapter and verification of culture handling, menu selection, persistence and display. Owner decision, 2026-10-21: our Russian must be a separate language option, preserving all eight built-in slots exactly. The superseded isolated probe replaced its disposable Russian slot only; it is not a delivery implementation. Add a ninth slot with a distinct serializable runtime identity and Russian culture handling, then verify picker selection and persistence. Regression: all eight original language IDs and values remain byte-equivalent after building; custom and built-in Russian remain independently selectable.

## Current translation scope

Owner decision, 2026-10-21: credits, raster textures, SVG/vector images and their embedded lettering are excluded from translation. Preserve originals unchanged. The authoritative policy is `scope.json`; the active assignment list is `assets/translation-assets.json`. It currently contains only the 10,235 main-table text occurrences. Extracted images, galleries, visual inventories and counts are technical references, not translation work. Fonts remain technical renderer dependencies. Regeneration must keep image and credits translation assignments at zero.

## Separate display surfaces

- The main table includes menus, dialogue, staff names, news, choices, investigations and dynamic text. `assets/text/source.en.jsonl` retains every occurrence with a unique ordinal-based UID, original key, source, empty target and exact token list. Other official languages are retained only in `text-database.original.json` as protected technical references.
- **Credits are excluded by owner instruction (2026-10-21).** All 1,299 original rows remain protected, unchanged context in `assets/context/CreditsDatabase.json`. No translator-facing credits table is generated. The main-menu Credits label remains an ordinary UI label; this exclusion concerns the credits content.
- Serialized TMP/UI initial text and `UITextLocalizer` mappings are exported separately. Initial strings may be overwritten by runtime code or localization. Unresolved values are marked `needs-review`, excluded from the accepted translation corpus and retained in the source-gap denominator.
- Raster images are exported as original-resolution PNGs, with asset/path-ID identity and source format/stream metadata. Sprite records retain texture links, rectangles, pivots and geometry. PNG conversion does not preserve GPU compression and is not a ready replacement container.
- SVG source and exact raw SVGAsset objects are retained, with verified document/mesh pointer prefixes. The rest of each baked geometry record remains binary; its generated semantic parser is not accepted. Visible lettering may be outlined paths rather than XML text; a missing `<text>` node does not prove no lettering. SVG source changes alone do not rebuild the imported baked geometry.
- Embedded intro/ending AVI TextAssets are preserved byte-for-byte. AudioClip metadata retains stream offsets and resource links. Audio and videos have not had a complete listening/frame review and are not translated.

## Fonts and renderer

The game embeds an older TextMesh Pro implementation in Assembly-CSharp.dll, with static SDF font assets, glyph metrics, atlas pointers, font weights and fallback references. `assets/fonts` preserves these records and available original TTF data. The `Roboto-Regular` Unity Font object has no embedded TTF payload; its serialized metrics and texture reference remain in the object catalog. The TMP settings reference both a default font in sharedassets0 and fallback fonts in resources.

The renderer has a right-to-left flag and character-based layout code. That flag is not evidence of correct Arabic joining, Indic shaping, combining marks or Unicode bidi. Neither the eight installed language slots nor extracted font coverage proves support for every future locale. The feasibility matrix remains unverified until isolated packaged samples are checked on actual game surfaces. No fonts were substituted or generated here.

## Protected syntax and scene mechanics

`assets/preserve-exactly.jsonl` records every scalar in the 35 context databases, including keys, enums, branch outcomes, numbers, arrays and resource paths; all credits content is also marked preserve-exactly and excluded from translation. `text-database.original.json` supplies exact values for IDs, row order and all eight original language slots. The delivery adapter must append its identity without altering the original language prefix. UI/font/vector snapshots and every output file are hash-bound by the output manifest.

Main-table tokens include numbered formatting placeholders, `<b>` markup and `<RandomSurname>`, `<RandomSurname1>`, `<RandomSurname2>`, `<RandomAsianCop>`. Consumers replace the name tokens exactly. `StoryTextField` splits a non-narrating line at the first ASCII/fullwidth colon and formats the speaker label. Dropping the delimiter can index beyond the resulting split. Treat the speaker wording as visible text while preserving the structural separator and identity/reveal timing.

Text quests dispatch by `TextQuestAnswers` enum, not translated answer labels. Investigation `CorrectOrder`, arrest/offender arrays, interrogation `IsRight`/`PackIndex`, psycho-test GOOD/BAD identity and serial-killer frame/location indices must remain unchanged. The special-scene registry collects complete source prefix groups and their inspected consumers. Known cases include the recurring copcake joke, the deliberately misspelled INVEST0013 note and runtime name insertion. Registry entries are discovery evidence; full semantic/visual dependency review and actual locale adaptation decisions remain pending.

## Existing localization research

The [official Steam page](https://store.steampowered.com/app/443810/This_Is_the_Police/) and [publisher announcement](https://store.steampowered.com/news/posts/?appids=443810&enddate=1477665888&feed=steam_community_announcements) provide language context. The publisher announcement describes the French and Brazilian Portuguese releases. The installed slot array and runtime code, rather than a current storefront list alone, establish this build's mechanism.

An [Italian translation author's listing](https://www.gamestranslator.it/index.php?%2Fportal%2F=&page=122) describes copying Police_Data and selecting French; it also discloses untranslated portions. This is evidence of an existing slot-replacement approach, not proof of compatibility or completeness for this macOS build. No fan translation archive was installed, executed or used as a semantic translation source. No applicable official localization SDK/editor was established in this bounded search. Search results for other games' workshop guides were discarded.

## Reproduce and validate

Use Python 3.9, UnityPy 1.25.4, TypeTreeGeneratorAPI 0.0.10, the installed .NET 8 runtime and ilspycmd 9.1.0.7988 (check its actual version if replacing the temporary tool). Temporary tools are not durable project dependencies; retain these versions when recreating the environment. The script requires a new output directory and never overwrites prior evidence.

```sh
DOTNET_ROOT=/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec \
  /private/tmp/police-dotnet-tools/ilspycmd -p \
  -o /private/tmp/police-localization-code-NEW \
  '/Applications/This Is the Police.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll'

DOTNET_ROOT=/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec \
  /private/tmp/police-assets-env/bin/python scripts/prepare-localization-assets.py \
  --code /private/tmp/police-localization-code-NEW \
  --output '/Users/antonkrutov/Desktop/This is police/localization/assets-NEW'

/private/tmp/police-assets-env/bin/python scripts/validate-localization-assets.py \
  --assets '/Users/antonkrutov/Desktop/This is police/localization/assets'

/private/tmp/police-assets-env/bin/python scripts/index-localization-scenes.py
```

The validator checks every exported file hash, every installed file hash, complete binary equality of all eight TextDatabase slots against the installed object, equality with the prior English extraction, unique occurrence identity, and every contextual scalar's exact value. An optional `--candidate <jsonl>` validates complete ordered main-table translations, original identity/source, nonempty targets, duplicate-key consistency, token multiplicity and story separators. It is a structural check, not semantic acceptance or a game installer. Credits must remain unchanged and their translation table must be absent. Raster/vector replacement validation is outside this validator.

TypeTreeGeneratorAPI's generated MonoBehaviour header reads m_Script with incorrect byte order in this build. The exporter obtains the authoritative pointer directly from raw header bytes and corrects that field in exported trees. It does not write generated trees into the game. The special SerialKillerDatabase reader from the verified earlier extraction remains the source for that context snapshot. The generated SVGAsset reader also stalled with excessive allocation; the stopped attempt and execution version are preserved in `attempts/20261021-vector-parser`. The repaired exporter parses its bounded prefix and saves complete raw bytes instead. Existing raster exports were reused only after complete installation-identity equality, PNG integrity and source-dimension checks. Regression: future preparation must not call the unbounded generated SVGAsset reader.

The original extraction reconstructed the main database byte-for-byte and read synthetic UTF-8 back in memory. The subsequent authorized Russian probe also rebuilt and reopened the complete resource container: all 55,732 objects matched in the no-op, and only object 39290 changed in the nine-slot probe. Every original row/key/value in all eight slots remained exact. `probes/ru-20261021-02/evidence.json` records actual Unity loading of `RussianVNRevival` (1000), isolated profile selection and visible Cyrillic menu samples. U+2014 failed and was replaced by space; dialogue progression and language-picker persistence are still unverified. This bounded result is not full renderer acceptance.

`scripts/runtime-adapter` adds a serializable `RussianVNRevival` enum identity, maps its culture to Russian and keeps the English/Russian investigation family available. The static method-graph comparison covers 12,986 methods; only the two intended release methods change. The optional QA build additionally hooks `InputManager.Update` to a disposable bridge and must never ship. Existing Oculix smoke capture succeeded, but activated-game automation failed with `Mouse.init: Mouse not useable (blocked)`; CUA was used for the exact test bundle after that verified incompatibility. Pointer events were unreliable; a temporary game-thread callback bridge is being prepared. No owner browser was controlled.

`scripts/trace-ui-source.py` binds 2,178 logical text objects to hierarchy and controller fields; 2,090 have a direct serialized controller reference. The shared inventory combines the original 2,170 UI objects with eight supplemental world-space `TextMeshPro` objects. Incoming references to parent controller components, GameObjects and Transforms help locate initialization callers; they are candidate dataflow edges, not proof of assignment. The three generated-reader failures concern map coordinate calculators and the editor spreadsheet connector; their inspected class source contains no direct text-component fields. Unreferenced labels include minigame UI and several windows and remain pending source review. Original game text is not replaced by an assumed main-table-only inventory.

The follow-up `probes/ru-20261021-04/evidence.json` records a visually successful menu repair: a new, small SDF fallback supplies U+2014 while original font atlases remain untouched. The actual renderer uses top-origin glyph coordinates (`UV.y = 1 - (glyph.y + ...)/AtlasHeight`); the generator follows that convention and extends only the center of the source en-dash stroke, preserving its caps and distance values. Four loaded font clones and 274 text objects were used in this bounded run. The native settings callbacks initialized and displayed **Русский (VN Revival)**; merely showing the subgroup without initializing settings had produced an empty language field and is rejected as evidence. Actual pointer selection, persistence after picker changes, dialogue progression and the remaining font roles are pending. This QA-only font bridge is not a release implementation and must not ship. The in-game version overlay established build **1.1.3.0**. The task-owned process stopped and its isolated profile contains no campaign save.

Regression: regenerating the package must not recreate `text/credits.en.jsonl` or classify any CreditsDatabase scalar as translatable.

## Completed image text survey — 2026-10-21

See `review/text-image-audit/REPORT.md` and its hash-bound inventory. There are 108 assets with alphabetic text, including 86 ordinary-artwork assets; another 55 have numbers only. Thirty-three font atlases are counted separately. One raster cover remains ambiguous. These are historical technical content counts. All counted images are now excluded from translation by the owner; the active text-only asset list takes precedence.


## World-space inventory and current probe evidence

The original UI-only exporter missed eight world-space `TextMeshPro` objects.
`scripts/extract-additional-text-renderers.py` fills this verified export gap without
regenerating artwork. `scripts/localization_inventory.py` supplies one disjoint combined
inventory to source tracing and gap indexing. The canonical full exporter now includes
both TMP renderers and native `TextMesh` (none in this pinned installation). The asset
validator compares all eight supplemental serialized trees and byte sizes against the
original installation. Its full check also preserves all 90 input files, eight original
language slots, 50,494 context scalars and all exported artwork. Regression: the CD player's
`TextMeshPro` LCD and cassette labels must be discovered even when no corresponding
`TextMeshProUGUI` exists. Artwork exclusion does not exclude their separate logical text.

`probes/ru-20261021-05/evidence.json` adds native English/custom picker callbacks, saved
custom language restart persistence, bounded pixel-menu samples and actual SINTRO
Cyrillic paragraph wrapping with U+2014 followed by continued timed subtitle playback.
Interactive dialogue/choice progression, world-space font roles and final release font
integration remain pending. The QA process stopped; the disposable profile has no Save.xml.
The next compiled QA helper uses `TMP_Text` for font binding and restoration across both
renderers; it has not yet been runtime-tested and must not ship.

`review/ui-extra-source-candidates.json` retains 24 fixed logical UI occurrences;
`review/code-extra-source-candidates.json` retains four code-generated label templates.
Both are partial source candidates with null targets, not accepted final translation
inputs. The CD labels EJECT and PLAY require a seven-cell font/layout solution. Recorded
UI decisions distinguish overwritten mock text, upstream/caller checks, intentional
symbols and owner exclusions. Their count must never substitute for full source acceptance.


## Shared source extensions

The active source assignment list now includes the original 10,235 occurrences plus
47 retained logical UI fields and 15 code-display templates: 10,297 occurrences with
10,272 distinct keys. Retained developer UI is included rather than excluded on an
unproven reachability assumption. The code templates include the normal newspaper
fallback, CD LCD labels, version/score prefixes and developer display captions/statuses.
Raw connector protocol comparisons, IDs and external error payloads remain protected
runtime data; localization must act on the display layer only. All targets remain null.

`prepare-extra-text-sources.py` verifies included source fields and creates new
`text/extensions/ui-source.en.jsonl` and `code-source.en.jsonl` files. It publishes
`source-manifest.json` last. This is a logical manifest commit, not a multi-file
filesystem transaction: interrupted files may remain, but readers refuse them.
The real producer interruption test fails after the first write and proves that the
consumer rejects the incomplete directory; a separate positive control uses the
completed export. Hash checks reject subsequent changes to either source file.

The assignment writer and candidate validator consume all three shared inputs, reject
stale authoring inputs and protect every source/binding field except `target`.
Additional-source IDs cannot collide with main-table keys. Code runtime placeholders
are checked as protected tokens. Five main-table opening-credit IDs are pinned by
`review/intentional-source-preservation.json`; their custom-locale values must remain
exact English. These preserved occurrences are coverage, not authored translation.
The nine contract controls and four source-commit controls establish structural
boundaries only; they do not establish source completeness, translation quality,
renderer behavior or final release reinsertion.


## World-space renderer probe 06

`probes/ru-20261021-06/evidence.json` records actual `TextMeshPro` samples in the
native music-room CD display and cassette-cover title/artist. The LCD fallback keeps
the original 38.125-unit advance and fits each new glyph within one-unit margins.
The first LCD frame was blank and is not credited as glyph evidence; the later frame
shows the sample. The disposable CD caption updater was frozen, so this does not
prove translated playback/status progression. The cassette description object starts
inactive; its front-view screenshot does not prove description visibility/wrapping.

The original NothingYouCouldDo, GiveYouGlory and GloriaHallelujah fonts already fall
back to packaged MarckScript for all 66 Russian letters. Their primary-font glyph
counts alone incorrectly suggest missing Cyrillic. `review/ru-font-fallback-matrix.json`
records primary versus effective coverage for all 32 faces, including the current
pixel/LCD candidates. It does not infer locale reachability of standalone Asian fonts
or final-corpus coverage. No external handwritten font was downloaded or applied.
The next builder's `--music-samples` flag supplies synthetic record titles through the
native TextDatabase -> Vinyl -> CassetteTape path to verify the real handwritten face.

Use the exact app path from the run receipt for CUA binding. The historical QA clones
share a bundle identifier, so identifier-only lookup is ambiguous and is not a reason
to launch another copy. This run's initial observer timed out while the exact PID was
still alive; the same PID later initialized, with no repeated launch. The process has
now stopped. Its full isolated profile inventory records Settings.xml plus two Unity
Analytics cache files and no campaign save; all 90 original installation files are exact.
