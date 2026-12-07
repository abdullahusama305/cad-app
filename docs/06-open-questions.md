# Open questions

**Latest answers:** see the dated response and remaining questions at the end of
this file. Earlier rows are retained as history; Windows, native DWG, Phase 1
joists, and designation validation are now decided.

Append-only. This file is the loop that makes the spec converge instead of drift.

**Process:** questions accumulate as you review videos. Once a week send your
buddy the unanswered ones **as one batched list**. Ten questions in one message
get answered; one question a day gets ignored by week two.

Never delete a question — mark it answered and keep the answer beside it. The
answered ones become the most valuable content in the repo.

## Blocking — cannot design around these

| # | Question | Blocks | Source | Asked | Answer |
|---|---|---|---|---|---|
| Q1 | **Does the software choose the joist designation, or does the user?** If it solves against SJI load tables, that solver *is* the product and this is an engineering tool with engineering liability. If the user picks, it is a drafting/order tool. Completely different project. | Everything: scope, team, timeline, liability | — | — | |
| Q2 | **Is the plan the source of truth, or the joist list?** Does editing the BOM update the plan, or only plan → BOM? | Core architecture | — | — | |
| Q3 | ~~**Standalone app, or AutoCAD plugin?**~~ **Largely answered:** standalone app that *writes* DWG and can launch the CAD app (`Drawings Transfer to CAD software`, `Open CAD software automatically by default`). Still open: the **import** direction, and how much geometry it reads back. | Tech stack, week-one decision | `[V01-sample@4:26]` | — | partially answered from OCR |
| Q4 | **What is the anatomy of the mark string?** Sample: `1A2 7 @ 22'-2"`. Confirm mark / quantity / span, and what `1`, `A`, `2` each mean. | Domain model, identity strategy | `[V01-sample@0:00]` | — | |
| Q5 | **Which manufacturer's product range?** Vulcraft / Canam / New Millennium / agnostic? Each narrows or extends SJI differently. Narration says the incumbent is used by *"some of the big companies in US and Canada"*, so **Canada is in scope too** — CSSBI/CISC may apply alongside SJI. | Rules engine, library data | `[V01-sample@0:49]` | — | |
| Q6 | **Can we get the library files?** `Library Export` exists in General Information, and `Update` has `Bridging Types File Update`, `Hole File Update`, `Material File Update` — so the reference data is file-based and exportable. **Highest-value artifact in the project.** | `docs/05` entirely | `[V01-sample@3:28]` | — | |
| Q17 | **What is a `Division`?** A building, a phase, a shipment, or a billing unit? Lists, prints and transfers are all scoped by it, so it sits between `Order` and the physical items and changes identity and rollup logic everywhere. We did not predict this concept at all. | Domain model | `[V01-sample@3:54]` | — | |
| Q18 | **What is DESGO?** `Transfer to DESGO` and `Desgo (Joists/Bridging Bundles)…` feed something downstream. If it is the production/manufacturing system then Joist Modeler is the middle of a pipeline, not the end, and "done" means something different for us. | Scope, integration surface | `[V01-sample@3:32]` | — | |
| Q19 | ~~How much of the scope is deck vs joists?~~ **Answered in principle (narration):** the stated goal is software *"used to detail joist and deck"* — *"open web steel joist and metal deck"*. Both are in scope by intent. Still open: **relative size**, and whether v1 can defer deck (`docs/07`). | Scope, `docs/07` | `[V01-sample@1:07]` | — | partial |
| Q20 | **What does `ASD` / `Design` switch?** Narration confirms it is a *loading* setting locked into templates — *"the loading to be as per the ASD loads"* — alongside `Detailing Method = US` and `Mark to display = Erection`. Still open: what `Design` does differently, and whether anything is actually computed from it (`Q1`). | `Q1`, liability posture | `[V01-sample@2:40]` | — | partial |

## Non-blocking

