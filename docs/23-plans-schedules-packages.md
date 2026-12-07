# V14 — plans, live schedules and complete drawing packages

Implementation record, 2026-10-17. Build **0.14.0**. This extends the Windows
review app with job organization and drawing handoff workflows. It does not
complete structural design rules or replace engineer/AutoCAD acceptance.

## Delivered

| Feature | Behavior | Boundary / design choice |
|---|---|---|
| Plans and sheets | Create empty plans; record title, sheet number, revision, optional elevation, reference system, scale, paper size and orientation. Plan choices include empty plans. | Elevation is recorded header data; it does not move members, calculate roof slope or enter fabrication equality. Unregistered legacy plans remain usable. Package export requires an explicit sheet/grid choice for every plan. |
| Rename / copy plan | Rename updates all live plan references. Copy creates new support/joist/annotation IDs, remaps bearings and column links, copies linked grid systems/axes/dimensions independently, and gives copied joists temporary marks. | Coordinates remain unchanged within each separate plan. Libraries remain shared; follow-current assignments retain their policy. Sheet number/revision reset. Issue archives remain fixed. |
| Delete plan / selection | Preview counts and removed objects. Select whether dependent beams/joists and linked annotations are included. Reject incomplete selections; apply/undo as one transaction. | Free annotations and live schedules remain after member deletion. Deleting a whole plan removes its annotations. Reference systems and issued history are retained. |
| Live note schedule | Assigned note revisions and descriptions, plus optional current typical joist/girder notes when those member types are present. | Historical assignments retain their revisions. Typical-note inclusion is an implementation policy, not an inferred engineering rule. Unresolved references are printed explicitly and block ordinary DWG export of that schedule. |
| Live end-value schedule | Unique recorded end conditions, template/revision or manual entry label, type, extension, clearance, bearing depth, hole and BCX. | Tabulates recorded values only. No generated fabrication detail, structural connection design or automatic condition solver. Missing template references are flagged. |
| Live joist schedule | Per-plan mark/quantity/designation/OAL/note rows, updated after edits and re-marking. Pending marks display an asterisk. | Uses the existing exact BOM grouping rules. Schedule edits change placement/format, not joist properties. |
| Schedule layout | User-positioned tables with editable width and model-space text height. Wrapped descriptions, Unicode-safe line breaks, exact row coordinates, grid lines and text in canvas/native DWG. | Courier New is used for schedule text; conservative wrapping reserves room for CAD font metrics. Actual AutoCAD font substitution/printing still needs review. Tables remain model-space drafting annotations. |
| Per-plan DWG sheets | Saved paper/scale overrides and title/sheet/revision/elevation in the paper-space header; one plan at original coordinates. Switching plans selects its saved reference system in the canvas. | This is our configurable basic sheet header, not a reproduction/import of a customer DWG title block. |
| Complete package | Preflight every configured plan and the entire BOM; write separate native DWGs, complete-project XLSX, editable source, README and SHA256 manifest into a new folder. Background export, progress and cancellation. | No draft bypass in package export. Existing packages are not overwritten. Files stage together and the folder appears only when complete. Manifest hashes establish consistency, not a signed approval. AutoCAD edits do not update the source. |
| Workbook / persistence | A Plan Register sheet is added when plan records exist; existing nine sheets remain. Schema 4 preserves new fields; schemas 1/2/3 remain readable. | Older builds reject schema 4. Keep a separate copy when comparing releases. |

## Evidence and choices

The legacy transfer dialog lists drawings and output filenames, with directory,
template and title-block options `[V01-sample@4:26]`. The newer recordings also
show project information and transfer setup `[S2V28-sample2@0:40]`
`[S2V28-sample2@2:41]` `[S2V28-sample2@4:01]`. V14 implements our own multi-plan
package and sheet metadata workflow; it does **not** implement customer-template
import or claim identical transfer semantics.

