> Current revision: [V41 engineer feedback](60-engineer-feedback-revision.md); automated verification passed (1,413 regression checks, 95 native DWGs and 49 workbooks). The historical milestone rows below describe earlier increments; their old percentage estimate is superseded. V40 also adds entered deck schedules and labels beyond the original Phase 1 baseline.

# Implementation backlog and current build

Updated 2026-11-11. Product authority remains the [Phase 1 baseline](11-phase-1-requirements.md), expanded by the user's request to implement the supplied video workflows.
Current revision: [V41 engineer feedback](60-engineer-feedback-revision.md). Its automated verification passed (1,413 regression checks, 95 native DWGs and 49 workbooks). The current checks, including retained expanded workflows, are recorded in [the V41 verification report](../outputs/v41-verification/final-verification-summary.json). The [Phase 1 acceptance checklist](41-phase-1-acceptance.md) maps the baseline requirements to implementation and remaining evidence; the V40 inventory records the additional workflows and their limits.

This describes our implementation and proposed delivery order. The
[video review](14-video-workflow-review.md) tracks legacy observations separately.
The [Sample 2 feature survey](17-sample-2-features.md) covers the 31 newly supplied
recordings and the V8 drawing-setup increment.
The [V9 delivery record](18-bulk-editing-and-repeated-placement.md) covers bulk
editing, repeated beams and exact joist runs.
The [V10 delivery record](19-automatic-piece-marking.md) covers automatic marking,
change tracking and the demonstrated note-driven re-marking workflow.
The [V11 record](20-native-dwg-export.md) covers native DWG export and a weighted
historical remaining-work estimate. The [V12 record](21-completion-workflows.md)
records the prior increment. [V13 detailing tools](22-detailing-tools.md) and
[V14 plans/schedules/packages](23-plans-schedules-packages.md) and
[V15 assemblies/bridging](24-assemblies-and-linked-bridging.md) and
[V16 girder detailing](25-girder-detailing.md) and
[V17 detail annotations](26-detail-annotations.md) cover earlier deliveries.
V18–V33 records cover subsequent work; a percentage is not acceptance.

## Current increment

V41 implements the engineer-requested fixed drawing presentation, designation casing, condition-specific gallery pictures, compact source-style dialogs/Notes Library, and clean reference BOM/print output. See [the V41 evidence and delivery record](60-engineer-feedback-revision.md). **1,413 regression checks, 95 native DWGs and 49 workbook checks pass.** The Notes editor hides internal revisions: edits follow current member assignments atomically while historical definitions and issue snapshots remain retained. Full audit workbooks preserve revision information. Open **? (Help) → Sample studies** for examples.

The retained V40 increment adds mixed selection and clipboard, linked/continued dimensions and creation preferences, circular and continuous drafting, curved supports, beam continuation/splitting, support elevations, level-specific display, deck takeoff and bundle schedules, libraries, templates and reviewed DWG import. The expanded video audit found omissions beyond V39's earlier baseline closeout. The [V40 inventory](59-video-feature-completion.md) distinguishes implemented equivalents from unsupported or unrecovered original behavior. Windows, AutoCAD and team acceptance remain open. The rows below record earlier increments and are historical, not a list of current omissions.

The repository contains a .NET 10 domain library, a platform-independent workspace
layer, a WPF Windows prototype, and a regression runner. WPF is the
initial shell; the native DWG adapter uses pinned ACadSharp 3.8.0 for pilot delivery.
Target AutoCAD interoperability and final output-template acceptance remain pending.