| # | Question | Source | Asked | Answer |
|---|---|---|---|---|
| Q7 | ~~What are the three date fields?~~ **Answered from OCR:** `Project Starting Date`, `Date Sent for Approval`, `Date Sent for Use`, `Checking Date` — a four-date approval lifecycle. Remaining: are they manual or driven by workflow state? | `[V01-sample@2:42]` | — | answered |
| Q21 | What are the options for **`Accuracy of Joist Length`**? This is the joist-length rounding rule, and it is configurable per order — exactly the kind of number `docs/05` exists for. | `[V01-sample@2:42]` | — | |
| Q22 | Why is **`Exported Unit of Measure`** separate from the working unit? Who consumes the export in different units? | `[V01-sample@2:42]` | — | |
| Q23 | Seven party roles are captured (Customer, Architect, Engineer, Checker, Detailer, Detailing Office, Fabrication Plant). Do any of them drive routing/permissions, or are they print-only metadata? | `[V01-sample@2:42]` | — | |
| Q24 | What are **`Smart Sections…`**? The name suggests auto-generated sections — potentially a marquee feature worth matching or beating. | `[V01-sample@4:17]` | — | |
| Q25 | What do `Anchor clips calculation…` and `Bolts calculation…` compute? | `[V01-sample@2:39]` | — | |
| Q26 | What is `TJ label text` / the `TJ` prefix? Possibly related to `Mark to display`, which the narration says has an `Erection` option — so marks may render differently per audience (erection vs shop). | `[V01-sample@2:40]` | — | |
| Q28 | **What is the `Excel` BOM format exactly?** Narration promises the print format *"later"*. Every column is a domain attribute — chase the follow-up video, or just ask for a sample file. | `[V01-sample@4:03]` | — | |
| Q29 | The transfer dialog captures *"the stage of the project"*. Is there a formal project-stage state machine? | `[V01-sample@4:36]` | — | |
| Q27 | `Properties…` offers **`Send Trace by Email`** — is there a built-in support/diagnostics channel, and does it ship customer data? | `[V01-sample@3:20]` | — | |
| Q8 | What does `Boxes: 4` configure? | `[V01-sample@2:42]` | — | |
| Q9 | What are the other *Unit of Measure* options besides Imperial? Is metric real? | `[V01-sample@2:42]` | — | |
| Q10 | What does *Automatic Elevation Difference* do — sloped or stepped bearing? | `[V01-sample@2:42]` | — | |
| Q11 | ~~What is under `File > List`?~~ **ANSWERED (narration):** *"list is basically bill of materials… you can name the list as bill of material also"*, and the print format is *"kind of an Excel sheet"*. Sub-lists: joists bundles, bridging bundles, standard list, deck list. | `[V01-sample@3:30]` | — | **answered** |
| Q12 | ~~What does `Update` do?~~ **Answered from OCR:** it is *library maintenance*, not recalculation — `Import Data from BIM Software`, `Project Information Importation`, `Bridging Types / Hole / Material File Update`. Drop the "explicit recalculate" guess from `docs/07`. | `[V01-sample@3:28]` | — | answered |
| Q13 | What is `Administration` for — users, roles, company settings? Is this multi-user? | `[V01-sample@3:14]` | — | |
| Q14 | `File repair…` exists — how often do `.jm2` files actually corrupt? | `[V01-sample@3:14]` | — | |
| Q15 | ~~What is *Save as Template* for?~~ **Answered (narration):** it freezes project-level properties so they carry into every new job — explicitly `Detailing Method` (US), `Mark to display` (Erection), and loading (ASD). Remaining: the full set of properties a `.jmt` captures. | `[V01-sample@2:40]` | — | partial |
| Q16 | Is span centre-to-centre of bearing, clear, or out-to-out? | — | — | |

## Questions for your buddy that aren't about the software

Worth more than most feature questions, because they scope **our product**
rather than describe the incumbent. Ask these in the first conversation.

| # | Question | Why it matters |
|---|---|---|
| B1 | What are the five things about this software that annoy you most, and what do you do to work around them? | This is the wedge. Without it we ship a slower clone. |
| B2 | Walk me through the most repetitive thing you do in it. How long does it take? | Defines the one workflow that must be excellent, and the benchmark. |
| B3 | What does it cost per seat per year, and who pays? | Price ceiling, therefore the whole business case. |
| B4 | Who decides to buy at a firm — detailer, engineer, or principal? | Decides what it must *look* like to get bought. |
| B5 | What do you do outside this software to finish a job — Excel, by hand, another tool? | The gaps are far cheaper to win than the core. |
| B6 | How many firms do this work, and do you know people at them? | Distribution. A great tool with no route to buyers is a hobby. |
| B7 | Who carries the engineering responsibility for a joist selection today — the software vendor, your firm, or the EOR? | Decides whether we can ship a solver at all (see `Q1`). |
| B8 | If it vanished tomorrow, what would you actually lose? | Separates real requirements from habitual ones. |

## Engineer response and user decisions - 2026-09-21

Source: [ENG-01](../research/references/engineer-phase-1-response.md), the user's
Windows/native-DWG confirmations, and [the PDF sample review](12-sample-project-review.md).

