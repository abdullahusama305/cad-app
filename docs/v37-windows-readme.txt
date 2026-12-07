JOIST DETAILER V37 — WINDOWS X64 TEST BUILD

Easiest launch: run JoistDetailer-Setup-v37.exe on Windows.
Portable alternative: extract the entire ZIP, then run JoistDetailer.exe at its root.
Keep all extracted files together. The runtime is included.
This unsigned x64 Windows build does not execute on macOS.

NEW IN V37
- Tools > Bridging reference layout: published minimum row counts plus chord-ry spacing calculation.
- Creates linked horizontal rows on both chords for confirmed level, uniform bays through 60 ft.
- Explicit chord-property source, span basis and material; no inferred capacity or automatic material selection.
- Tools > Bridging reference runs: review saved inputs and regenerate a complete run in one Undo step.
- Edits flag the whole run as stale; copied runs are independent. Stale runs block normal DWG export.
- Native DWG metadata and a Bridging References worksheet preserve calculations and current/stale status.
- Fixed linked-row duplicate detection across separate drawing plans and detach behavior for marking-aware rows.

TEST PROJECT
? > Load bridging reference study.
Expect three 24K10 joists at 30 ft, four rows at 6/12/18/24 ft, four pieces per row.
The synthetic chord ry = 0.5 in is a test input, NOT manufacturer data for 24K10.
See docs/47-bridging-reference-layout.md for supported boundaries and steps.
Sample-DWG/bridging-reference contains AutoCAD 2013/2018 DWGs and the workbook.

VERIFICATION
827 regression checks; 40 DWGs independently read; ten workbooks independently checked.
Verification/ contains reports. package-manifest.json lists payload hashes.
Review-Windows-UI.cmd includes captures 156–158 for the new workflow.
Review-AutoCAD.ps1 supports native-application acceptance.
Windows, AutoCAD and actual installer execution remain unverified on this Mac.

PHASE 1 STATUS
Incomplete: remaining video/catalog behaviors, engineering and fabrication rules,
complete customer-project reconciliation, Windows/AutoCAD and detailing-team acceptance.
See docs/41-phase-1-acceptance.md for the requirement-by-requirement checklist.
This planner does not check member capacity, uplift, erection, connections or anchorage.

The setup installs per user, creates shortcuts and registers an uninstaller.
Keep project files outside the application folder and back them up before testing.
