Joist Detailer V34 — Windows x64 test package (0.34.0)

EASIEST START: Run the separately supplied JoistDetailer-Setup-v34.exe on Windows.
It installs this package with its runtime and creates Desktop/Start menu shortcuts.
Installation and uninstall still need a Windows pilot; the build is unsigned.

PORTABLE START: Extract this ENTIRE ZIP. JoistDetailer.exe is in the TOP-LEVEL
extracted folder, beside README-FIRST.txt. Keep the DLLs and subfolders with it.
No separate .NET installation is needed. Windows EXEs do not run on macOS.

NEW
- Explicit section formulas and signed rounding; following/fixed revisions,
  propagation, re-marking, persistence and workbook traceability.
- Entered beam gauge, studs/spacing/symbol, orientation, HSS inversion and levels.
- Sample-style Joist BOM Print tab with sequence quantities and total formulas.
- Charlotte sample: all 18 rows' end fields, 91 joists and 14 note definitions.
- Windows per-user setup, shortcuts and uninstall (separate setup EXE).

TRY: ? -> Load Phase 1 rules and beam study.
Libraries -> Smart sections gallery -> G-WALL r2 -> Rules...
Following G1: OAL 82'-6 1/2". Fixed G2: OAL 82'-7". Each quantity 1.
Open B1 properties, export Excel, save/reopen and test revision/undo.
Use Draft export for synthetic examples with unverified designations.
Sample-DWG/phase1 contains the ready-made DWGs and workbooks.
See docs/44-phase-1-delivery.md for the full guide and recorded assumptions.

VALIDATION
744 checks pass. 34 DWGs and seven workbooks independently checked.
Verification/ has logs; package-manifest.json records file hashes.
Review-Windows-UI.cmd contains captures through 146 for execution on Windows.
Review-AutoCAD.ps1 supports the separate AutoCAD workflow.
Neither Windows UI/installer execution nor AutoCAD acceptance ran on the Mac.

STATUS
Phase 1 is not yet fully complete or production-approved. The exact remaining
requirements are in docs/41-phase-1-acceptance.md: remaining engineering/source
semantics, complete customer project reconciliation, Windows/AutoCAD execution
and team review. Entered beam fields do not calculate stud capacity/distribution,
level attachments or orientation geometry. Section formulas are explicit project
rules, not recovered manufacturer defaults. Deck is Phase 2.

Startup log: %LOCALAPPDATA%\JoistDetailer\startup-error.log
Installed folder: %LOCALAPPDATA%\Programs\JoistDetailer\0.34.0