| Earlier question | Answer / remaining detail |
|---|---|
| Q1 / Q20 | Phase 1 must select/validate designations using SJI, spans, and TL/LL inputs, with explicit non-standard retention. Exact load basis, tables and limits remain Q30. |
| Q2 | Changes within the app must update the BOM automatically. Editing direction from the list, and downstream AutoCAD round-trip behavior, remain unresolved. |
| Q3 | Our product is a Windows desktop app with native DWG export to AutoCAD. This does not imply an AutoCAD plug-in or require DWG import. |
| Q4 | Same applicable properties and notes share a piece mark; relevant changes create a different piece. Exact naming, exceptions and issued-mark policy remain Q31. |
| Q5 / Q6 | SJI-based and manufacturer-independent, with extensible reference data. Exact approved editions/data have not been supplied. |
| Q19 | Joist detailing is Phase 1; deck detailing is Phase 2. |
| Q28 | Excel output must follow the supplied BOM's structure/format. PDFs reveal fields and visual layout; original workbooks are still needed for precise template/formula fidelity. |
| Q16 / Q21 | Sample legend distinguishes C/C or clear and horizontal projection; signed-length examples are available. General span/rounding rules still need detail-specific confirmation. |
| Review responsibility | The joist detailing team will review and clarify intended behavior. |

### Remaining targeted questions

| ID | Question | Blocks |
|---|---|---|
| Q30 | Which SJI editions/errata, load basis, supported series, candidate-ranking and interpolation/boundary rules govern the first release? | Production designation selection/validation, not project/editor foundations. |
| Q31 | Provide the promised piece-marking video: equality fields, note comparison, prefixes/numbering, manual exceptions, issued revisions, split/merge behavior. | Final marking behavior. |
| Q32 | Are joist girders and all bridging schedules in Phase 1? The supplied BOMs contain these separate schemas. | Complete first-release boundary. |
| Q33 | Which AutoCAD version and DWG/template? Do final edits include model changes that must return to the BOM? | DWG acceptance and any round-trip workflow. |
| Q34 | Provide original Excel BOM/template and confirm which sample revision is the regression baseline. | Workbook fidelity and approved examples. |
| Q35 | Confirm detail-specific reference-length basis, horizontal/sloped conventions, rounding, signs, and geometry-to-detail propagation using worked examples. | Generalized geometry/rules beyond the observed samples. |
| Q36 | Which Windows versions/hardware, offline requirements, and concurrent editing needs? | Runtime/SDK deployment and collaboration scope. |

These questions are recorded for follow-up, not answered by inference. Review of
the remaining video details may resolve some before another engineer question batch.

### Selected archive review - 2026-09-21

All 19 recordings now have machine transcripts and reviewed overview frames;
complete behavior review is still pending. [Review scope](14-video-workflow-review.md).
The marking help page in V04 is present, but a worked mark/revision example
remains Q31. `[V04-intro@0:00]`

| ID | Question | Evidence / scope |
|---|---|---|
| Q37 | When editing axis spacing/running coordinates, which other axes and attached objects move? What precisely differs between Hidden and Invisible, including dimensions/export? Confirm alignment-reference selection order in a controlled example. | Controls/states are observed, effects are not fully verified. `[G01-grids@4:58]` `[G03-grids@3:15]` |
| Q38 | How do reference system, level, plan, division and shipping sequence relate in the team's jobs? Are any synonymous, or must they remain separate? | Distinct controls appear in Group Selection/division screens; casual narration is insufficient to merge fields. `[V02-intro@0:33]` `[V03-intro@3:56]` |
| Q39 | In the USA joist-properties form, what does F represent, what are its units/allowed values, and how does it affect end details and output? | Label visible in the help frame; meaning and calculation are unverified. V7 omits this field rather than inventing a rule. `[V04-intro@4:29]` |

### Sample Project 2 review — 2026-10-16

The new 31-clip set resolves several interaction questions. See the
[feature inventory and delivery status](17-sample-2-features.md). The recordings
are evidence, not automatic approval of a production engineering rule.

| ID | New evidence / remaining question | Blocks |
|---|---|---|
| Q31 — partially answered | Worked initial marking, a slope edit/undo and a note-change split followed by re-marking are now available. Joists/Girders, prefix/start number, level/2D orientation, replace-existing and regroup controls are visible. Do not request these same examples again. Remaining: exhaustive equality signature and note-order equivalence, selected/unselected regroup cases, issued-mark preservation and merge behavior. `[S2V30-sample2@1:25]` `[S2V30-sample2@2:08]` `[S2V31-sample2@0:22]` `[S2V31-sample2@2:16]` `[S2V31-sample2@2:39]` | Production grouping/revisions, beyond the demonstrated unissued split. |
| Q37 — partially answered | Running versus spacing, drawn endpoint changes, independent bubble jogs and last-selected alignment reference are shown/described. Remaining: keep-spacing/keep-running propagation, grid-to-member attachments, hidden/invisible export behavior and full group-alignment edge cases. V8 edits coordinates without moving other axes or members. `[S2V03-sample2@0:36]` `[S2V02-sample2@1:52]` `[S2V04-sample2@0:46]` | Propagation/alignment semantics beyond V8. |
| Q40 | Which AISC shape database edition/units and redistribution source should supply section autocomplete, flange widths and HSS geometry? The requested catalog is clear; the approved data is not supplied by a screen recording. `[S2V08-sample2@1:49]` `[S2V11-sample2@3:53]` | Catalog-derived dimensions and production section selector; manual section text remains available. |
| Q41 | When a shared smart section changes, should all assignments update immediately, require explicit reassignment, or depend on issue status? Narration describes propagation into the list; our revisioned library currently retains assigned versions. Confirm using one issued and one unissued example. `[S2V22-sample2@1:32]` `[S2V24-sample2@0:53]` | Automatic template propagation and revision audit policy. |
| Q42 — drafting baseline answered | Narrator explicitly calls equipment rectangles/tags/weights line work and describes the designer using their locations. Implement annotation-only behavior initially. If automatic distribution/checking is additionally required, confirm that scope and provide a worked load path; it is not established by this video. `[S2V27-sample2@0:10]` `[S2V27-sample2@2:30]` `[S2V27-sample2@4:48]` | Any future equipment-to-load calculations; annotation tools can proceed. |

