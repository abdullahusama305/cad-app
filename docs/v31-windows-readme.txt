Joist Detailer V31 — Windows x64 test package
Version 0.31.0. Extract the entire ZIP, then run JoistDetailer.exe on Windows.
Keep the DLLs and folders beside the EXE. The desktop runtime is included.
A Windows EXE does not launch directly on macOS. This build is unsigned.

NEW IN V31
- Source-style Smart Sections Library: seven picture families, named entries,
  K/LH BD/clearance/SH values, shared EXT/type/BCX, notes and revisions.
- Left/right joist dropdowns and filtered picture selectors; batch assignment.
- Explicit column-face distance conversion for section 607.
- Live end values/lengths/BOM; fixed or following library revisions.
- Native section-name TEXT at joist ends and raw/resolved workbook sheets.
- Beam properties edit both column/grid/free attachments in one undo operation.

TRY IT
? -> Load smart-section and attachment study.
Libraries -> Smart sections gallery... opens the picture-based library.
Double-click a joist to change left/right sections; use its picture button.
Double-click B1 to edit both endpoints. Cancel must leave the model unchanged.
Synthetic demo: beam-to-beam OAL 40'-3"; column-supported OAL 39'-10".
Change library 1 EXT to 2" and Apply: following joists become 40'-4"; the fixed
revision remains unchanged. Undo restores it. Re-mark before exporting Excel.
For these unverified synthetic designations, DWG export requires Draft export.
Sample-DWG/smart-sections contains native 2013/2018 drawings and an XLSX.

VALIDATION
600 regression checks pass. 28 native DWGs and 3 workbooks independently checked.
Verification/ contains logs and reports; package-manifest.json records file hashes.
The patched native attribute dependency is retained with provenance and licenses.
Review-Windows-UI.cmd prepares screenshots/checks through 125 when run on Windows.
Review-AutoCAD.ps1 supports the separate AutoCAD acceptance workflow.
Neither Windows UI execution nor AutoCAD acceptance was run on the build Mac.

PHASE 1 STATUS
Phase 1 is NOT complete or production-approved. Estimated 70-75% implemented;
25-30% of delivery effort remains. Remaining work includes engineering/fabrication
rules, complete condition/attachment catalogs, customer workbook/template and
sample-job comparison, actual Windows/AutoCAD tests, and distribution acceptance.
Deck is a separate Phase 2. See docs/41-phase-1-acceptance.md for each requirement.
See docs/40-smart-sections-attachments.md for source evidence, supported behavior,
explicit assumptions, detailed test steps and limitations. Pictures are schematic.
Dimensions are entered; unknown values remain blank. No guessed capacity approval.

If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.
