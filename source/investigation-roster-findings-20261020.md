# Investigation-source discovery, 2026-10-20

Reviewer: current source-en author, gpt-6-astra/medium as recorded by the CLI
launcher. This is source discovery and drafting, not either editorial acceptance
layer and not independent review.

Read all 275 `investigation-source` candidate labels and their complete CLUE
fields: 92 labels beginning Mr./Ms./Mrs., plus 183 other labels. The latter
includes Miss Amber, already present as Chloe Amber. Recovered the truncated
INVEST0053_CLUE5 ending in a separate read. These counts explain the previous
93 honorific-bearing-source checkpoint; they do not imply an omitted witness.

## New named witnesses

- INVEST0014_WITNESS4/CLUE4: Adrian, a teenager distributing leaflets in a corn
  costume. Gender/pronouns unestablished. An exact-name corpus search also finds
  COP0043_NAME and CLIMAX1003_NAME Adrian Paunescu; no evidence establishes that
  these are the same person. Keep this witness case-scoped and separate.
- INVEST0015_WITNESS1/CLUE1: John Kaylis. CLUE4 calls the child a boy and uses
  he/him; CLUE3 also refers to Fiona's son with he. LOCATIONDESC1 names John
  Kaylis. Record male; he/him. Do not turn the child's account into a finding
  about who killed Fiona.
- INVEST0030_WITNESS1/CLUE1: Michael Song. DESC explicitly identifies an
  eleven-year-old boy; CLUE2 and CLUE5 attest he/him. Record male; he/him.
  Preserve the distinction between the child's account and forensic findings.

## Corrections to existing candidates

- gang0008-member2 Kester Athol: unknown pronouns contradict
  INVEST0043_CLUE3, which uses he repeatedly for Kester. The cited DESC alone
  did not establish pronouns. Change to gender unestablished; he/him.
- invest0009-witness2 Colin Marcus: INVEST0009_CLUE3 refers to the head
  physician with he, and CLUE2 names Colin as that physician.
  INVEST0009_LOCATIONDESC1 independently uses his with Colin's full name.
  Change to gender unestablished; he/him.
- invest0015-witness5 Peter Anduray: INVEST0015_CLUE3 uses he for Fiona's
  brother; CLUE5 names Peter as that brother. LOCATIONDESC1 independently
  uses his with Peter's full name. Change to gender unestablished; he/him.
- Do not turn pronoun evidence alone into an additional sex/gender assertion.
  The existing glossary's broader male/female assertions still require the
  promised factual reconciliation.
- Laslow Bodnar is not corrected from INVEST0009_CLUE3 alone: a janitor is
  described there, but the investigation concerns possible impersonation.
  Its attribution needs the case outcome/context, not role-name matching.

## Anonymous sources

Named occupational report sources are retained as case-scoped candidates.
Their labels are not evidence of gender or of one shared examiner across cases.
Coast Guard testimony uses we; Actors testimony concerns multiple actors;
Theater management is an organizational source with no established individual
speaker. Preserve those distinctions without inventing a head count.

The statements labelled Neighbors (INVEST0034_CLUE5) and Witnesses
(INVEST0047_CLUE5) are reported collective evidence. The former quotes men
shouting, not the neighbors saying the threat. Do not attribute the threat
to the neighbors or invent an individual neighbor/driver.

INVEST0043_CLUE1–3, INVEST0044_CLUE1–4, INVEST0053_CLUE1–5 and
INVEST0054_CLUE1–5 require informant attribution through the investigation/gang
progression. They contain first-person source speech even though their labels
look like topics. Do not manufacture four new people or merge them without
tracing the consumer. These are open roster dependencies.

Other object, camera, evidence and gang-operation topic labels in the read
family are not automatically speakers. Embedded participants and quoted speech
remain part of broader roster reconciliation, including Camargo, Bastos,
the bank-robbery catchphrases and the Hare Krishna victim.

## Further selection and consistency findings

- INVEST0008_CLUE5 names deprazikaps; preserve the source spelling if selected.
- INVEST0016_CLUE4 names de Vroom; an attribution/allegation in testimony is
  not proof that Bram committed the theft.
- INVEST0034_CLUE2 names the horse Snowhite; do not silently normalize it to
  Snow White. Whether to include the mount is still a selection decision.
- INVEST0043_DESC says Diamond Dog prison; CLUE1 says Diamond Dogs prison.
  Reconcile the actual location label and retain the observed variant.
- INVEST0053_CLUE2/3 and INVEST0054_CLUE2/3 contain meaningful animal masks,
  circus wordplay and named literary references. Record source context before
  later locale-specific rendering decisions; no target wording is authored here.
- INVEST0056_CLUE4 gives the owner's protective account, which conflicts with
  other clues. Preserve the claim/evidence distinction.

## Remaining coverage

This completes a read of this candidate family, not the complete investigation
corpus or full character roster. Remaining work includes descriptions, suspects,
location descriptions, gang consumers and informant identities, scenes, callers,
assignments/events, hearings, press questions and bonus-image text discovery.
No full glossary editorial layer has been completed.

## Reproduced gang dossier binding

Re-decompiled the pinned `Assembly-CSharp.dll` with ilspycmd/Decompiler
9.1.0.7988 and .NET runtime 8.0.31. Its SHA-256 remains
`cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6`.
Retained Gang.cs, GangMember.cs, GangInterrogation.cs, GenderTypes.cs and
StaticInvestigation.cs under source/evidence.

Gang.Initialize constructs members in database order with one-based Index.
GangInterrogation.Name selects the final list member; Gender reads gangData.Gender.
GenderTypes declares Male first (0), Female second (1). GangMember.NeedsInterrogation
restricts interrogation to the last member when HasInterrogation is true.
Therefore the five active dossier bindings are:

| Gang | Member | Name | Gender value | Age |
| --- | --- | --- | --- | --- |
| GANG0002 | 3 | Bruno Savini | 0 / Male | 18 |
| GANG0003 | 4 | Tanner Scott | 0 / Male | 15 |
| GANG0004 | 3 | Aaron Huber | 0 / Male | 31 |
| GANG0005 | 5 | Conall O'Toole | 0 / Male | 35 |
| GANG0006 | 5 | Henry Sand | 0 / Male | 50 |

This resolves the pending scope of the gender field. It must not be propagated
to every gang member or to default values on gangs without interrogation.
Conall's draft unknown statement is incorrect: the dossier establishes male,
and GANG0005_MEDICAL/ADDITIONAL explicitly use he/his and describe a man.
The complete GANG0005 medical/additional/confession fields and twelve
INTERQ0041–0052 question/answer pairs were read. His speech is volatile and
profane; sexuality allegations are not adopted as established identity facts.
The candidate correction is `Male; he/him. Volatile, profane interrogation speech.`

StaticInvestigation binds WITNESS and CLUE collections by investigation ID;
it does not itself bind the topic-labelled first-person testimony to an informant.
The four chain attributions above remain open. The class inventory also contains
RGInvestigation/RGInvestigationClue/RGInvestigationClueTexts: generated investigation
text is an explicit discovery gap until those consumers and RGIDatabase are read.
No generated-speaker completeness is claimed.
