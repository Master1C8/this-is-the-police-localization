# Current candidate progress — 2026-10-20

The unaccepted working candidate now has 644 entries (22 additions, four revised
meanings). The protected canonical/production source remains the prior 622-entry
version. See investigation-roster-findings-20261020.md and its discovery receipt.
Both full editorial layers remain not-run. The historical checkpoint below is
preserved as prior evidence, not current candidate acceptance.

# This Is the Police — source glossary checkpoint

Status: owner-authorized website mirror of the current working source, not editor-accepted.

On October 20, 2026 the owner explicitly requested uploading the existing English glossary to the website. The 622-entry file was copied byte-for-byte into the canonical source path for the guarded publisher. This upload does not establish editorial acceptance or unlock the translation gate. Complete discovery and both clean editorial layers remain pending. Original preparation checkpoint: ../../game-drafts/this-is-the-police-glossary/glossary-checkpoint.json. Raw extracted source/evidence paths below refer to /Users/antonkrutov/Desktop/This is police/source, not this website directory.
Intended use: owner-selected standard localization. Source locale: English (`en`).
The owner requested a standalone canonical glossary; game rendering, translation,
publication and deployment are outside this phase.

## Pinned source

Installed GOG application: `/Applications/This Is the Police.app`.
The bundle version reports Unity `5.4.5f1`, not a verified game release number.
Use the installation hashes in `extracted/manifest.json` as the source identity.

- `resources.assets`: `79e8b1fb2158655ed4f221629e3c41c87d1a821ed842d98d470cada0449e7c9c`.
- `globalgamemanagers.assets`: `e09927b97087c7d41b215f1d1e98fe552bc115053b0f49382ae191ae3c9d6d75`.
- `Managed/Assembly-CSharp.dll`: `cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6`.

`TextDatabase`, resources path ID 39290, has 10,235 ordered records,
10,210 unique English keys and 134,537 whitespace-delimited English words.
All eight language strings were structurally consumed; only index zero, English,
was retained. The 25 repeated keys have identical English values; occurrences
remain separate. Runtime duplicate-key resolution is still to be traced.
English is the source; existing official translations are not semantic sources.

The extractor consumes every byte of TextDatabase and the custom SerialKillerData
reader. UnityPy 1.25.4 and TypeTreeGeneratorAPI 0.0.10 read the other database
structures with `check_read=True`. A repeat extraction matched all 38 output files
byte for byte. These checks establish extraction reproducibility, not editorial
coverage, complete asset discovery, reinsertion or runtime behavior.

The generated type reader failed on SerialKillerDatabase. A disposable field-order
probe consumed all 780 bytes and five records. Only then was its parser added to
`scripts/extract-glossary-evidence.py`. This follows the owner's test-first request.

## Owner decision and shared character rules

On October 20, 2026, the owner explicitly approved neutral wording for speakers
whose gender/pronouns cannot be established, retaining the unknown fact. The
question named Demi Grenier (SIDE0003) and applied to such cases generally.

Keep gender, attested pronouns and the neutral strategy distinct. Do not infer
any of them from a personal name, appearance, voice, job, relationship or stereotype.
Retain source honorifics and their local grammatical function; they are not a basis
for inventing further biographical facts. Use local explicit evidence when present.
Unknown cases use neutral reference under the recorded owner decision.
Maintain referents, participant number, agency and revelation timing.

`glossary-evidence.json` links every current draft entry to exact English keys or
EmployeeDatabase records. `witness-aliases.json` preserves the short witness labels
alongside their full names. The raw English corpus and extracted databases remain
in the canonical game folder, not in the website repository.

EmployeeDatabase path ID 39265 has 314 records. EmployeeData declares GenderTypes;
the enum is explicitly Male=0, Female=1. This supports the staff gender statements.
Individual pronoun claims have not been inferred from the enum. Staff records with
the same display name retain distinct IDs (notably the two Robert Trebor records).
Sandbox permits renaming; a renamed employee retains the underlying source record.

## Findings retained during drafting

- Tuula Gustafsson is referred to with `he` in CLIMAX0004_INFO. Do not infer gender
  from the given name. David Erb is referred to with `he` in CLIMAX0016_INFO.