The note library distinguishes individual joist/girder notes and typical notes
`[V07-intro@1:20]` `[V07-intro@1:26]` `[V07-intro@1:32]`. The member-note update
workflow is visible in `[S2V29-sample2@0:18]` `[S2V29-sample2@1:33]`.
Our schedule placement, revision policy, wrapping, deletion previews, independent
plan-copy rules and package transaction design are implementation choices.

## Windows test exercise

1. Extract **JoistDetailer-Windows-CAD-v14.zip** fully on x64 Windows. Run
   `windows-cad-preview-v14/JoistDetailer.exe`; keep Samples and ThirdParty beside
   it. Runtime included. This is an unsigned portable build, not an installer.
2. Choose **? → Load V14 deliverables demo**. It contains **36 synthetic joists**
   across Lower roof and Upper roof, with independent grids, column links and
   three live schedules per plan. These are software test values, not approved
   engineering data. The source drawing still contains the earlier issue A.
3. Open **Tools → Plans and drawing sheets**. Lower roof uses sheet J-101, 24×36,
   1:96; Upper roof uses J-102, 22×34, 1:192. Recorded elevations are 12′ and 20′.
   Switch the active plan and verify the reference picker follows. Copy a plan,
   inspect its independent grid IDs/settings, re-mark its temporary joists, then
   Undo. Rename a plan and check members and annotation lists follow together.
4. Inspect the three tables to the right of the framing. **Tools → Annotations…**
   edits/copies/deletes them; **Add live drawing schedule** adds another. Change
   one joist's designation and re-mark: its plan's schedule and Excel projection
   must update. New typical note text appears when enabled; changing a library
   revision does not silently replace an individually assigned historic note.
5. Select a column and press Delete. Preview first without dependents: it should
   explain the referenced objects. Include dependents and preview the complete
   deletion. Apply, inspect the remaining drawing, then Undo to restore it.
   No archived issue should change.
6. Start again from the supplied demo. **File → Export → Complete drawing package**,
   Check all plans, then choose a parent directory. A new timestamped folder
   contains two DWGs, Joist-BOM.xlsx, Source.joist.json, README and manifest.json.
   The workbook has ten sheets and totals 36 joists. Introduce a temporary mark,
   unresolved scheduled note or clipping scale and confirm preflight blocks
   handoff. Cancel during a longer export and check no partial package appears.
7. The ZIP includes **Complete-Package/** ready to open in AutoCAD, plus eight
   individual DWG samples under Sample-DWG/. Run AUDIT, check schedules/widths/
   dimensions/layers, compare sheet scales and titles, then edit/save/reopen.
   Inspect the workbook and source to verify quantities and note revisions.
8. **Review-Windows-UI.cmd** captures 45 WPF review views and exercises plan
   switching plus package export on Windows. Check 100% and 150% display scaling
   and actual pointer/keyboard operation. The harness has not run on this Mac.

If launch fails on Windows, inspect
`%LOCALAPPDATA%\JoistDetailer\startup-error.log`. A Windows EXE does not run
natively on macOS.

## Verification

The Release build and publish logs, regression results, independent workbook and
package checks are in `outputs/v14-verification/`. DWG validation is in
`outputs/dwg-v14/validation/`; the two package drawings are also independently
read without modifying the delivered package. Schedule preview PNGs are rendered
from independent DWG reader output for layout inspection; they are not WPF or
AutoCAD screenshots. Final archive hashes are in `dist/v14-package-verification.json`.

Completed on this host: **230 regression tests**, zero-warning/error Release build,
eight sample DWG reads plus two package DWG reads, workbook/source reconciliation
and portable package integrity checks. Windows launch, WPF rendering and target
AutoCAD open/edit/save/reopen remain unverified.

## Still required for production completion

Approved production SJI/reference data and worked end/slope/skew/bridging/girder
rules; accepted fabrication equality/rounding conventions; detailed structural
shape/end geometry and advanced angled editing; customer DWG/XLSX templates;
full-job engineer acceptance; Windows/AutoCAD qualification; installer/signing.
Deck remains Phase 2. No structural tables or rules were invented in this increment.
See [open questions](06-open-questions.md) and [backlog](13-implementation-backlog.md).
