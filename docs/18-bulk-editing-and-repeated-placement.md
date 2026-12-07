# V9 — bulk editing and repeated placement

Implemented 2026-10-16 following the user's request to continue with bulk editing
and repeated beam/joist placement. This document describes our implementation,
its source evidence, acceptance checks and remaining differences.

## Source observations

| Evidence | Implemented scope |
|---|---|
| **Observed/stated:** selected columns appear in Update Elements; section and rotation can be assigned to a selected group. `[S2V09-sample2@1:22]` `[S2V09-sample2@3:25]` `[S2V10-sample2@0:42]` | Multi-selection and a floating Update Elements dialog with a selected-member table and explicit field choices. |
| **Stated/observed:** beam drawing uses two points and stays active until Esc; beam names are generated. `[S2V10-sample2@1:03]` `[S2V11-sample2@3:26]` | Repeated two-click beams, exact snapped endpoints, automatic unused B-names, retained section/division defaults and one undo per beam. |
| **Observed/stated:** repeated joists use quantity and spacing, including a two-joist example at 4′-2″. `[S2V15-sample2@1:56]` `[S2V15-sample2@2:50]` | Joist runs between two parallel bearing supports, with first coordinate, count, spacing and direction; optional copying of an existing joist's properties. |
| **Observed/stated:** bulk left/right smart-section assignments and typed note assignments. `[S2V22-sample2@0:00]` `[S2V29-sample2@1:33]` | Explicit current-template assignment/clearing, manual signed extensions and note assignment/removal/clearing for selected joists. |

The review revisited the full-resolution Update Elements frame at 1:22 in clip 9
and the Item Offset (Joists) frame at 2:50 in clip 15. V9 implements their core
batch/spacing workflows, not every field or the exact dialog layout. Our selected
fields use checkboxes to distinguish **unchanged** from **explicitly cleared**.
The source's beam-to-joist conversion, angled offsets, total-length distribution,
and production marking are not implemented. `[S2V15-sample2@2:50]`

## Delivered behavior

| Area | V9 behavior |
|---|---|
| Canvas selection | Ctrl+click toggles supports/joists. Drag from empty space: left-to-right selects fully contained members; right-to-left selects intersecting members. Ctrl+drag adds to the current selection. These rectangle conventions are implementation choices. Grids/dimensions retain their separate selection tools. |
| Table selection | Supports, placements and editable joist tables accept Ctrl/Shift multi-selection. Selected members highlight on the canvas. Switching plan or the joist-list filter clears the selection; accepted edits preserve selected IDs where they still exist. |
| Batch entry | **Update → Selected elements…**, toolbar **Update**, Ctrl+E, or edit a multi-selection. The dialog lists the selection and shows controls for its member kinds. Cancel leaves the project untouched. |
| Supports | Set/clear descriptive section, change division, rotate selected columns, and change selected concrete walls' thickness. Rotation only affects columns; wall thickness only affects walls. Geometry endpoints and attachments remain unchanged. |
| Joists | Change designation, sequence, slope text, left/right signed extension, left/right template assignment or notes. Unchecked fields, unselected instances, placements and stable IDs are retained. |
| End templates | Assign the chosen current revision, or clear its reference while retaining copied values. Manual extension changes clear that end's reference. Setting both a template and manual extension on the same end is rejected. Existing template revisions do not change implicitly. |
| Notes | Assign a current compatible note, replacing that code's revision in place; remove that code; or explicitly clear all notes. Other codes retain their order. Historical/incompatible assignments are rejected. |
| Marks | Keep existing marks by default. A partial edit that conflicts with a shared mark is rejected. An explicit temporary-prefix option assigns a separate unused identifier to each selected joist, permitting the edit without altering its unselected peers. This does not group identical pieces or implement issued-mark revisions. |
| Beam drawing | **Tools → Draw repeated beams…** or beam toolbar button. Enter section/division once, click a start and end, then repeat. A dashed preview follows the cursor. Grid intersections and support/column endpoints snap exactly; saved Ortho settings constrain the end. Esc cancels the unfinished beam. Existing completed beams remain. |
| Beam identity | Each beam receives the next unused B-number in its plan. Zero-length and reversed duplicate segments reject without consuming a name or history entry. Names are reusable after undo/deletion. |
| New joist runs | **Tools → Place joist runs on drawing** or joist toolbar button: click two bearing beams/walls, then enter the run. **Joist run by support names…** opens the same dialog directly. First coordinate is project X for horizontal supports, project Y for vertical supports. Count includes the first member. |
| Repeat a joist | Select one placed joist → **Tools → Repeat selected joist…**. Its bearing supports and properties are selected; the proposed first coordinate is one saved spacing from the source, in the saved direction. Edit quantity/spacing/first coordinate before placing. |
| Run properties | Enter a designation for new properties, or copy an existing joist's designation, ends, note revisions, slope text and reference basis. New properties start with zero extensions and unassigned details; no SJI validity is inferred. The span is derived from the chosen bearing geometry. |
| Run preview | Shows count, first/last positions, reference length and temporary mark range before applying. Existing overlaps, out-of-support positions, coincident bearings, unsupported skew and invalid quantities/spacing reject the whole run. No partial run is stored. |
| Run history | One accepted run is one undoable edit. Each new instance has a stable ID and an unused temporary mark (default P prefix). BOM quantities update immediately. The run tool remains available for the next support pair until Esc. |

