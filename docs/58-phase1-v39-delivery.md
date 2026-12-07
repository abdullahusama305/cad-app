# V39 — Phase 1 software delivery

The agreed Phase 1 software scope is implemented under the documented drafting and reference assumptions. The [requirement audit](57-phase1-closeout-audit.md) maps all thirteen baseline requirements, the reviewer additions and the identified video workflows to code and evidence. Actual Windows use, target AutoCAD acceptance, engineering approval and exact original-app visual equivalence remain unverified; these are recorded in [the acceptance checklist](41-phase-1-acceptance.md).

## What this final implementation pass fixes

| Change | Result |
|---|---|
| Family/depth requests | `24K`, `24KCS`, `24LH` and `52DLH` find passing published candidates using explicit span/load inputs. An unavailable depth such as `24DLH` receives an explanation without substituting another name. |
| Current engineering review | Support, grid and bulk edits refresh a persistent issue banner. The review table exposes failed/missing checks, expired acknowledgement and source status; retention requires an explicit decision, reviewer and reason. Undo restores the complete last transaction. |
| Template-based DWG reports | Numeric engineering issues and retained/expired exceptions remain in reports even with a custom title block. Identical issues group with member quantities. |
| Shared Item Offset | A selected beam or placed joist opens the count/spacing dialog with **O** or right-click → **Offset…**. Beam-to-joist conversion uses explicit bearings/properties. A side preview commits one undoable operation. |
| Repeated placement | Separate-station runs start after the selected joist's actual start/end stations, preserving each signed step and bearing offset. |
| F2 grid labels | A click that misses member labels reaches the grid-dimension label handler instead of being consumed. |
| Recovery compatibility | Autosaves use the same minimum project-schema preparation as ordinary saves, preserving live state and protecting newer fields from older readers. |

Source comparisons and scope are in [engineering selection](54-engineering-selection-review.md), [shared offset](55-shared-item-offset.md) and [recovery compatibility](56-recovery-version-acceptance.md). Unexercised radial/arc offset semantics and the original automatic first-joist defaults are not claimed implemented.

## Run and exercise the build

Run `JoistDetailer-Setup-v39.exe` on Windows. It contains the runtime and application files. The portable alternative is `JoistDetailer-Windows-CAD-v39.zip`: extract the complete archive and run **JoistDetailer.exe at its root**. Keeping only the application EXE is insufficient for the portable build. This Windows x64 release is unsigned and does not run as a macOS application.

1. Open the supplied beam-workflow study. Select a beam or placed joist, press **O**, enter count and spacing, then pick a side. Try cancel and Undo.
2. In Joist Properties, provide service loads and explicit SJI table inputs. Find and select a candidate for a depth/family request. Cancel should leave the drawing unchanged.
3. Edit a bearing or load and inspect the engineering banner and review table. A retained exception stays a failed/unsupported check; changing its inputs expires the acknowledgement.
4. Try a separate-station repeated run and an F2 grid-dimension label drag.
5. Open the Charlotte car-wash replay from **?**, export its DWG/BOM, save, reopen and compare. The source fixture represents twelve placed joists; the separate full Charlotte BOM fixture reconciles 18 marks and 91 pieces.

The packaged `Review-Windows-UI.cmd` includes the new dialogs, production offset event path, cancel/selection/Undo, station repeat and F2 rendered hit tests. Those WPF cases were authored and compiled on this Mac, but not executed here. `Review-AutoCAD.ps1` supports native application audit/save/reopen testing; interactive editing and physical plotting still need review.

## Verified evidence

- Solution build: zero warnings and zero errors; **986 regression checks passed**.
- **48 native DWGs** read successfully by an independent reader; **15 workbooks** checked independently. Five workbook import/recalculation/render scripts passed, and regenerated Charlotte print previews were visually inspected.
- Shared core/workspace session: **120 committed edits, 132 Undo/Redo pairs and 12 save/recovery checkpoints** on 100 joists, with exact snapshot comparisons and BOM/engineering projection checks. Separate 100/1,000/2,000-member cases passed edit propagation, Undo and recovery checks. These are host measurements, not Windows rendering benchmarks.
- Package and installer verification reports are delivered alongside the archives. Payload verification checks hashes and the actual embedded ZIP; it does not establish Windows shortcuts, registry integration, launch or uninstall behavior.

The current reports are in `outputs/v39-verification/`, with portable/installer verification under `dist/v39-*-verification.json`. The packaged `Verification/` folder contains the automated output evidence. No test count is presented as a percentage of engineering or customer acceptance.