Q30/Q35 remain open: particular seat depths, clearance, holes, signed extensions
and BCX examples are visible, but do not establish universal rules or approved
tables. `[S2V16-sample2@1:25]` `[S2V23-sample2@0:00]`

### V10 marking implementation — 2026-10-16

Q31's initial marking/note split is implemented with exact current properties and
a synthetic regression fixture; the earlier question history remains above.
The source's four-corner/level controls do not establish all spatial tie-breaks.
`[S2V30-sample2@1:59]` `[S2V31-sample2@2:39]`

| ID | Remaining question | Current implementation boundary |
|---|---|---|
| Q31 — drafting delivered | Confirm equality of reordered notes, equivalent template revisions, whitespace/case, additional fabrication fields, retained-label choice and issued split/merge history. | Exact ordered properties; explicit scope/regroup preview; no issued-revision audit. |
| Q43 | What coordinate/tag end determines scan order for uneven spans, overlapping levels and unplaced items? What is the row tolerance, if any? How do kept J/TJ numbers interact with start values during mixed-scope re-marking? | Midpoint Y then X, exact coordinates, plan-name ordering, stable-ID fallback and reserved numeric slots are labeled implementation choices. No fuzzy tolerance or level mapping is inferred. |

### V11 DWG implementation — 2026-10-16

Native DWG is implemented for pilot review; this does not close Q33.

| ID | Remaining input | Current implementation boundary |
|---|---|---|
| Q33 — pilot delivered | Target AutoCAD version, original DWG/title block/fonts, actual AUDIT/open/edit/save/reopen results, and whether AutoCAD edits must update the BOM. | 2013 default / 2018 option; simple original sheet, standard editable entities, explicit plan/grid selection. One-way export only. |
| Q37 — export-state choice | Confirm Hidden/Invisible output semantics and whether suppressed axes retain dimensions. | V11 choice: Hidden dashed, Invisible omitted; dimensions referencing either remain. This is not claimed as observed legacy behavior. |
| Q44 | Confirm dimension associativity and required model/paper annotation conventions, mark side/bars, note/detail schedules and customer plot setup. | Native editable dimensions have independent definition points. Moving a CAD grid does not move the dimension. Reference centerlines and a simple locked viewport only. |


### V12 implementation decisions — 2026-10-16

The user answered the scope/reference question with **“implement everything.”**
This authorizes girders/bridging and remaining workflows; it supplies no approved
numerical tables or engineering conventions. Do not ask again whether those
workflows are desired.

| Item | Delivered choice / still needed |
|---|---|
| Q30/Q40 | Import contract, exact-span service TL/LL checks, candidate provenance, nonstandard acknowledgement and descriptive shape selection implemented. Approved data/editions and complete design checks remain needed. |
| Q31 | Full issue snapshots and conservative historic mark reservation. Changed definitions receive unused marks; unchanged issued labels stay. Final equivalence/issued merge policy needs team acceptance. |
| Q32 | Manual girder supports and bridging categories/material/quantity/schedules implemented. Structural selection and fabrication rules are still absent. |
| Q37 | Explicit endpoint grid intersection+offset links, atomic propagation and explicit-reference grid-end/dimension alignment. Implicit links/keep-spacing semantics are not inferred. |
| Q42/Q44 | Equipment/opening/note annotations, joist chains/group bars, rotated/copied text, revision clouds and label offsets implemented. Customer standards and AutoCAD associativity remain open. |
| Q35/Q41 | No guessed end/slope/skew calculations or automatic shared-template rewrites. Manual revisioned assignments remain supported pending worked examples. |

See [V12 scope and verification](21-completion-workflows.md). Earlier status
sections above retain historical context.


### V13 implementation decisions — 2026-10-16

The request to implement remaining detailing features authorizes the software
workflows in [V13](22-detailing-tools.md). It does not provide numerical rules.

