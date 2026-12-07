# Release history

Newest first. Every release has an implementation record in `docs/`, indexed
below. The release notes underneath were kept in the README up to V42 and are
preserved as written at the time, so "current" means current at that release.
Each release supersedes earlier "remaining work" statements; the present
position is the [Phase 1 acceptance checklist](docs/41-phase-1-acceptance.md).

Packages under `dist/` are built locally and are not in git, so they appear as
plain paths. Their `dist/*-verification.json` records are committed. V42's
packages are attached to the
[v0.42.0 release](https://github.com/abdullahusama305/cad-app/releases/tag/v0.42.0).

## Records by release

| Release | Record in `docs/` |
|---|---|
| V42 | [Detailer workflow and performance revision](docs/61-detailer-workflow-revision.md) |
| V41 | [Engineer feedback revision](docs/60-engineer-feedback-revision.md) |
| V40 | [Expanded video workflows](docs/59-video-feature-completion.md) |
| V39 | [Phase 1 software delivery](docs/58-phase1-v39-delivery.md) · [closeout audit](docs/57-phase1-closeout-audit.md) · [recovery compatibility](docs/56-recovery-version-acceptance.md) · [Shared Item Offset](docs/55-shared-item-offset.md) · [family/depth selection](docs/54-engineering-selection-review.md) |
| V38 | [Phase 1 completion pass](docs/48-phase-1-completion-pass.md) · [H and V bridging orientations](docs/49-bridging-orientations.md) · [SJI KCS and DLH screening](docs/50-sji-series-reference-checks.md) · [beam symbols](docs/52-beam-symbols.md) |
| V37 | [Bridging reference layouts](docs/47-bridging-reference-layout.md) |
| V36 | [Connected detailing workflows](docs/46-connected-detailing-workflows.md) |
| V35 | [Beam layouts, linked levels and drawn length](docs/45-beam-layout-levels.md) |
| V34 | [Section rules, beam records, sample BOM and Windows setup](docs/44-phase-1-delivery.md) |
| V33 | [Edge conditions and girder section assignments](docs/43-edge-girder-sections.md) |
| V32 | [Additional conditions and reattachment](docs/42-conditions-reattachment.md) |
| V31 | [Smart-section library and beam attachments](docs/40-smart-sections-attachments.md) |
| V30 | [Bridging creation and drawing parity](docs/39-bridging-creation.md) |
| V29 | [Text Editor and designation bars](docs/38-text-designation-bars.md) |
| V28 | [Additional drawing pages and CAD transfer options](docs/37-additional-pages-cad-options.md) |
| V27 | [Combined marking and DWG template transfer](docs/36-combined-marking-template-transfer.md) |
| V26 | [Selection-based alignment and drawing primitives](docs/35-alignment-drafting-tools.md) |
| V25 | [Grid-table editing, function keys and customized dimensions](docs/34-grid-dimension-interactions.md) |
| V24 | [Sample Project 2 feature inventory](docs/33-sample2-feature-audit.md) |
| V23 | [Published section properties and acceptance evidence](docs/32-reference-properties-and-acceptance.md) |
| V22 | [Reviewer improvements](docs/31-review-improvements.md) |
| V21 | [Seat and connection detailing](docs/30-seat-connection-detailing.md) |
| V20 | [Slope and skew drafting geometry](docs/29-slope-skew-detailing.md) |
| V19 | [Published reference checks and standard seats](docs/28-reference-backed-detailing.md) |
| V18 | [Canvas placement and detail grips](docs/27-canvas-detailing.md) |
| V17 | [Linked detail annotations and joist end diagrams](docs/26-detail-annotations.md) |
| V16 | [Girder details, marking and schedules](docs/25-girder-detailing.md) |
| V15 | [Assembly transforms and linked bridging](docs/24-assemblies-and-linked-bridging.md) |
| V14 | [Plans, live schedules and complete drawing packages](docs/23-plans-schedules-packages.md) |
| V13 | [Remaining detailing tools and Windows review build](docs/22-detailing-tools.md) |
| V12 | [Reference data, drawing issues and detailing workflows](docs/21-completion-workflows.md) |
| V11 | [Native DWG export and remaining work](docs/20-native-dwg-export.md) |
| V10 | [Automatic piece marking and re-marking](docs/19-automatic-piece-marking.md) |
| V9 | [Bulk editing and repeated placement](docs/18-bulk-editing-and-repeated-placement.md) |
| V8 | [Sample Project 2 feature review](docs/17-sample-2-features.md) |
| V7 | [Frame review and interface implementation](docs/16-ui-frame-parity.md) |

Cross-release reviews: [video workflow review](docs/14-video-workflow-review.md),
[Windows preview notes](docs/15-windows-preview.md),
[Charlotte car-wash replay](docs/51-charlotte-car-wash-replay.md),
[customer replay coverage](docs/53-customer-coverage-audit.md).

## Release notes

### V42 — detailer workflow and performance revision

[GitHub release v0.42.0](https://github.com/abdullahusama305/cad-app/releases/tag/v0.42.0) · `dist/JoistDetailer-Setup-v42.exe` (installer) · `dist/JoistDetailer-Windows-CAD-v42.zip` (portable) · [Record](docs/61-detailer-workflow-revision.md) · [Verification](outputs/v42-verification/final-verification-summary.json)

**V42** applies the [additional feedback](docs/61-detailer-workflow-revision.md): compact common tools, source-style multiple-joist copying, direct undoable deletion, canvas move, easier picking/cycling, member visibility, command search, quiet background recovery/save, safe duplicate consolidation, retained scene/snap caches and PDF-based label emphasis. A mixed 500-joist end-to-end benchmark passed; automated baseline verification passed 1,470 checks, 95 native DWGs and 49 workbooks. Live Windows and AutoCAD acceptance remain external.

Direct Delete/Undo, compact toolbar and Copy Joist, retained pan/zoom rendering, easier selection, background save/recovery, safe duplicate cleanup and PDF-based typography. **1,470 regressions, 95 baseline native DWGs and 49 workbooks pass**, plus a 500-joist mixed workflow with its own independently checked DWG/workbook. [Windows, AutoCAD and team acceptance remain open](docs/41-phase-1-acceptance.md); exact original-app equivalence is not established.

V42 improves the detailing workflow and performance, following V41 presentation and data-entry revisions.

### V41 — engineer feedback revision

**V41 passes 1,413 regression checks, independent reads of 95 native DWGs and checks of 49 workbooks.** [The feedback revision record](docs/60-engineer-feedback-revision.md) and [BOM/Notes evidence](research/reviews/v41/bom-and-notes.md) describe the changes. No Windows/AutoCAD/engineering acceptance gate is closed by these presentation revisions. *(From the [acceptance checklist](docs/41-phase-1-acceptance.md).)*

### V40 — expanded video workflows

V40 also implements the observed deck drafting, geometric takeoff and bundle workflows beyond the original Phase 1 baseline; it does not provide automatic deck design.

V40's expanded drafting, curved support, clipboard, deck, library and file workflows remain available. Open **? (Help) → Sample studies** for examples. [Video workflow inventory and limits](docs/59-video-feature-completion.md).

The V40 coordinated build passed with **zero warnings/errors**, and **1,372 regression checks passed with zero failures**. The [V40 verification report](outputs/v40-verification/final-verification-summary.json) records that release's independently checked native DWG/workbook counts and render/recalculation results. *(From the [acceptance checklist](docs/41-phase-1-acceptance.md).)*

### V39 — Phase 1 software delivery

The final V39 solution build passed with **zero warnings/errors**, and **986 regression checks passed with zero failures**. Independent checks passed for **48 native DWGs and 15 workbooks**. *(From the [acceptance checklist](docs/41-phase-1-acceptance.md).)*

### V37 — bridging reference layouts (2026-11-02)

`dist/JoistDetailer-Setup-v37.exe` (Windows setup) · `dist/JoistDetailer-Windows-CAD-v37.zip` (portable ZIP) · [Test guide](docs/47-bridging-reference-layout.md)

The bridging planner calculates source-backed row counts/spacing from explicit chord properties, creates linked both-chord rows, preserves its inputs, and flags changed runs for regeneration. Native DWG and Excel retain the calculation record. Automatic material capacity and erection arrangements remain separate. Verification: 827 regression checks, 40 independent DWG reads and ten workbooks. Phase 1 still has the functional and acceptance work listed in [the ledger](docs/41-phase-1-acceptance.md).

### V36 — connected detailing workflows (2026-11-02)

`dist/JoistDetailer-Setup-v36.exe` (Windows setup) · `dist/JoistDetailer-Windows-CAD-v36.zip` (portable ZIP) · [Test guide](docs/46-connected-detailing-workflows.md)

Numeric-depth bars, explicit design marks, linked bridging in piece identity and joist slopes following beam elevations now connect through previews, undo, persistence, DWG and Excel. The sample study is in the **?** menu. 798 regression checks and independent validation of 38 DWGs/nine workbooks pass. Windows/AutoCAD execution and the remaining engineering/video/sample gates are still open; see [Phase 1 acceptance](docs/41-phase-1-acceptance.md).

### V35

**V35** adds calculated beam stud layouts, linked endpoint levels, centered drawn
length, published gauge and HSS/channel display widths. The compact beam dialog
follows the reviewed video groups; moving free beams now updates attached joist
lengths correctly. [Test guide](docs/45-beam-layout-levels.md).
Installer: `dist/JoistDetailer-Setup-v35.exe`; portable package:
`dist/JoistDetailer-Windows-CAD-v35.zip`. **767 checks pass; 36 DWGs and eight
workbooks independently checked.** Remaining engineering/video/customer and
Windows/AutoCAD acceptance work is tracked in the Phase 1 checklist.

### V34

**V34** adds explicit section formulas/rounding, revision-aware propagation,
entered beam gauge/studs/orientation/levels, a sample-style Excel print sheet,
all Charlotte BOM end fields and note definitions, and a Windows setup EXE.
Start with `dist/JoistDetailer-Setup-v34.exe`; portable fallback:
`dist/JoistDetailer-Windows-CAD-v34.zip` (JoistDetailer.exe at the ZIP root).
**744 checks pass; 34 DWGs and seven workbooks independently checked.**
[Guide and test exercise](docs/44-phase-1-delivery.md).
[Requirement-level Phase 1 status](docs/41-phase-1-acceptance.md) replaces earlier
percentage estimates. Phase 1 still has engineering/source semantics, sample-job
and Windows/AutoCAD/team acceptance work; it is not production-approved.

### V33

**V33** expands the gallery to **66 choices**, adds entered Edge/Offset and girder
TH/Type/Side/TH2 fields, per-end and batch girder section assignment, fixed/following
revisions, re-marking detection, native labels and workbook traceability.
See the [V33 test guide](docs/43-edge-girder-sections.md).
Package: `dist/JoistDetailer-Windows-CAD-v33.zip`; **JoistDetailer.exe is at the
ZIP root**. Extract the whole folder before launching. **700 checks pass; 32 DWGs
and five workbooks are independently checked.** Source formula/rounding rules,
remaining engineering/attachment work, customer reconciliation and actual
Windows/AutoCAD acceptance remain open. Phase 1 is not complete.

### V32

**V32** expands the gallery to 26 condition choices, adds explicit wall/special
reference choices, section duplication/picture revisions, editable joist supports
and stations, compatibility checks and global beam endpoint coordinates.
See the [V32 test guide](docs/42-conditions-reattachment.md).
Package: `dist/JoistDetailer-Windows-CAD-v32.zip`. **639 checks pass; 30 DWGs and
4 workbooks are independently checked.** Phase 1 remains approximately 70–75%
implemented; the [acceptance checklist](docs/41-phase-1-acceptance.md) records the
remaining engineering, gallery/output and Windows/AutoCAD work.

### V31

**V31** adds a picture-based Smart Sections Library, separate K/LH inputs, filtered
left/right joist picture selectors, explicit column-face conversion, revision
updates, end labels in DWG, two workbook traceability sheets and combined beam
attachment properties. See the [V31 test guide](docs/40-smart-sections-attachments.md).
Package: `dist/JoistDetailer-Windows-CAD-v31.zip`. **600 checks pass; 28 DWGs and 3 workbooks are independently checked.**
**Phase 1 is not complete:** approximately 70–75% is implemented. The
[acceptance checklist](docs/41-phase-1-acceptance.md) identifies remaining
engineering/catalog work, customer output comparisons and actual Windows/AutoCAD tests.

### V30

**V30** adds the compact Bridging Creation dialog, dashed horizontal and dotted
uplift rows, X symbols, the recorded nine-type picker, remembered settings,
optional joist links and editable row/tag grips. Native DWG and the bridging
workbook schedule retain the new drawing data. See the [V30 guide and remaining-work estimate](docs/39-bridging-creation.md).
Package: `dist/JoistDetailer-Windows-CAD-v30.zip`. **571 checks pass; 26 DWGs and 2 workbooks are independently checked.**
Phase 1 is approximately **70–75% implemented**, with engineering/fabrication rules,
remaining video parity, customer output and Windows/AutoCAD acceptance still open.

### V29

**V29** adds the compact Text Editor, rotated HIGH/LOW drawing labels,
Ctrl+C/Ctrl+V placement previews, contiguous quantity/designation bars with filled
arrows, and an explicit Sample 2 color preset. Text/bar geometry exports as native
editable DWG objects. See the [V29 guide](docs/38-text-designation-bars.md).
Package: `dist/JoistDetailer-Windows-CAD-v29.zip`. **553 checks pass; 24 DWGs are independently verified.** Results are recorded
in the guide and package manifest; Windows UI/DPI and AutoCAD acceptance remain open.

### V28

**V28** adds additional TB drawing pages, native DWG overlays and references-only
transfer, grouped/above dimension labels, plan-size display, page numbering,
office-address/date/status transfer and a more responsive CAD dialog. Matches the
reviewed control labels/order; unshown semantics are documented rebuild choices.
[V28 guide and test steps](docs/37-additional-pages-cad-options.md).
Package: `dist/JoistDetailer-Windows-CAD-v28.zip`. **508 tests pass**; 12 new and
10 previous drawing examples pass independent verification. Windows UI/DPI and
AutoCAD acceptance remain unverified.

### V27

**V27** adds one joist/girder marker with kind switches, division/level scope,
shared mark reservations and one-step undo. CAD transfer now imports named static
DWG title blocks with native attributes, per-sheet overrides, saved profiles and
atomic batch output. Dialog controls follow the reviewed marking/transfer frames.
[V27 guide and test steps](docs/36-combined-marking-template-transfer.md).
Package: `dist/JoistDetailer-Windows-CAD-v27.zip`. **485 tests pass**; six template
DWGs, four prior drafting DWGs and a combined BOM pass independent checks. The
CAD library has a pinned source correction for native attribute compatibility.
Windows UI/DPI and actual AutoCAD acceptance remain unverified.

### V26

**V26** adds last-selected-reference alignment, two-dimensional dimension-label
movement, standalone Line/Rectangle/Ellipse/Reference point tools, and construction
line offsets. Includes snapping, transient previews, repeat placement, grip editing,
copy/delete and undo. [V26 guide and test steps](docs/35-alignment-drafting-tools.md).
Package: `dist/JoistDetailer-Windows-CAD-v26.zip`. **467 tests pass**, plus independent
checks of four DWGs and two workbooks. Windows UI/DPI and AutoCAD acceptance remain
unverified. Other partial/missing video features remain in the inventory.

### V25

**V25** adds editable grid spacing/length, Keep Spacing / Keep Running modes,
reference-based axis additions and Ctrl+D duplication, persistent function-key
assignments, and custom dimension text in the canvas, saved projects, native DWG
and Excel. The [V25 guide](docs/34-grid-dimension-interactions.md) includes test
steps and remaining limits. Package: `dist/JoistDetailer-Windows-CAD-v25.zip`.
446 regression checks, four independent DWG checks and two workbook checks pass.
Windows input/rendering/DPI and AutoCAD acceptance remain pending.

### V24

**V24** matches the video's long/short gridline pattern in the viewport and native
DWG, with solid bubble jogs and undoable application to older projects. The
[updated 47-feature inventory](docs/33-sample2-feature-audit.md) lists implemented,
partial and missing workflows. The newly attached ZIP matches all 31 earlier
Sample Project 2 videos. Package: `dist/JoistDetailer-Windows-CAD-v24.zip`.
429 regression checks and four focused independent DWG checks pass. Windows
visual and AutoCAD acceptance remain pending; other inventoried features are
planned for subsequent phases.

### V23

**V23** adds 14,389 published AISC dimensions/areas/weights across 1,904 source
records, automatic source-backed drawing widths, preserved HSS material contexts,
and separate override/source columns in Excel. It extends the Windows DPI/zoom
capture harness and includes an AutoCAD audit/save/reopen helper.
[Implementation and acceptance report](docs/32-reference-properties-and-acceptance.md).
Current Windows package: `dist/JoistDetailer-Windows-CAD-v23.zip`.
425 regression checks and independent native DWG/Excel/source-property checks pass.
All 51 transcripts and 950 sampled video frames were reviewed. Continuous
audiovisual review, exhaustive workflow parity, Windows/AutoCAD execution and
engineering/manufacturer sign-off remain pending.

### V20

The [Sample 2 feature inventory](docs/17-sample-2-features.md) lists the newly
reviewed features, evidence and delivery order. Current package:
`dist/JoistDetailer-Windows-CAD-v20.zip` (extract fully on x64 Windows).
See the [V9 workflow and verification record](docs/18-bulk-editing-and-repeated-placement.md)
for supported fields and exact attachment behavior; the
[V10 marking record](docs/19-automatic-piece-marking.md) covers grouping, re-marking,
verification and remaining engineering-policy gaps.

### V19

**V19** adds bundled SJI 2020 K/LH ASD reference screening, explicit span/self-weight/deflection inputs, batch candidate previews and standard seat-depth application. See the [V19 guide](docs/28-reference-backed-detailing.md).
**360 core/workspace/export checks pass**;
the Windows C#/XAML compiles, but Windows execution/visual review is still pending.

This remains a development build. Project adoption of the published SJI reference, AISC integration, complete
manufacturer attachment/end/slope/skew/bridging/girder rules, some detailing interactions and
full sample-job acceptance remain. SJI K/LH ASD screening and imported exact-span TL/LL checks cover only their stated
uniform-service-load criteria; they do not establish structural adequacy. Native DWG export is implemented; target
AutoCAD open/edit/save/reopen acceptance remains pending. Excel output is structurally
valid and reconciled, with nine base sheets and optional plan/girder/detail/reference sheets (10 in the V19 reference demo; 13 in the detail demos), but its final workbook layout
awaits an original customer template.
See the [implementation backlog](docs/13-implementation-backlog.md),
[video workflow review](docs/14-video-workflow-review.md), and
[Windows preview instructions](docs/15-windows-preview.md).

### V18

**V18** adds canvas detail placement, exact member snaps, live previews, repeated
placement, selection/context actions and label/reference-point grips. See the
[V18 Windows exercise](docs/27-canvas-detailing.md).

### V17

**V17** adds linked leader notes, detail/sheet bubbles, exact point dimensions,
recorded joist end diagrams and the Detail References workbook sheet. It also
fixes generated DWG dimension text sizing. See the [V17 test guide and remaining-work estimate](docs/26-detail-annotations.md).

### V16

**V16** adds girder end/panel records, revisioned notes, automatic girder marking,
issued-mark preservation, live schedules/reference diagrams and two additional
Excel sheets. See the [V16 girder test guide](docs/25-girder-detailing.md).

### V15

**V15** adds exact assembly rotation/mirroring, end reversal and repeated linked
bridging rows with editable stations and live DWG/Excel output. See the
[V15 test guide](docs/24-assemblies-and-linked-bridging.md).

### V14

**V14** adds plan/sheet management, independent plan copying, dependency-aware
deletion, live note/end/joist schedules and complete DWG/Excel/source packages.
The [V14 guide](docs/23-plans-schedules-packages.md) includes the two-plan test exercise.

### V13

**V13** adds move/copy/offset previews, beam-to-joist runs, smart-section conditions
and opt-in revision propagation, column links, F2 label dragging/display controls,
beam dimensions and bridging plane/division. See the [V13 test guide](docs/22-detailing-tools.md).

### V12

**V12** adds imported reference tables and TL/LL checks, issued drawing archives,
grid-linked supports, manual girders/bridging, equipment/opening annotations,
member dimension chains/group bars, revision clouds, rotated/copied text, grid
alignment and nine-sheet Excel output. See the [V12 guide](docs/21-completion-workflows.md).

### V11

**V11** adds native DWG export with editable geometry, dimensions, layers and a
scaled sheet, plus preflight checks and ready-made AutoCAD test drawings. See the
[DWG export and remaining-work record](docs/20-native-dwg-export.md).

### V10

**V10** adds automatic J/TJ grouping and numbering, previewed re-marking after
property changes, selected-only scopes and pending-mark/export checks.
Use **? → Load marking workflow demo** for an 18-piece synthetic test.

### V9

**V9** adds canvas/table multi-selection, checked-field bulk updates, repeated
beam drawing, exact joist runs between bearing supports, and repetition from an
existing joist. Runs and batches update the BOM and undo atomically; new run
members receive explicit temporary identifiers before the piece-marker pass.

### V8

**V8** adds an editable axis-only table,
Ctrl+Shift extent dragging, F4 bubble jogs, zoom-scaled bubbles, right-click offsets,
letter/literal grid names, dimension chains and repeated click-to-place columns.
The Charlotte sample has 18 marks and 91 joists; the new Sample 2 grid study
reproduces the recorded eight-space chain totaling 66′-4″. Open samples from **?**.

### V7

V7 adds a video-referenced classic menu/two-toolbar
shell, unified drawing canvas, floating editor windows, compact joist/end forms,
offset direction chosen on the drawing, ascending/descending axis names, and
persisted project information/dates.

The [frame comparison record](docs/16-ui-frame-parity.md) identifies what was
reviewed, implemented, and still differs. V7 includes `Review-Windows-UI.cmd` to
capture actual WPF windows on Windows; those captures have not yet been produced
or compared with the recordings. This is not a claim of exact visual parity.

### Prototype baseline

The C#/.NET 10 + WPF Windows prototype supports exact reference systems and grid
offsets, interactive CAD pan/zoom/selection/filtering/snaps, persisted grid
dimensions with movable labels, beams/walls/columns, support-attached joist placement,
joist properties, a live BOM, explicit piece marks, plan/sequence quantities, real
`.xlsx` export, revisioned project notes, project CAD settings/templates, configurable
autosave recovery, revisioned end-detail templates with explicit left/right assignment,
undo/redo and JSON save/reopen.
