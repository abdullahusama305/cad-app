Joist Detailer V32 — Windows x64 test package
Version 0.32.0. Extract the entire ZIP, then run JoistDetailer.exe on Windows.
Keep the DLLs and folders beside the EXE. The desktop runtime is included.
A Windows EXE does not launch directly on macOS. This build is unsigned.

NEW IN V32
- 26 smart-section choices: additional opposed, wall, girder-bearing and column
  conditions, plus a named SP Joist profile. Recorded two-column gallery style.
- Explicit centerline/face-gap/face-penetration references for ambiguous pictures.
- Duplicate a section independently or change its picture before applying a revision.
- Editable left/right joist supports and stations, refreshed condition lists,
  compatibility checks and explicit confirmation of new support face distances.
- Atomic length/skew/BOM updates, undo, saved attachments and re-marking detection.
- Beam endpoint X/Y defaults to Global, with optional attachment offsets.

TRY IT
? -> Load additional conditions and reattachment study.
Libraries -> Smart sections gallery... shows the library and 26-picture picker.
Double-click a joist to edit supports, stations and end conditions. A changed
support starts at station zero: enter the required station and check its X/Y.
An incompatible end remains flagged until you choose a compatible section or
Manual values. Confirm face distance explicitly when moving to a new support.
Try invalid text, Cancel, Undo/Redo and Save/Open. Re-mark changed joists.

Synthetic study horizontal overall lengths:
J1 / W-PEN wall: 49'-10 1/2". J3 / G-SEAT girder: 60'-3 1/2".
J2 / C-TOP column: 49'-8 1/2". Values are examples, not engineering defaults.
Double-click B1 to switch Global/Attachment offsets and edit both endpoints.
For these unverified synthetic references, DWG export requires Draft export.
Sample-DWG/conditions contains native 2013/2018 drawings and the workbook.

VALIDATION
639 regression checks pass. 30 native DWGs and 4 workbooks independently checked.
Verification/ contains logs and reports; package-manifest.json records hashes.
Published model/export libraries match the tested binaries. The patched native
attribute dependency is retained with provenance and licenses.
Review-Windows-UI.cmd includes captures/checks through 134 for execution on Windows.
Review-AutoCAD.ps1 supports the separate AutoCAD acceptance workflow.
Neither Windows UI execution nor AutoCAD acceptance ran on the build Mac.

PHASE 1 STATUS
Phase 1 is NOT complete or production-approved. Roughly 70-75% implemented;
25-30% of delivery effort remains. Still open: 608-611/700-series and special
girder gallery behavior, formula/edge/offset/rounding rules, full attachment and
beam options, automatic engineering/fabrication/bridging rules, customer output
reconciliation, actual Windows/AutoCAD tests and distribution acceptance.
Hole Type is excluded by the narrated workflow, not a mandatory missing feature.
Deck is Phase 2. See docs/41-phase-1-acceptance.md and the V32 guide:
docs/42-conditions-reattachment.md. Paired pictures do not create two joists.
Unknown dimensions remain blank; face distances are entered, never inferred.

If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.
