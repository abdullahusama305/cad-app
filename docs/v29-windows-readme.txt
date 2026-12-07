Joist Detailer V29 (0.29.0) — Windows x64 development build

EXTRACT THE ENTIRE ZIP, then run JoistDetailer.exe on Windows.
Keep all DLLs, Samples and ThirdParty folders beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

NEW: Text Editor, copy/paste placement, video-style designation bars and colors.

1. Open ? > Load text and designation bars study.
2. Double-click a LOW/HIGH note. The Text Editor follows the video's Text,
   Style, Justification and Properties groups. Change font, model text height,
   bold/italic/underline, justification, rotation or layer, then click OK.
3. Select a note, Ctrl+C, Ctrl+V, then move the ghost and click to place.
   Esc cancels. Undo/redo affects one placement. Repeated Ctrl+V places another
   independent copy. Plain clipboard text and drawing primitives also work.
4. Use the A toolbar button or Tools > Text for a new note; click to place it.
5. Tools > Depth or Designation: select the first/last parallel members.
   Consecutive identical designations get (N) designation labels and filled
   outward arrows. Horizontal members get a vertical bar and rotated text.
   Drag a selected square grip or Ctrl+Shift-drag the line/text. Double-click
   for properties. Multiple runs from one selection move as one chain;
   create separate bars for independently movable runs.
6. Display > Match Sample 2 colors applies yellow text/dimensions, red joists,
   purple beams and gray grids. Match video gridlines retains the reviewed
   long/short pattern. Undo restores prior settings.
7. Save/reopen the project; export DWG. Sample-DWG/text-bars contains native
   AutoCAD 2013/2018 drawings. Inspect/edit text, styles, rotation, arrowheads,
   layer visibility and plot fitting in AutoCAD. Save and reopen your changes.

The release retains V28 additional TB pages, per-page templates, native xrefs,
references-only transfer, page numbering and grouped/above dimension labels.
Sample-DWG also includes 22 baseline drawings and a combined workbook.
Keep References subfolders with their host drawings.

All studies are synthetic, not engineered customer deliverables. Numeric-depth
mode, source font/default catalogs, separate per-run grips and exact pixel
parity remain open. Literal notes do not change structural properties.
Native text font files must be available on the target CAD machine.

Guide: docs/38-text-designation-bars.md.
Feature inventory: docs/33-sample2-feature-audit.md.
Reviewed source frames: research/reviews/v29/review-index.json.
Schema 15; transfer profiles format 2. Older supported projects still load;
legacy notes and piece-mark bars retain their saved behavior.

553 regression checks passed. 24 DWGs passed independent LibreDWG verification;
text/bar entities, baseline pages/templates/xrefs and the combined workbook
also have specific independent checks. See Verification and package-manifest.json.
The pinned ACadSharp native ATTRIB correction and MIT notices are retained.

Windows UI/input/clipboard/DPI and actual AutoCAD acceptance have NOT run on
this Mac. Review-Windows-UI.cmd prepares captures through 110; actual OS input
and visual comparison remain manual checks. Review-AutoCAD.ps1 audits copies.
This is an unsigned development build. Engineering approval and every remaining
feature from the recordings are not claimed complete.