| Item | Delivered choice / still needed |
|---|---|
| Q35/Q41 | Condition codes and support-kind applicability are user supplied. Fixed revisions are default; follow-current is opt-in and revisions require impact preview. Issued snapshots stay fixed. Engineering condition selection, field dependencies, end geometry and exact legacy propagation conventions remain unknown. |
| Q37 | Exact translations, explicit column links and assembly copying are supported. Copies detach grids and remap included columns. Partial links, arbitrary-angle geometry and implicit dependency selection remain outside this implementation. |
| Q32/Q44 | Manual bridging plane/division, beam spacing dimensions, per-member label display/anchors/rotation/F2 movement and recorded-width edges implemented. These do not supply structural bridging or detailed section geometry. |
| Q44 | Model copies deliberately omit annotations; beam conversion requires explicit bearings and a joist prototype. No section/capacity inference. Customer acceptance of these interaction policies remains pending. |


### V14 implementation decisions — 2026-10-17

| Item | Delivered choice / still needed |
|---|---|
| Q2/Q4/Q17/Q43 | Plan records hold sheet metadata and a recorded elevation; elevation is excluded from geometric/fabrication calculations. Plan copy creates independent grid/member IDs. Final level/division hierarchy and grouping conventions still need acceptance. |
| Q34/Q44 | Live schedules and per-plan sheet overrides, plus complete DWG/XLSX/source packages, are implemented. Original title-block and workbook template fidelity, CAD associativity and print acceptance remain open. |
| Q35 | End schedules tabulate recorded properties only. No new cut-length, connection, skew or slope rule is inferred. |
| Note printing | Assigned historical revisions print on plan note schedules; optional current typical notes apply only when corresponding member types are present. This policy is an implementation choice, pending team review. |
| Deletion / package integrity | User-reviewed dependency deletion is undoable; issues remain immutable. Packages use new folders and staged writes, cancellation cleanup and SHA256 manifests. Windows power-failure and simultaneous-editor behavior remain unverified. |

See [V14 delivery record](23-plans-schedules-packages.md).


## V15 implementation choices — 2026-10-17

Quarter-turn rotations, horizontal/vertical reflection and joist end reversal
are exact plan-editing tools, not inferred slope/skew rules (Q35). Linked bridging
rows store explicit per-joist stations and user-entered material, plane, division
and quantity (Q32). No production spacing/sizing rule or top/bottom quantity
multiplier is inferred. Copying includes connected members and their linked
annotations; grid links require an explicit detach choice. See the
[V15 guide](24-assemblies-and-linked-bridging.md) for the implementation boundary.


### V16 implementation decisions — 2026-10-17

Girder records, marking, end/panel schedules and reference diagrams are now
implemented; see [V16](25-girder-detailing.md). This does not supply engineering rules.

| Item | Delivered choice / remaining evidence |
|---|---|
| Q31/Q32 | Exact recorded-property girder groups, conservative issued marks and shared joist/girder label reservations. Fixed assigned note revisions. Final manufacturer equality/merge conventions still need acceptance. |
| Q35/Q45 | **Q45:** What are the approved girder reference-span/end-extension, panel-point/load, depth/camber, chord/web, connection and fabrication conventions? V16 records explicit values. OAL adds reference span and signed extensions; the diagram is a span/depth rectangle, not a fabrication model. These choices do not resolve the engineering question. |
| Q44 | Native editable girder panel ticks, reference diagrams and a live schedule are exported. Customer layout, plotting and actual AutoCAD acceptance remain open. |

Attached bearing stations can populate an explicit panel proposal; they do not
automatically define a structural panel layout or calculate loads. No additional
scope approval is required to continue software work.


### V17 implementation decisions — 2026-10-18

Explicit member/free-point anchors, upright orthogonal leaders, split detail/sheet
bubbles, horizontal/vertical point dimensions and recorded joist end diagrams
are implemented. They are drafting choices, not recovered engineering rules.
Q35 still covers slope/skew/fabrication and final length conventions; Q44 still
covers customer symbols, sheets, associativity and plot standards. External sheet
references are recorded text, not checked document links. New native dimension
styles use explicit model sizes and extension visibility; AutoCAD regeneration
and plotting need target-host acceptance. See [V17](26-detail-annotations.md).

## V18 implementation choices (2026-10-18)

Canvas click placement, Alt free-point picks, square label grips and round reference
grips are implementation choices documented in [V18](27-canvas-detailing.md).
They do not settle Q35 engineering/detail rules or Q44 legacy symbol/gesture parity.
Final Windows pointer/DPI behavior and AutoCAD acceptance remain to be exercised.

## V20 update — Q35 geometry conventions