| Delivered code | Scope and verification |
|---|---|
| Edge and girder sections (V33) | 66 gallery choices; entered Edge/Offset/TH fields; named girder sections per end/in batches; fixed/following revisions, compatibility, undo, marking, native labels and raw/resolved Excel fields. Schema 19. Complete fabrication/formula rules remain open; see [V33](43-edge-girder-sections.md). |
| Conditions and reattachment (V32) | 26 supported gallery choices, explicit wall/special dimension bases, independent duplication/picture revisions, editable joist supports/stations, compatibility and face confirmation, atomic length/skew/BOM updates and global beam X/Y. Schema 18; see [V32](42-conditions-reattachment.md). |
| Smart sections and attachments (V31) | Seven supported picture families, source-style K/LH library, filtered per-end picture assignment, explicit column-face conversion, fixed/following revisions, native end labels, raw/resolved workbook fields and combined beam endpoint editing. Schema 17; complete catalogs and source formulas remain open. See [V31](40-smart-sections-attachments.md). |
| Bridging drawing workflow (V30) | Compact creation/type dialogs, explicit material and row placement, horizontal/uplift patterns, X symbols, optional links, editable row/tag grips, schema 16 and DWG/workbook fields. Automatic structural sizing and type-to-mark rules remain. See [V30](39-bridging-creation.md). |
| Slope/skew drafting geometry (V20) | Numeric bearing rise, true reference-line lengths, support-derived skew, optional seat-run/width offsets, skew station runs, reverse/mirror behavior, schema 9 and DWG/XLSX traceability. 360 regression checks pass; manufacturer fabrication/connection rules remain. See [V20](29-slope-skew-detailing.md). |
| Published reference checks and standard seats (V19) | 6,158 K/LH ASD rows, explicit published-span mapping, self-weight and deflection inputs, adjacent-span interpolation, depth-limited batch candidates, standard non-sloping seat-depth preview and optional Excel traceability. See [V19](28-reference-backed-detailing.md). Full structural rules and project acceptance remain. |
| Canvas detailing (V18) | Click placement with live previews/repeat, member endpoint/midpoint snaps, Alt free points, detail selection/context actions, label and reference grips, cancellation/stale guards and single-operation undo. Core checks pass; real Windows input and AutoCAD acceptance remain. See [V18](27-canvas-detailing.md). |
| Detail annotations (V17) | Linked/free multiline leaders, detail/sheet bubbles, horizontal/vertical point dimensions, recorded joist end diagrams, copy/remap/detach and physical anchors through end reversal. Native dimension text sizing/extension lines corrected; optional Detail References workbook sheet. Tests and independent output checks pass; Windows/AutoCAD acceptance and pointer-driven annotation placement remain. |
| Girder detailing (V16) | Recorded depth, ends, unique panel stations and optional TL/LL kips; fixed note revisions; exact marking/re-marking, issued reservations and shared joist/girder mark namespace. Live girder schedule/reference diagrams, two optional Excel sheets and archive output. Copy invalidation, old schema migration and export checks pass. Reference diagrams are not fabricated chord/web/connection details; structural rules and Windows/AutoCAD acceptance remain. |
| Video-referenced interface | Classic ten-menu shell, two compact toolbar rows, full black canvas with grids/supports/placed joists, yellow dimensions, magenta joists and white marks. Axes, lists and libraries open in reusable floating windows. Joist properties have general fields, left/right end groups and an original center schematic. Reviewed sources and differences are recorded in [frame comparison](16-ui-frame-parity.md). Windows rendering remains unverified. |
| Project information | Editable header, project parties, four dates, fabrication plant, grade, paint and recorded loading basis; undo/redo and additive JSON persistence. These fields do not perform SJI validation or load calculations. |
| Offset workflow | Count/distance/auto-mark/prefix/suffix, ascending or descending names independently of geometric direction, and click-side placement after OK. V8 adds right-click access, single literal names and A–Z letter runs alongside numeric names. Overflow, out-of-range sequences and duplicates reject transactionally. Canceling before placement adds no axes. |
| Sample 2 drawing setup (V8) | Dedicated editable X/Y axis table; running coordinates relative to the system origin; Ctrl+Shift endpoint stretching; independent persisted bubble jogs with F4 mode; zoom-scaled bubbles; first/last grid dimension chains; repeated click-to-place columns with automatic C names. The partial grid study reproduces eight observed spacings totaling 66′-4″. Undo/redo, rollback, old JSON defaults and save/reopen pass core checks. WPF interactions await Windows review. |
| Bulk editing and repeated placement (V9) | Canvas Ctrl-click/rectangle selection and extended table selection; checked-field support/joist bulk edits, explicit current note/end-template assignments, retained unselected properties and atomic validation/undo. Repeated snapped beam drawing with unused B names; count/spacing joist runs on parallel axis-aligned bearing supports; exact-distance attachments; copy an existing joist's properties; distinct temporary marks and immediate BOM update. Core checks pass; Windows interaction/visual review remains pending. |
| Exact dimensions | Architectural/decimal feet and inches, signed extensions, explicit display rounding. Precision loss throws instead of silently rounding. Fractions accept power-of-two denominators through 1024. This grammar is an implementation choice, not the final shop rounding policy. |
| Automatic marking (V10) | Exact recorded-property groups, J/TJ prefixes/counters, four scan corners, all/plan/selected scopes, reserved retained labels, explicit retained-group reuse, old/new preview, one-step undo and saved assignment fingerprints. Changes retain draft labels and flag re-marking; the synthetic fixture reproduces the 18-piece eight-to-nine-group note split. V12 adds issue archives/reserved labels; exhaustive engineering equality remains pending. |
| Joist data | Stable instance ID, plan/sequence, explicit mark, designation, reference basis/length, left/right details, slope description, note code/revision and optional support attachments. V12 records TL/LL and includes loads in piece identity. Further fabrication equality rules still need review. |
| Live BOM | Aggregate assigned marks by plan and sequence; keep conflicting draft definitions on separate rows and block their export. Stale automatic and explicitly temporary marks also require re-marking. Note order is compared conservatively; final equivalence rules await Q31. |
| Editing | Add/edit/delete one joist, undo/redo; parse and validate before commit. Rejected edits leave data and history unchanged. |
| Persistence | Versioned JSON, validation and same-directory temporary file before replacing the target. Save/reopen and saved-state tracking tested. Power-failure recovery and concurrent writers remain untested. |
| Grid/reference-system editor | Stable systems/axes; exact X/Y coordinates and extents; repeated positive/negative offsets; explicit generated names; running/spacing display; bubbles and Visible/Hidden/Invisible states; preview; undo/redo and persistence. Selected G01/G03 numeric examples reconcile. V12 adds explicit grid-to-support links and atomic propagation. Implicit attachment and final Hidden/Invisible semantics remain open. |
| CAD interaction foundation | Cursor-centered wheel zoom, middle-mouse or Space+left pan, double-middle zoom extents, linked canvas/table selection, X/Y/visible filtering, scale-independent axis/intersection snaps, persisted axis-to-axis dimensions and draggable labels. Coordinate snapping and dimension display use saved project settings. View transforms are transient. |
| Supports and placement foundation | Plan-scoped beams, concrete walls and columns with exact endpoints and optional section/thickness/rotation data; normalized support stations; joist placement and model-derived plan reference length; support moves recalculate attached joists and BOM in one undoable edit. V20 adds diagonal plan geometry with a documented decimal precision assumption; manufacturer cut/connection rules remain open. |
| Native DWG pilot | V11 writes 2013/2018 binary DWG with editable reference geometry/text/dimensions, project layers and a locked scaled layout. Explicit plan/grid scope, mark/omission/fit preflight and atomic verified output. No customer template/import/synchronization; AutoCAD acceptance pending. See [V11](20-native-dwg-export.md). |
| Excel BOM foundation | Dependency-free real `.xlsx` with all projected marks, numeric quantities, exact displayed lengths, notes, plan/sequence allocations, filters, frozen headers and print setup. The Charlotte export has 18 data rows totaling 91. Final customer layout/formula fidelity remains blocked on Q34. |
| Project CAD settings | Persisted exact scale ratio, sheet size/orientation, workspace background, minor/major grid, grid/object snaps, ortho/polar, dimension precision, plot toggles and required layer definitions. Viewports consume colors, object-snap and precision settings. Proposed defaults trace to the [supplied settings specification map](../research/references/general-settings-proposal.md), not to structural rules. |
| Revisioned note library | Unique project note codes, typed current/historical revisions, compatible joist assignment, unresolved imported-note status and deletion guards. The earlier explicit revision API retains exact assignment revisions; V41’s simple current-library editor follows edited current assignments while retaining historical definitions. The explicit full audit Excel workbook includes the separate revisioned note-library sheet; normal V41 lists print applicable descriptions without revision columns. V14 adds placed live schedules with assigned revisions and optional current typical notes. |
| Revisioned end-detail library | Project-owned current/historical templates for the modeled extension, detail type, clearance, bearing depth, hole and BCX values; exact left/right assignment; unresolved-import status; assigned-revision deletion guard; and stale-reference rejection. A manual end edit clears its template reference. Excel includes a separate end-detail-library sheet. V13 adds condition codes/support applicability and opt-in follow-current revisions. Edge/offset fields, structural calculations, automatic condition selection and approved rounding remain open. |
| Recovery and templates | Atomic recovery checkpoints are separate from project files; configurable user enable/confirm/interval preferences; startup/manual recovery; successful save and explicit discard cleanup. Settings-only project templates are versioned and atomically saved. Crash/process-kill behavior still needs a Windows test. |
| Windows workspace | New/open/save/save-as, settings templates, user preferences/recovery, Excel BOM export, revisioned notes, interactive grid and placement viewports, CAD demo, Charlotte sample, plan filter, support/joist properties, live BOM, keyboard commands, shared undo/redo and unsaved-change prompt. Fatal startup/UI errors produce a visible message and local diagnostic log. C#/XAML compiled on macOS; Windows execution and visual review remain outstanding. |
| Reference catalog (V12) | Imported reviewed exact-span uniform TL/LL rows and descriptive steel shapes; candidate source stamps and nonstandard acknowledgement with expiry. Missing production data stays unavailable. Full design/bridging/end/slope checks are not inferred. |
| Issue archives (V12) | Full snapshots, export of archived projects, object/metadata comparison, issued-mark reservation and conflicts in BOM/DWG. History survives undo. |
| Assembly detailing (V15) | Exact quarter-turn rotations and horizontal/vertical mirrors, connected-member expansion, linked-annotation copies, reversible joist ends, repeated linked bridging rows with editable per-member stations, live DWG/XLSX coordinates and schema 5. Structural sizing and arbitrary-angle assembly rotations remain pending. |
| Delivery workflows (V14) | Plan/sheet records and overrides, atomic rename/copy/delete, independent cloned grids, deletion dependency previews, live note/end/joist schedules, complete multi-plan DWG/XLSX/source packages with cancellation and manifest. Schema 4 and conditional Plan Register workbook sheet. |
| Detailing (V13) | Move/copy/offset preview, beam-to-joist runs from explicit properties, condition gallery/applicability, opt-in shared revisions, column links, member display/F2 dragging, beam dimensions and bridging plane/division. Schema 3; see the V13 guide for boundaries and verification. |
| Detailing (V12) | Linked joist dimensions/group bars, equipment/opening rectangles, notes, rotated/copied text, revision clouds, label offsets and grid alignment. Manual bridging schedules and girder supports; nine Excel sheets. |

