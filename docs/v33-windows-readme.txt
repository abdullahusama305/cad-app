Joist Detailer V33 — Windows x64 test package
Version 0.33.0. Extract the entire ZIP, then open JoistDetailer.exe in the
TOP-LEVEL extracted folder (beside this README). Keep every DLL and subfolder
with it. The desktop runtime is included. This portable build is unsigned.
A Windows EXE does not launch directly on macOS.

NEW IN V33
- 66 section picture choices, including edge, bottom-bearing and girder families.
- Entered Edge/Offset and girder TH/Type/Side/TH2 fields with unknowns preserved.
- Named girder sections per end and in batches, fixed/following revisions,
  compatibility checks, explicit face distances, undo and re-marking detection.
- Girder section labels and recorded diagram values in native DWG; raw/resolved
  section assignments and parameter fields in Excel.

TRY IT
? -> Load edge and girder sections study.
Libraries -> Smart sections gallery... displays all 66 choices.
Tools -> Girder detailing and marks... opens the recorded girders and assignment actions.
G1 and G2 initially share mark G1, quantity 2, OAL 82'-7". Change G-WALL's EXT
from 2" to 3": following G1 becomes 82'-8" and needs re-marking; fixed G2 stays
82'-7". Preview, Apply, Undo, Save/Open, and compare the DWG/Excel output.
These are synthetic entered examples, not approved engineering defaults.
Use Draft export for their unverified designations.
See docs/43-edge-girder-sections.md for the full exercise and evidence.
Sample-DWG/edge-girder contains native AutoCAD 2013/2018 drawings and Excel.

VALIDATION
700 regression checks pass. 32 native DWGs and five workbooks independently
checked. Verification/ contains logs; package-manifest.json records file hashes.
Published model/export libraries match the tested binaries. The patched native
attribute dependency is retained with provenance and licenses.
Review-Windows-UI.cmd includes captures through 142 for execution on Windows.
Review-AutoCAD.ps1 supports the separate AutoCAD acceptance workflow.
Neither Windows UI execution nor AutoCAD acceptance ran on the build Mac.

PHASE 1 STATUS
Phase 1 is not complete or production-approved. Roughly three quarters of the
planned implementation is present. Source formula/rounding behavior, remaining
attachment/beam options, engineering/fabrication/bridging rules, customer output
reconciliation, actual Windows/AutoCAD tests and distribution acceptance remain.
Edge/Offset/TH fields record entered values; they do not infer fabrication or
connection calculations. New picture bearing mappings are documented rebuild
interpretations. Hole Type is excluded by the narrated workflow. Deck is Phase 2.
See docs/41-phase-1-acceptance.md for the current delivery checklist.

If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.