The user authorized reasonable assumptions. [V20](29-slope-skew-detailing.md)
implements explicit plan projection, signed numeric rise and decimal rounding
for slope/skew drafting. This partially addresses Q35 without claiming the legacy
manufacturer cut-length or seat-design algorithm. Worked fabrication and connection
examples, final shop precision and engineer acceptance remain open. Earlier
no-slope-calculation entries describe earlier builds.

## V21 seat/connection update — 2026-10-23

The user's instruction to use reasonable assumptions remains in effect. [V21](30-seat-connection-detailing.md) adds entered rectangular seats, bolt patterns/slots, fillet welds, quantity schedules and native connection diagrams. Published SJI 2020 reference depths cover only the documented and explicitly limited K/LH conditions. These are implementation choices; video evidence does not establish complete connection capacities, combined slope/skew/extension fabrication, manufacturer details or customer template acceptance. Full engineering and Windows/AutoCAD qualification remain open.

## V23 review follow-up — 2026-10-26

All 51 machine transcripts and 950 chronological sampled frames were inspected;
continuous audiovisual review and Windows parity remain unverified. The user
asked whether work could proceed without a Windows/AutoCAD setup. Existing authorization permits
continued development but does not constitute target-platform acceptance.

| ID | Remaining question or acceptance | Evidence / current boundary |
|---|---|---|
| Q-V23-1 | Custom dimension text replacement versus measured value: exact edit, grouping and export semantics? | Custom dimensions are narrated [S2V17-sample2@1:16]. Current point dimension text is a caption; do not claim override parity. |
| Q-V23-2 | Automatic bridging-dot counts and applicable manufacturer tables? | Joist-row editing [S2V16-sample2@1:30] and bridging settings [S2V17-sample2@2:30] do not establish all engineering rules. Current bridging remains specified/linked. |
| Q-V23-3 | Dedicated ellipse/line/reference-point behavior and snapping? | Reference/equipment drawing sequence [S2V27-sample2@2:30]. Current equipment rectangles and text do not establish full primitive-tool parity. |
| Q-V23-4 | Validate malformed/non-scalar published source fields before numerical use. | AISC raw capture retains `3-1.2`, `3-4/9` and composite gages; no scalar property is fabricated. See V23 independent-properties report. |
| Q-V23-5 | Windows 100/150/200% scaling, pointer/keyboard/zoom and AutoCAD audit/edit/save/reopen/plot acceptance. | Host lacks Windows/AutoCAD. Helpers are included; cross-build and LibreDWG checks cannot close these results. |

## V24 Sample Project 2 re-upload audit — 2026-10-27

The 31 archive members exactly match the earlier source hashes. The [updated inventory](33-sample2-feature-audit.md) separates 47 features and their current coverage; no newly supplied footage is claimed.

| ID | Remaining question / behavior | Evidence and implementation boundary |
|---|---|---|
| Q-V24-1 | Exact original grid linetype constants, dash phase and endpoint fitting? | Long/short strokes and solid jogs observed [S2V02-sample2@0:45] [S2V05-sample2@1:30]. V24 uses a documented visual calibration, not an extracted original setting. |
| Q-V24-2 | Axis table Keep Spacing/Keep Running, Ctrl+D naming and coincident-row rules? | Controls and duplicate hint visible [S2V05-sample2@1:30]. Dedicated table commands remain next-phase work. |
| Q-V24-3 | Which Item Offset angle/arc/target combinations are active for each object kind? | Several fields are disabled in the axis example [S2V18-sample2@0:15]. Their visibility alone does not establish a radial/conversion algorithm. |
| Q-V24-4 | Combined J/G marking, design-mark semantics, division/level ordering? | Controls visible [S2V30-sample2@1:45]. Current joist and girder markers are separate; plans use name ordering. |
| Q-V24-5 | Named DWG template blocks, xref-only transfer and each dimension/title-block option? | Transfer controls visible [S2V28-sample2@2:40]. Native DWG output exists; these original workflow details still need implementation/acceptance. |

## V25 interaction update — 2026-10-27

Q-V24-2 is implemented with documented choices: running/spacing propagation,
first-row spacing from the reference origin, signed offsets and unique `_n`
duplicate names. Original boundary/naming equivalence remains unconfirmed.
Controls and duplicate hint: [S2V05-sample2@1:30]; running/spacing narration:
[S2V03-sample2@0:36].

Q-V23-1 now has literal overrides for grid and point dimensions, distinct from
measurements/captions, with save/undo/DWG and Excel checks. Rich formatting, exact
legacy grouping and original editor layout remain unverified. Evidence:
[S2V17-sample2@1:15] [S2V17-sample2@1:16].

Configurable function keys now cover implemented commands [S2V02-sample2@0:55].
Original full command inventory and target Windows handling remain review items.
V25 does not close Q-V23-5 (Windows/DPI/AutoCAD acceptance), selected-reference
alignment/drag conventions, original equal-spacing text or group-arrow fidelity.
See [V25 behavior and choices](34-grid-dimension-interactions.md).

