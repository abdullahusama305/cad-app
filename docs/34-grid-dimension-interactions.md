# V25 — Grid-table editing, function keys and customized dimensions

Version 0.25.0 continues the Sample Project 2 workflow work. It delivers F04–F06,
F12 and F15 from the [feature inventory](33-sample2-feature-audit.md). The V24
long/short grid linetype remains in place. Other partial/missing items in that
inventory remain open; this release does not establish complete original-app
or engineering equivalence.

## Source evidence and implemented behavior

O = observed in retained frames; S = stated in narration; I = implementation
choice inferred from the controls and workflow. The original footage establishes
visible controls and examples, not every unshown boundary case.

| Workflow | Evidence | V25 behavior |
|---|---|---|
| X/Y axis tables | O: Name, Spacing, Running, Start, End, Length, Side, State [S2V05-sample2@1:30] | All eight fields editable. Running is relative to the reference origin. Length edits preserve Start and change End. |
| Modification modes | O: Keep Spacing / Keep Running [S2V05-sample2@1:30]; S: running/spacing behavior [S2V03-sample2@0:36] | Keep Running holds untouched axes at their current coordinates. Keep Spacing moves following rows while preserving their gaps. Both Running and Spacing can drive the edit. |
| Reference additions and duplicate | O: Reference/Spacing/Add controls and Ctrl+D hint [S2V05-sample2@1:30] | Add an axis at a signed offset from a chosen reference. Duplicate creates a new axis with the same geometry, state and bubble offsets. Apply commits all changes as one undoable operation. |
| Function keys | O: command/key assignments and modifiers [S2V02-sample2@0:55]; S: shortcut preference [S2V02-sample2@0:50] | Preferences → User → Function keys. Assign/clear commands for F1–F12 with Shift/Ctrl/Alt combinations. Defaults and Cancel are available. Accepted assignments persist between launches. |
| Custom dimension text | O: Customized tool [S2V17-sample2@1:15]; S: user-entered value [S2V17-sample2@1:16] | A literal text override on a grid or point dimension, independent of its actual distance. Blank restores measured text. Point-dimension captions remain a separate field. |

The axis-table layout retains X/Y tabs, the recorded column order and separate
Modification/Add groups. The key dialog retains a compact Key/Command list.
The new dimension editor is our implementation of the narrated operation; its
full layout is not recoverable from that brief frame. Actual Windows screenshots,
pointer behavior and DPI comparison have not been executed on the Mac host.

## Explicit choices and limits

- Table order determines the preceding/following row during an edit. Applying
  rebuilds the table in coordinate order. The first row's spacing is measured
  from the reference origin. Signed spacing is accepted; crossing/coincident
  axes are retained when model validation permits them. These boundary choices
  are I, pending a complete original-app comparison.
- Duplicate names use the first available `_1`, `_2`, etc. suffix, case-insensitively.
  The copied axis initially coincides with its reference. This naming convention
  is I. The original hint establishes duplication, not the suffix convention.
- Add and Duplicate do not move existing axes. Existing rows can be edited before
  Apply; closing discards unapplied changes. Invalid inputs leave the saved model
  and undo history unchanged. A last-edited coordinate field supersedes invalid
  text in the other coordinate field.
- Applying an axis move recalculates attached columns, beams, joists, end geometry
  and dimension measurements through the existing project transaction. References
  outside the crossing axes' extents reject the complete change. Extend the drawn
  axes or choose a valid move before applying.
- Key defaults are F1 Help, F2 Edit labels, F4 Edit axis bubbles and F8 Zoom extents.
  The available command set is the app's implemented commands, not the entire
  original menu. Alt+F4 combinations stay reserved for Windows. Text/table/combo
  editors keep their own key handling. Fixed letter/Ctrl shortcuts are unchanged.
- Custom text is up to 256 characters of plain single-line text. CAD formatting
  codes, braces, backslashes, `<>` measurement tokens and `%%` escape sequences
  are rejected, so a supposedly literal label cannot render differently in DWG.
  Rich original annotation syntax, if any, remains unverified.
- An override stays literal when its linked geometry changes. The editor shows
  the actual measured distance. It does not change lengths, quantities, marks,
  support geometry or engineering inputs.

