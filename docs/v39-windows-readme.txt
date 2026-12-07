JOIST DETAILER V39 — PHASE 1 WINDOWS X64 BUILD

Easiest launch: run JoistDetailer-Setup-v39.exe on Windows.
Portable alternative: extract the ENTIRE ZIP, then run JoistDetailer.exe at its ROOT.
Keep all extracted files together. The runtime is included.
This unsigned x64 Windows build does not execute on macOS.

PHASE 1 SOFTWARE SCOPE
The agreed Phase 1 software scope is implemented under the documented assumptions.
Windows execution, AutoCAD acceptance and engineering/team approval remain open.
Exact visual equality and unexercised original-app behavior are not established.
See docs/57-phase1-closeout-audit.md and docs/41-phase-1-acceptance.md.

NEW IN V39
- Family/depth candidate requests such as 24K, 24KCS, 24LH and 52DLH.
- Persistent engineering review after geometry/property changes, explicit exception retention and Undo.
- Engineering warnings in custom-template DWG reports, with grouped member quantities.
- O / right-click Item Offset for beams and joists, side preview and beam-to-joist conversion.
- Repeated joists use the selected member's separate bearing stations and signed offsets.
- F2 grid-dimension label dragging no longer stops at an absent member-label hit.
- Recovery files preserve the required project schema for all saved features.

VERIFICATION
986 regression checks; 48 DWGs independently read; 15 workbooks independently checked.
Sustained core edit/Undo/Redo/save/recovery checks and 2,000-member cases passed.
Verification/ contains reports. package-manifest.json lists payload hashes.
The Windows UI and AutoCAD helpers are supplied; those applications did not run on this Mac.
See docs/58-phase1-v39-delivery.md for the test steps and precise scope.

The setup installs per user, creates shortcuts and registers an uninstaller.
Keep project files outside the application folder and back them up before testing.