## V26 alignment/drafting update — 2026-10-27

Q-V23-3 now has standalone line/rectangle/ellipse/reference-dot entities and
canvas tools. Rectangle snapping, lines and persistent dots follow the demonstrated
sequence [S2V27-sample2@2:08] [S2V27-sample2@2:29] [S2V27-sample2@2:57].
Ellipse is named [S2V27-sample2@3:52], but two-corner construction, corner/center
grips, six-inch dot diameter, minimum screen radius and native donut representation
are implementation choices. Original ellipse variants, arbitrary primitive
intersections, clipboard flow and dot sizing remain open.

Last-selected alignment and confirmation are implemented [S2V04-sample2@1:42]
[S2V04-sample2@1:52] [S2V05-sample2@2:17]. Same-frame restrictions, box priority,
selection re-pick semantics and unshown rotated-frame extremes are documented
choices; exact cross-frame conventions remain unconfirmed. Grid text can move
away from its dimension line [S2V04-sample2@1:00].

Q-V24-3 advances with axis-to-construction offsets [S2V27-sample2@0:58]. General
angle/arc targets and full beam/joist conversions remain open. Construction-line
context offsets use explicit left/right from start to end and `_n` names; original
context/naming parity is not established. Q-V23-5 Windows/AutoCAD acceptance
remains pending. See [V26](35-alignment-drafting-tools.md) for behavior and evidence.


## V27 combined marking / template transfer — 2026-10-27

| ID | Remaining question | Current choice |
|---|---|---|
| Q-V27-1 | What does Use design marks map to, and is Division independent of sequence? The controls are visible [S2V30-sample2@1:45] but the mapping is not demonstrated. | Combined marker, J/G starts, four corners, regroup and elevation order implemented. Joist SequenceId/support DivisionId provide current scope. Unknown elevations warn; design marks remains disabled. |
| Q-V27-2 | What are the customer's actual title-block attribute tags, font dependencies and blank-page/single-file layout rules? Template controls are observed [S2V28-sample2@2:55]. | Static named DWG block import, native attributes, per-row overrides and profiles implemented. Synthetic template supplied; separate native DWG per row. Xref-only, grouped/above dimension options and exact original page organization remain unverified. |

V27 closes the combined-dialog portion of Q-V24-4 and the static template-import
portion of Q-V24-5. It does not close Windows UI/DPI or AutoCAD acceptance. See
[V27 evidence and test record](36-combined-marking-template-transfer.md).


## V28 additional pages / transfer options — 2026-10-27

| ID | Remaining question | Current choice |
|---|---|---|
| Q-V28-1 | Does “Transfer external references only” include title sheets, existing project underlays, or other reference types? The checkbox is visible but not demonstrated [S2V28-sample2@2:55]. | Transfer-only attached DWG overlays, copied unchanged with relative paths. Checkbox removes project geometry and retains page layouts. No project-canvas underlay display or nested dependency packaging. |
| Q-V28-2 | Does Show Plan Size mean model extents, paper outline or another indicator? Grouped/Above are visible but their exported entities are not inspected [S2V28-sample2@2:55]. | Explicit model-extents text; Grouped keeps native dimension text and Above detaches it. Exact original entities/placement remain unconfirmed. |
| Q-V28-3 | Are additional title boxes separate files or layouts, and how do Page #/Erec. # interact with divisions? Five additional pages are stated [S2V28-sample2@2:21] [S2V28-sample2@3:46]. | Blank native DWG page per selected TB row, editable numbering and template. No sections inferred from page titles. Original organization and customer template tags remain open. |

V28 implements these controls under the user's authorization to use explicit assumptions.
It advances Q-V27-2 without claiming exact legacy output semantics. Windows/DPI and
AutoCAD acceptance remain separate pending checks. See [V28 details](37-additional-pages-cad-options.md).
# V29 text and designation-bar questions (2026-10-28)

| ID | Evidence / unknown | Current handling |
|---|---|---|
| Q-V29-1 | Text Editor fields are visible [S2V12-sample2@2:12], but the full font/justification lists, default height and rich-text behavior are not demonstrated. | Four Windows fonts, nine attachment points and plain multiline text with uniform style. Defaults and bounds are explicit rebuild choices. |
| Q-V29-2 | Adjacent designation groups and horizontal/vertical arrows are visible [S2V17-sample2@0:42] [S2V17-sample2@1:10]. Exact arrow dimensions, singleton behavior, numeric-depth mode and independent run grips are not fully established. | Contiguous designation runs with calibrated arrows; `(1)` text for singletons. Multi-run selection moves as one chain; separate selections create separately movable bars. No inferred numeric depth. |
| Q-V29-3 | Copy/paste is narrated [S2V12-sample2@3:05]; cross-project framing clipboard behavior is not shown. | Independent text/primitives and plain text only. Live Windows clipboard/DPI and AutoCAD acceptance remain unrun. |