## Saved files and output

New projects use schema 12. V25 reads earlier schemas 1–11; missing text overrides
mean measured text. Saving a project with an override promotes it to schema 12.
Older app versions cannot read schema-12 files; retain a pre-upgrade copy if you
need to open it in an older build. Preferences migrate from schema 1 to 2 on save;
old preferences get the default keymap, while an explicitly cleared keymap stays
empty. Updating autosave settings preserves assigned keys.

Native AutoCAD 2013/2018 DWGs store dimension text on the dimension entity and its
anonymous display block. Native measurement stays geometric. Clearing text removes
the override. ACadSharp regeneration/read-back and independent LibreDWG parsing are
verified; actual AutoCAD regeneration/edit/save/reopen/plot acceptance remains open.

Excel's Detail References sheet now separates custom and displayed dimension text
from Measurements. When a grid override exists, a Dimension Labels sheet lists
all grid dimensions with numeric measured inches, formatted measurement, custom
text and displayed text. No text override is used as a BOM quantity or length.

## Test this Windows build

Extract the entire `dist/JoistDetailer-Windows-CAD-v25.zip`, then run
`JoistDetailer.exe` from the extracted folder. Keep its DLLs, Samples and ThirdParty
folders together. It includes the Windows desktop runtime; it cannot run directly
on macOS. V24 remains available separately.

1. Select **? → Load grid and dimension interaction study**. It is a synthetic
   drafting fixture, not an engineered project. The sample's `450` label measures
   112 inches and `EQ.` measures 500 inches.
2. Double-click an axis. In X Axes, set Keep Running; change X1 Running from 10′
   to 11′. X2 stays at 20′. Apply, close, then Undo.
3. Reopen the table with Keep Spacing. Change X1 to 11′; X2 becomes 21′. Apply,
   close, and Undo to restore the original geometry and linked dimensions.
4. Select X1 and press Ctrl+D. Edit the new row, or use Reference/Spacing/Name/Add
   to create an axis at an explicit offset. Apply; one Undo removes that table edit.
5. Open **Preferences → User → Function keys**. Assign F6 to Edit labels, clear
   F2, accept, and restart. Check the menu hints and drawing-mode keys. Defaults
   restores the shipped assignments. Test with drawing focus and inside an editor.
6. Double-click the grid label `450` or select it and use **Tools → Customized
   dimension text**. Change it or clear it; measured distance remains 9′-4″.
   The point dimension's custom text is editable in its detail dialog or before
   click placement. Save, close and reopen to check persistence.
7. Export DWG and Excel. `Sample-DWG` also includes custom/cleared drawings for
   both DWG versions, two source projects and two workbooks for comparison.

## Verification

Release build: zero warnings/errors. **446 tests passed**, including 17 new cases
for axis propagation/boundaries/rollback, linked rotated framing, preferences,
schema compatibility, custom text persistence, canvas placement and native dimension
regeneration/clearing. These are automated core/workspace/export checks, not proof
of WPF input acceptance.

LibreDWG 0.14 independently reads all four new DWGs with `SUCCESS 0x0`. A separate
check verifies literal native/block labels, unchanged dimensions of 8, 112, 120 and
500 inches, unchanged geometry after clearing, and the retained JD_GRID linetype.
Openpyxl verifies both Excel files retain separate measured/displayed values.
Evidence is in `outputs/v25-verification/`, `outputs/dwg-v25/validation/` and the
package's Verification folder. The independent reader is a local test tool and is
not distributed with the application.

The Windows review harness now includes the new sample and three dialog captures
(88–91). **It has not run on this Mac.** Use `Review-Windows-UI.cmd` on Windows and
`Review-AutoCAD.ps1` where AutoCAD is installed. A successful cross-build does not
close Windows UI/DPI or AutoCAD acceptance.

Next: F13/F14/F16/F17 selection/alignment/dimension/group-label fidelity; then
standalone drafting tools and shared offsets, combined marking and DWG-template
transfer. Engineering-derived bridging and full original end-condition rules also
remain open. The inventory is the source for the complete remaining scope.