The Charlotte sample contains **18 observed marks / 91 instances**, with plan
totals **37 / 42 / 12**, generated from the reviewed research fixture. Unknown end
fields and reference basis remain unknown. It is not a complete CAD model or an
approved engineering example.

**600 regression checks passed in V31.** They cover sample quantities/lengths, exact
arithmetic, note-sensitive conflicts, optional fields, transactional editing,
grid coordinates/offsets/states, attached grid dimensions, cascading deletion,
support attachment/propagation, XLSX structure and quantity reconciliation,
revisioned note and end-detail assignment, CAD settings/templates, autosave recovery/preferences,
project information/dates, descending/numeric/literal/letter axis names, starter drawings,
Sample 2 chains, bubble annotations versus geometry, origin-relative axis table edits,
column auto-naming/duplicate positions,
bulk support/joist edits, whole/partial shared-mark conflicts, exact joist runs,
copied revisions, run bounds/overlap rejection, station persistence and support moves,
mark grouping/splits/merges, scan corners, numeric collisions, scoped regrouping,
stale assignment/export protection, undo/redo, JSON/disk persistence and
missing-reference status, plus native DWG geometry, dimension edit/read-back, units, layers,
plan isolation, export guards and sheet scale. V12 also checks catalog boundaries/provenance, issue history, grid-linked member
propagation, annotation/copy/cloud/rotation export, alignment and schedules. They
do not certify structural adequacy or Windows/AutoCAD interoperability.