- The original Dentist and Jordan Dawson are separate referents. SCENE1127–1137
  distinguishes the original killer from the copycat. SerialKillerWitnessText4 is
  an early male profile, not proof of the copycat's gender. SCENE1135–1136 and
  SCENE1144 establish Jordan's female reference. Preserve the reveal.
- SCENE0748 explicitly calls `copcake` a pun; retain its cop/cupcake function.
  Actual target-language renderings and meaningful name choices remain later work.
- INVEST0005_WITNESS5 says `Mrs. Patterson`, while INVEST0005_CLUE5 names
  `Thomas Patterson`. Preserve this source discrepancy; do not guess a correction.
- Short witness labels and full testimony names are retained together in the alias
  index; do not treat the short label as a separate character automatically.
- Witness-labelled fields include objects, footage and case notes. They are not
  automatically people. Only the 93 honorific-labelled witness sources have had
  their complete label/testimony texts read in the current drafting unit; the
  other witness-source fields still need full semantic classification.
- Three returning side-quest identities were merged based on continuing narratives:
  Ulrich Bieber (SIDE0015/16), Derek Allen (SIDE0021/22), Robert Devlin (SIDE0025/28).
  Kazuki Tamura links SIDE0006 and INVEST0013_WITNESS4. Other name collisions are
  not silently merged, including the two Henry Sand contexts and the Bishop roles.
- Do not apply GangDatabase.Gender to every gang member: GangMember.IsLast and
  NeedsInterrogation restrict who is interrogated. The exact Gender consumer still
  needs to be fully reconciled. Current gang facts cite English text instead.

Supporting community research, subordinate to this installation:
[Martin Stett](https://this-is-the-police.fandom.com/wiki/Martin_Stett),
[Ethan Palmer](https://this-is-the-police.fandom.com/wiki/Ethan_Palmer).
Their short identity/gender claims support the current corresponding entries;
sequel information was not imported. Emma's current term remains the source name
Emma rather than importing an unverified surname from a community page.

## Exact remaining work

1. Finish roster discovery against the complete source: all scene-prefix variants,
   unlabelled narrative speakers, callers and quoted incident participants,
   non-honorific witness sources, gang interrogation/torture speakers, special
   assignments/events, hearings, press questions, and any relevant bonus-image text.
   `speaker-candidates.json` is only a candidate index, not accepted roster coverage.
2. Expand the remaining names/locations/mechanics selected from those readings.
   Check aliases and same-name identities across all families. Do not assume the
   622-entry count establishes completeness or a required final size.
3. Reconcile every current factual assertion, including main-speaker pronouns,
   against its complete evidence. Current drafting decisions are not review receipts.
4. Conduct the two required full editorial layers, each with an all-entry fidelity
   read and a distinct English-language read. Both layers are currently pending.
   No independent review has occurred; author reviews must be labelled self-review.
5. The owner-requested current working source has now been mirrored to production
   through the guarded publisher; see glossary-publication.json. This is not editorial
   acceptance. Complete the remaining preparation and reviews before locale work.
   Subsequent protected source changes/publication retain the existing authorization,
   impact-assessment, exact-diff and backup safeguards.

Do not start locale glossary translation or present this draft as ready.

## Context and usage

The recorded request snapshot at 2026-10-20T14:19:17.018Z had 202,625 input tokens
(200,704 cached), 2,109 output tokens (761 reasoning), 204,734 total. This is one
mixed-context request, not task usage or a charge. The standalone-glossary usage
baseline was unavailable in a bounded journal-tail read; no phase total is claimed.
The current context exceeds the review protocol's approximate 80,000-input planning
ceiling. Resume editorial work in a fresh bounded context with this checkpoint,
the current draft and required focused instructions; do not reload the card history.
The reporting/checkpoint tail is not measured by that snapshot.

## Source review evidence correction

The first80-entry source review is recorded in `glossary-source-review/layer1-complete.json`.
SCENE0830 does not evidence Ethan Palmer pronouns: Palmer is speaking about Jack.
SCENE0973 names Palmer and SCENE0976 refers back to him as he. The corrected
evidence supports the unchanged canonical meaning; no protected source content
or published glossary was changed. Supplemental mechanic and relationship
context is pinned in `glossary-source-review/supplemental-evidence-01.json`.
This author self-review is not an independent review or complete game-source gate.
