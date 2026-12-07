# V16 — girder details, marking and schedules

Implementation record, 2026-10-17. Windows build **0.16.0**.
This increment adds editable girder records and their drafting outputs. Recorded
values are supplied by the user; no girder structural design is performed.

## Delivered behavior

| Tool | Implemented behavior | Boundary |
|---|---|---|
| Girder detailing and marks | Lists every girder support; edit designation, depth, left/start and right/end extension, type, clearance, bearing depth, hole and BCX values. Preview and apply with one-step undo. | Supports must be horizontal or vertical in plan. Existing geometry-only girders stay compatible. No automatic end-detail selection or revision-follow policy. |
| Panel station editor | Exact station measured from the support's start, unique tag/station and optional total/live kips. Read attached joist bearings to propose stations, preserving matching existing values. | This is an explicit proposal; bearing changes do not automatically move stored panel points. New loads remain blank. No reaction, distribution, capacity or panel-count inference. |
| Note assignments | Assign GirderOnly or JoistAndGirder code/revision pairs. Historical revisions remain fixed; assigned revisions cannot be deleted. Live note schedules include these records. | Missing revisions stay visible and block ordinary export; typical notes are schedule-level choices. |
| Girder marking | Prefix/start number, all/current-plan/selected scopes, optional retained-group reuse, before/apply preview. Exact property groups include span, width, designation, depth, ends, panels, loads and ordered note revisions. | Decimal scale and panel input order do not split groups. Unknown and zero remain distinct. Note ordering is conservatively significant. Final manufacturer equality rules remain open. |
| Changed / issued marks | Changed fields flag re-marking. Joist and girder labels share reserved names. Unchanged issued girders retain their own marks, even if another former group member changes. Changed groups receive unused names. | Archived drawings remain immutable. Separate unchanged issued marks are not silently merged. These are conservative implementation policies. |
| Copy / move / delete | Support, plan and assembly copies clear girder mark assignments. Plan/assembly copies remap reference diagrams. Pure translations/orthogonal transforms retain fabrication identity. Dependent deletion previews include diagrams. | Free schedules are not assembly members. Copied girders need marking. Reference diagrams remain horizontal and readable. |
| Live drawing output | Canvas shows panel tags and girder marks. Native DWG includes panel ticks, a live girder schedule and per-girder reference diagrams with depth, span, ends, station labels and recorded loads. | Diagrams are span/depth rectangles with panel ticks, not chord/web fabrication details. DWG edits do not update the app. Dense stations can require separate diagrams or manual layout changes. |
| Excel | Adds Girder BOM and Girder Panels when detailed girders exist; archived girders appear in Issue History. Includes exact displayed dimensions, end values, marks, plan/division quantities, station coordinates and optional loads. | Quantities and ordinary load values are numeric. More than 15 significant digits remain text to preserve recorded precision. Blank loads remain unknown. The demo has 12 worksheets. |
| Export checks | Normal DWG, Excel, drawing packages and new issues reject missing/stale/conflicting girder marks and unresolved assigned notes. Explicit DWG Draft export remains available. | These checks establish record consistency, not structural adequacy. Legacy geometry-only girders are not fabricated BOM pieces. |
| Schema 6 | Stores girder records, assignment fingerprints and diagram/schedule kinds. Reads schemas 1–5; saving a detailed girder upgrades older projects. | Older builds reject schema 6. Save separate copies for comparison. |

The displayed horizontal OAL is the exact reference endpoint distance plus the
two recorded signed extensions. This is an implementation convention for these
records, not a verified manufacturer cut-length rule. There is no sloped cut
length, camber, web layout or connection calculation. At most 1,000 panel records
are accepted per girder as a software bound.

## Evidence and implementation choices

The recording's piece-marker dialog exposes Joists/Girders and prefix/start
controls `[S2V30-sample2@1:25]` `[S2V30-sample2@1:59]`. Those observations support
the workflow category; they do not establish girder structural rules. The user
also explicitly requested girders and remaining workflows in the project history.
V16's separate editor, exact identity signature, manual panel loads, rectangular
reference diagrams and issue policies are implementation choices. No claim of
exact legacy girder UI parity is made. Unknowns remain in Q31/Q32/Q35/Q45 of
[the open questions](06-open-questions.md).

## Windows test exercise

1. Extract **JoistDetailer-Windows-CAD-v16.zip** fully on x64 Windows. Run
   `windows-cad-preview-v16/JoistDetailer.exe`; keep Samples and ThirdParty beside
   it. The .NET runtime is included. This is an unsigned portable test build.
2. Choose **? → Load V16 girder demo**. It has 18 synthetic joists and two detailed
   girders, each with 18 recorded stations. Issue A originally used G1 for both.
   The current drawing uses G2 for the girder whose first recorded total load
   changed from 25 to 30.125 kips; the other girder retains G1. These values are
   invented software test data, not an engineering example.
3. Open **Tools → Girder detailing and marks**. Select B1 and choose Add/edit.
   Change the depth from `3'` to `3'-4"`, preview, and apply. Its pending mark and
   reference diagram should update. Undo restores the recorded depth.
4. Change one panel's explicit load or one end value. Open **Mark / re-mark
   girders**, preview the before/after marks, apply, and inspect the live schedule.
   Ordinary output is blocked until the marks are consistent. Undo restores both
   operations separately; issue A still contains its original values.
5. Inspect **Read attached joist bearing stations** in the detail editor. It
   proposes locations only. Unspecified loads remain empty. Existing matching
   station loads are retained. Preview before applying the proposed records.
6. Use the manager to place another live girder schedule or a reference diagram.
   Edit diagram position through **Tools → Annotations, member dimensions and
   group bars**. Save and reopen to verify details, notes and marks.
7. Open `Sample-DWG/girder-workflow-demo.dwg` and its paired workbook. Check G1/G2,
   36 panel records, start/end values, 30.125 versus 25 kips and the earlier issue.
   In target AutoCAD, run AUDIT, edit/save/reopen and plot. Those acceptance steps
   remain pending on the Mac build host.
8. **Review-Windows-UI.cmd** now includes 56 WPF captures and workflow checks,
   including six girder screens. It has not been executed on Windows here.

For a launch failure on Windows, inspect
`%LOCALAPPDATA%\JoistDetailer\startup-error.log`.

## Verification and remaining work

The release build and **274 regression checks** pass. Coverage includes exact
stations, optional loads, invalid input rollback, grouping/splitting, issued and
cross-type mark reservations, fixed notes, old-schema migration, copy/transform
invalidation, live schedules, dependency deletion and DWG/Excel output.
Independent LibreDWG reads check ten main DWGs, two package drawings and 128
metadata-boundary drawings. Openpyxl reconciles five workbooks, including all
girder end values, panel stations, blank/numeric loads and archived signatures.
The package carries hash-checked reports and independent geometry previews.

Still required: production SJI/AISC data and complete approved end/slope/skew,
girder and bridging rules; fabricated chord/web/connection details; final shop
identity/rounding conventions; customer DWG/XLSX templates; full-job engineer
acceptance; Windows/AutoCAD testing; installer/signing. Deck remains Phase 2.
This increment is a testable drafting workflow, not a completed engineering release.