## Delivery order

| ID | Work | Acceptance | Dependencies |
|---|---|---|---|
| B01 | Windows prototype and frame review | Run the packaged capture command; compare source frames with actual WPF captures. Open sample, edit/split explicit mark, undo/redo, save/reopen without lost fields or UI failures. | Windows host; [review procedure](15-windows-preview.md), [frame record](16-ui-frame-parity.md). |
| B02 | Native DWG pilot — V11 export implemented | Library read-back checks pass. Still open/edit/save/reopen genuine DWG in target AutoCAD; verify units, editable entities/layers, 24×36 sheet and 1:96 viewport. | Q33 AutoCAD/template; pilot adapter and bundled MIT notice implemented. [ADR-001](decisions/ADR-001-windows-native-dwg.md). |
| B03 | Reference systems and grids — V8 increment implemented | Exact coordinates, repeated offsets, stable IDs, dedicated table, movable bubbles/extents, selected-range dimension chains, preview, undo/reopen. Core acceptance passes; Windows interaction review remains. | Unresolved keep-spacing/keep-running, group alignment and attached-object effects are Q37. |
| B04 | CAD interaction — foundation implemented | Pan/zoom/extents, selection/filtering, snaps, persisted grid dimensions and movable labels are implemented. Windows interaction and large-model performance remain acceptance gates. | B02 still informs the production renderer choice; domain IDs remain independent. |
| B05 | Supports and joist placement — V9 increment implemented | Beam/wall/column CRUD, repeated beam drawing, exact stations and count/spacing runs, bulk updates, support-move propagation and live BOM pass core acceptance. V12 adds explicit grid links and imported descriptive sections. V13 adds column-to-beam links, exact move/copy/offset and beam-to-joist runs. V20 adds explicit slope/skew drafting geometry and angled bearing stations. Windows interaction and production end conventions remain. | Q35 attachment/end conventions; approved AISC section data when used. |
| B06 | Detail/note libraries — foundations implemented | Revisioned typed note CRUD and joist assignment plus revisioned end-detail template CRUD and explicit left/right assignment pass core acceptance. Historical assignments are retained, unresolved imports are visible, assigned revisions cannot be deleted, and Excel carries both libraries. V14 adds live schedule placement. Additional smart-section fields, automatic selection, structural computations and engineer-approved invalidation/rounding rules remain. | Worked examples and source/version rules, Q30/Q35. |
| B07 | Automatic marking — V10 drafting workflow implemented | Exact current-property grouping, prefix/order, split/merge, explicit tie classification, scoped regrouping and change/re-mark workflow pass regression checks. Remaining: complete equality policy, levels/divisions and Windows review; V12 adds conservative issued-mark history. | Q31/Q38/Q43 remaining cases; approved fabrication fields. |
| B08 | Reference checks — V19 published K/LH ASD screening | Published 2020 reference included with explicit assumptions; project adoption and broader rules still needed; span/load inputs; candidates/reasons; normal/boundary/outside/missing/special cases; explicit nonstandard retention. | Q30 editions/errata and rules. No guessed `24K4` span limit. |
| B09 | Excel BOM — provisional workbook implemented | Real XLSX fields, notes, exact lengths, plan/sequence quantities, filters and basic print settings are implemented; Charlotte totals reconcile. Match template formulas, pagination and final formatting after an original is supplied. | Q34 original workbook/template. PDFs establish visible output only. |
| B10 | Complete joist deliverables | Charlotte reconciliation, then Washington/Wisconsin edge cases and all agreed schedules/DWG handoff. | Q32 bridging/girder scope; B02–B09. |
| B11 | Windows pilot — recovery foundation implemented | Configurable atomic recovery checkpoints, startup/manual recovery, settings templates and startup diagnostics are implemented. Installer/signing, crash test, hardware/OS support, performance and a completed team-reviewed job remain. | Q36 and successful application/DWG acceptance. |

