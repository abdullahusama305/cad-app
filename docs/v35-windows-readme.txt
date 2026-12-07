Joist Detailer V35 — Windows x64 test package (0.35.0)

START: Run the separately supplied JoistDetailer-Setup-v35.exe on Windows.
It installs the application/runtime and creates Desktop and Start menu shortcuts.
The build is unsigned. Windows launch/installation acceptance is still pending.

PORTABLE: Extract this ENTIRE ZIP and run JoistDetailer.exe in the top-level
folder beside README-FIRST.txt. Keep the DLLs and subfolders together.
Windows EXEs do not launch directly on macOS.

NEW: Geometric stud layouts from spacing and end clearances; automatic quantity
updates; linked beam end levels; drawn-length percentage; source-backed gauge
and inverted HSS/channel widths; compact beam dialog; fix for attached joist
lengths after editing a free beam.

TRY: ? -> Load beam spacing and levels study.
B1: 10-foot reference length, 12-inch spacing, 6-inch end clearances = 10 studs.
80% drawn length shows X=12 to 108 inches and 8 symbols; quantity remains 10.
Left elevation 12 feet; right elevation 14 feet 6 inches via linked plans.
B2: HSS10x6x5/8 displays 10-inch width when inverted and 6 inches otherwise.
Double-click B1, use Calculate..., change spacing/levels/percentage, preview,
OK/Cancel, Undo/Redo and save/reopen. Export Draft DWG and Excel to compare.
Use the Beam Details, Beam Layout and Beam Stud Layout workbook tabs.
Sample-DWG/beam-workflows contains ready-made native DWGs and the workbook.
See docs/45-beam-layout-levels.md for assumptions and complete test steps.

VERIFIED: 767 regression checks; 36 DWGs and eight workbooks independently checked.
Installer payload extraction and repeat-install file preservation are checked.
Verification/ includes logs and package-manifest.json lists file hashes.
Review-Windows-UI.cmd includes captures through 149; Review-AutoCAD.ps1 is supplied.
Neither Windows UI/installer execution nor AutoCAD acceptance ran on this Mac.

STATUS: Phase 1 is still incomplete. The stud layout is geometric, not a capacity
calculation. Original calculation/symbol semantics, Near/Far asymmetric graphics,
automatic joist slopes from beam elevations and further engineering/customer
reconciliation remain. See docs/41-phase-1-acceptance.md. Deck stays in Phase 2.

Startup log: %LOCALAPPDATA%\JoistDetailer\startup-error.log
Install folder: %LOCALAPPDATA%\Programs\JoistDetailer\0.35.0