## V30 bridging questions (2026-10-29)

| ID | Evidence / unknown | Current handling |
|---|---|---|
| Q-V30-1 | H category and V-orientation controls are visible, but their geometry is not demonstrated [S2V17-sample2@2:50] [S2V18-sample2@1:15]. | Controls remain visible and disabled. X drawing uses explicitly entered half-height; no unshown H/V solver. |
| Q-V30-2 | Nine X codes/attachments are visible. A marking relationship is stated without its mapping [S2V18-sample2@1:01] [S2V18-sample2@1:12]. | Persist descriptive strings and workbook metadata. Do not infer weld/bolt details, capacity or joist mark changes. |
| Q-V30-3 | H2 tags, horizontal dashes, dotted uplift and X symbols are visible [S2V17-sample2@3:33] [S2V18-sample2@1:22]; exact constants, automatic tags and structural row calculations are unknown. | Calibrated shared patterns and editable symbol/text dimensions. Tag, material, quantity and stations are explicitly entered; automatic bridging dots/rows remain pending. |

See [V30 implementation and test guide](39-bridging-creation.md) for the exact choices and the updated remaining-work estimate.


## V32 condition and attachment choices — 2026-10-29

See [V32](42-conditions-reattachment.md) for the evidence and test boundaries.
The gallery now has 26 choices; wall/top and special conditions require explicit
centerline/face-gap/face-penetration reference selection. Mapping joist-on-girder
pictures to JoistGirder bearings and extending the 607 face-gap arithmetic to
606/606a/607a are documented interpretations, not recovered manufacturer rules.
Paired pictures apply to individual ends; they do not generate opposing members.
Attachment stations are entered from support start and initially reset to zero
when changing supports. New-face confirmation and compatibility validation prevent
silent reuse of an old support's assumed distance. Duplicate is a rebuild
convenience for separate names; it is not claimed as an original command.

At V32, remaining picture families included 608–611 and the 700-series girder/SP Girder
conditions [S2V19-sample2@1:55] [S2V19-sample2@1:58]. Edge/offset/formula and
rounding semantics remain open. Hole Type is explicitly excluded in narration
[S2V19-sample2@4:33] [S2V21-sample2@0:30] and is not a mandatory parity gap.
Windows/AutoCAD execution and customer/engineering acceptance remain unverified.

## V33 entered edge/girder choices — 2026-11-01

The expanded gallery now includes 608–616 and the visible 700-series/SP Girder
choices, with 66 total pictures. Additional fractional-second frames resolve the
rapid scroll [S2V19-sample2@1:53] [S2V19-sample2@1:54]. See the
[V33 guide](43-edge-girder-sections.md) for exact codes and inferred mappings.
Edge/Offset/TH/Type/Side/TH2 are entered records, included in piece identity,
reference labels and Excel. Their manufacturer formula, rounding, chord/plate
sizing and load meaning remain unresolved; no automatic calculation is inferred.
Named girder assignment supports fixed/following revisions and explicit face
bases. Free/grid girder ends record a bearing kind, without creating a new
physical beam/wall attachment. Linked columns are compatibility-checked.
These implemented workflows close the catalog/recording gap for the listed choices;
they do not establish full legacy fabrication behavior or engineering acceptance.

## V37 bridging reference boundary — 2026-11-02

The published SJI 100-2020 numeric row bands and top-chord spacing equations now support an explicit-property reference planner. Its equal intervals, uniform-bay restriction, both-chord horizontal representation and 60 ft automatic-layout limit are documented rebuild policies, not recovered video algorithms. The chord radius and its source must be entered; no material section property is inferred from a stock description. See [V37 implementation guide](47-bridging-reference-layout.md).

Still unresolved: original automatic material selection, H/V orientation geometry, full chord-area force and member strength calculations, erection zones, bottom-chord/uplift checks and anchorage/connection approval. Video X types remain evidenced separately. [S2V18-sample2@1:01] [S2V18-sample2@1:12]

## V38 implementation closure and retained evidence gaps

Automatic numbered re-marking, KCS/DLH uniform-load checks, exact normal bearing offsets, H/V drafting orientations and beam symbol choices are implemented; see [V38](48-phase-1-completion-pass.md). They must no longer be listed as entirely missing software. The original H result and V-button drawing effects are not demonstrated [S2V17-sample2@2:38] [S2V18-sample2@1:16]; the original stud-symbol dropdown is unopened [S2V11-sample2@3:49]. Those choices use explicit schematic policies. Concentrated loads and manufacturer connection design remain outside the uniform-load reference checks. Full customer-job acceptance and Windows/AutoCAD execution remain unverified.