## Exact attachments and persistence

V9 adds an optional `DistanceFromStart` to a support attachment. It stores an exact
nonnegative dimension along a horizontal/vertical support, in its drawn
start-to-end direction. This avoids converting spacing into a repeating decimal
percentage: 50 inches along a 420-inch beam cannot be represented exactly as a
finite decimal normalized fraction.

When an exact distance is present, normalized Position is zero. The placement
editor shows the exact distance explicitly; clearing it returns that end to the
percentage input. Old project files continue to use their original normalized
positions. Save/reopen preserves either representation. Use V9 for projects saved
with exact stations; older builds do not understand this new attachment field.

Moving a bearing support recalculates the joists' reference lengths and BOM.
Exact stations retain their distances from that support's start; they do not
scale proportionally when the support length changes. A shortened support that
no longer contains a station is rejected transactionally. Column-to-beam
associativity and grid-to-member movement remain separate unfinished work.

## Verification

**129 core/workspace/export checks pass (0 failures).** The 18 new checks cover:

- Beam naming, exact coordinates, reversed duplicates and history retention.
- Exact 4′-2″ runs, reversed support directions and negative/descending coordinates.
- Invalid final positions/counts/spacing and overlapping runs without partial commits.
- Unsupported columns, perpendicular/skew/cross-plan/coincident bearing choices.
- Attachment persistence, placement-editor round trips and support moves/shortening.
- Copied properties, current note/template revisions and stable identifiers.
- Mixed support/joist batches, shared-mark conflicts, explicit temporary marks,
  unselected-member preservation, one-step undo and stale/no-op selections.

Release C#/XAML compilation succeeds. The Windows review harness now captures the
multi-selection, bulk-support dialog, run dialog, placed run, bulk-joist dialog
and repeated-beam settings. Its checks exercise selection synchronization,
selection retention, completed operation modes and undo.

**WPF execution, pointer/keyboard interaction and visual comparison remain pending
on Windows.** Compilation and domain checks do not establish those results. Run
`Review-Windows-UI.cmd` and the [manual V9 exercise](15-windows-preview.md#v9-bulk-editing-and-repeated-placement-exercise).

## Remaining scope

Approved AISC/SJI data, automatic production marking, bridging, full slope/end
rules, native DWG, final customer Excel formatting and a complete sample-job
acceptance run remain unfinished. V9 joist runs require parallel horizontal or
vertical bearing beams/walls. Their geometry is defined by support stations;
the general CAD offset/conversion workflow and group annotation bars remain next
work. Detailed marking/revision work can now use Sample 2 clips 30–31.
