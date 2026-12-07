JOIST DETAILER V42 — DETAILER WORKFLOW AND PERFORMANCE

EASIEST INSTALL
Run JoistDetailer-Setup-v42.exe on a Windows x64 PC. It is distributed beside
the portable ZIP and includes the application and .NET desktop runtime.

PORTABLE ZIP
1. Right-click JoistDetailer-Windows-CAD-v42.zip and choose Extract All.
2. Open the extracted folder.
3. Run JoistDetailer.exe at the ROOT of that folder.
Keep all companion DLLs, runtime folders and Samples together. Do not run from
inside the ZIP or copy the small launcher alone.

V42 CHANGES
- Compact toolbar: Joist, Copy, Move, Edit, Delete, Bridging, Dimension.
- Copy Joist uses Item Offset: count, spacing, total, OK, then pick a side.
  Multiple selected parallel joists use the same workflow.
- Small selections delete immediately. Ctrl+Z restores the whole deletion.
  Large or cascading structural deletions have one confirmation.
- Retained drawing scenes, cached geometry and indexed member selection.
- Proportional wheel zoom, middle-button pan, CAD crosshair, nearby-hit cycling.
- Immediate mark/designation/span/nearest-spacing/bearing readout.
- Quiet background recovery and background file writing.
- Exact duplicate geometry review with conservative reference-preserving cleanup.
- PDF-informed bold marks/bridging tags; regular dimensions/designations.

COMMON SHORTCUTS
Ctrl+Z Undo; Ctrl+Y Redo; Ctrl+S Save; Ctrl+K Find command.
C Copy Joist; O Item Offset; M Move selected members; Del Delete.
J Joists; B Bridging; D Dimension; P Pan; Z Zoom extents.
T Trim a selected drawing line/arc; E Extend a selected straight drafting line.
Enter Properties; Ctrl+E Edit multiple members; F2 Edit labels.
Tab / Shift+Tab cycle nearby members under the pointer. Esc cancels.
Ctrl+C/X/V retain the general mixed drawing clipboard workflow.
Single-letter shortcuts are inactive while typing in text fields.

LARGE-PROJECT STUDY
Samples/mixed-model-500.joist.json contains 500 joists, girders, beams, columns,
bridging, grids, dimensions and deck. It is synthetic drafting/test data.
See docs/61-detailer-workflow-revision.md and Verification for results.

TESTING BOUNDARIES
This build is unsigned. Native Windows UI, live mouse/keyboard smoothness,
DPI/printer behavior and AutoCAD acceptance were not run on the macOS host.
Review-Windows-UI.cmd is included for the actual Windows UI checks.
The sample PDFs guide presentation; this is not a blanket certification of
structural drafting standards or engineering design adequacy.