B02 now supplies genuine sample DWGs and a packaged export command. AutoCAD
acceptance and customer template work remain the next integration gate.

## Next inputs from the engineers

Foundations can proceed. The next useful inputs are concrete examples/originals:

1. **Marking equality/revision cases:** Sample 2 now supplies initial marking,
   a slope edit/undo and a note-driven split/re-mark. Still needed: exhaustive
   equality fields, note-order equivalence, merge behavior and issued revisions.
   Q31; `[S2V30-sample2@1:25]` `[S2V31-sample2@0:22]` `[S2V31-sample2@2:16]`.
2. **Approved references and check matrix:** SJI edition/errata/series, load units,
   span basis, selection/ranking, valid/boundary/invalid/special expected answers.
   Q30.
3. **Original DWG and XLSX for one sample:** AutoCAD version, title block/fonts,
   entity editability, workbook formulas/print settings; whether AutoCAD geometry
   changes must return to our BOM. Q33/Q34. Native DWG is already fixed.
4. **Worked left/right end details, including a slope:** reference dimension,
   signs, projection/cut length, clearance/seat/hole/BCX, calculation precision and
   display rounding. Q35.
5. **Engineering examples/environment:** user requested girders/bridging too;
   manual records/schedules are implemented. Approved design rules, Windows version,
   typical size, offline and concurrent editing remain Q32/Q36.
6. **Newly exposed data/behavior:** approved AISC catalog and shared-section
   update policy. Q40/Q41. Equipment annotation-only baseline is recorded in Q42.

These are inputs to later milestones, not a reason to stop independent work.

## Current effort estimate

The earlier 70–75% planning estimate is obsolete. Use the current feature/evidence matrix and V40 verification results. No numeric completion percentage can establish proprietary algorithm, Windows UI or AutoCAD acceptance.
