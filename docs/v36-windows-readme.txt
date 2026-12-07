JOIST DETAILER V36 — WINDOWS X64 TEST BUILD

Easiest launch: run JoistDetailer-Setup-v36.exe on Windows.
Portable alternative: extract the entire ZIP, then run JoistDetailer.exe at its root.
Do not run from inside the ZIP, and keep all extracted files together.
The runtime is included. This unsigned x64 Windows build does not execute on macOS.

NEW IN V36
- Numeric depth in Depth or Designation bars, with explicit unknown labels.
- Design marks… entry and Use design marks with conflict/issued-mark checks.
- Opt-in linked bridging attachments distinguish piece identity and invalidate old marks after changes.
- Tools > Joist bearing elevations: linked beam levels, bearing station interpolation, explicit vertical offsets, preview and detach.
- DWG metadata and Excel sheets preserve resolved elevations, marks and bridging attachment identity.

TEST PROJECT
? > Load connected detailing study.
Expect DJ1/DJ2/DJ3; rises 0, -15, -30 inches; one (3) 24-inch bar; bridge attachment counts 1,2,1.
This is synthetic geometry, not an approved structural design.
See docs/46-connected-detailing-workflows.md for steps and exact policies.
Sample-DWG/connected-workflows contains AutoCAD 2013 and 2018 DWGs and the workbook.

VERIFICATION
798 passing regression checks; 38 DWGs independently read; nine workbooks independently checked.
Verification/ contains reports. package-manifest.json lists payload hashes.
Review-Windows-UI.cmd runs the opt-in Windows UI harness through capture 155.
Review-AutoCAD.ps1 supports the native-application acceptance workflow.
No Windows, AutoCAD or actual installation execution has been claimed from this Mac.

PHASE 1 STATUS
Still incomplete: remaining video/catalog behaviors, unsupported engineering cases and fabrication rules, complete customer-project reconciliation, Windows/AutoCAD and detailing-team acceptance.
See docs/41-phase-1-acceptance.md for the requirement-by-requirement checklist.
Unknown engineering data is not replaced with guessed capacities or hardware.

The setup installs per user, creates shortcuts and registers an uninstaller.
Keep your project files outside the application folder and back them up before testing.
