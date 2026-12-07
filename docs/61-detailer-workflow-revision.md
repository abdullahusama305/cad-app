# V42 — detailer workflow and performance revision

Implementation record for the additional civil-engineer feedback received 2026-11-11. Requirements: [verbatim supplied feedback](../research/references/engineer-workflow-revisions-2026-11.txt). This document describes the rebuild unless a source citation explicitly identifies the original software.

## Reference review

The three supplied drawing sets contain 23 sheets: Washington (12), Wisconsin Dells (6) and Charlotte (5). The [PDF drafting review](../research/reviews/v42/pdf-drafting-review.md) records sheet images, detailed crops, hashes, observed line/text hierarchy and limitations. The fixed physical weight/color definitions from [V41](60-engineer-feedback-revision.md) remain authoritative; raster appearances are not substituted for measured millimeter lineweights. Source marks and bridging tags are selectively bold, while dimensions and designations remain regular. Explicit user text styles remain authoritative.

The joist copy reference is **Item Offset**, with count, spacing, derived total, target options, OK/Cancel, followed by a side pick. [S2V15-sample2@1:59] [S2V15-sample2@2:50] The [interface/copy evidence](../research/reviews/v42/interface-and-copy.md) distinguishes visible fields from inferred or unsupported behavior. The rebuild retains this supported sequence and field order and adds multiple parallel source joists through the same path; that multiple-selection extension is an implementation choice, not a claim about an unseen original algorithm.

## Feedback coverage

| Feedback | Implemented behavior | Verification or boundary |
|---|---|---|
| PDF drafting practices | All drawing sheets reviewed; fixed line hierarchy/types, grid presentation, shared Arial, selective mark/bridging bold, ordinary dimensions and notes retained | PDF evidence, native output/text-style regressions; no blanket standards certification |
| Toolbar / Joist Modular | Common Joist → Copy → Move → Edit → Delete → Bridging → Dimension row; less frequent actions grouped into Framing, Drafting, Dimensions and Deck | XAML compile; source references above; live Windows layout remains unrun |
| 1, 3: Speed / large models | Immutable-snapshot BOM/engineering caches; indexed collision and selection paths; no-op batch edits avoid whole-project serialization; realistic mixed 500-joist workflow | Measured host benchmark, exact Undo/Redo and export checks |
| 2: Pan / zoom | Retained drawing reused during pan/hover; cursor-anchored proportional wheel delta; model-derived geometry and text reuse | Pure camera/hit tests; Windows scene-counter harness supplied; no measured Windows frame-rate claim |
| 4: Easy selection | Distance-ranked 10-DIP member picking, including label regions; Tab/Shift+Tab cycles nearby members | Indexed results checked against brute-force distances; no joist-first bias |
| 5: Immediate properties | Selected mark, designation, reference span, nearest parallel spacing and bearing names shown immediately; group count for multiple selection | Shared summary test; compiled Windows review hook |
| 6, 18: Intelligent consistent copy | Item Offset creates independent member IDs, several parallel joists in one transaction, collision checks and automatic marking | New copy cases plus existing fabrication identity/mark regressions |
| 7: Multiple selection | Existing window/group selection and batch designation/spacing/bridging; new quick multi-member Move and multi-joist Item Offset; direct mixed Delete | 50-member repeated moves, 100-member property change, existing batch specifications |
| 8: Move associations | Existing identities, marks, labels and bearings retained; linked bridging follows members; invalid bearing positions rejected atomically | Mixed-model linked moves and existing attachment tests |
| 9: Direct edit | Existing canvas/table double-click opens member properties; Enter and context Properties use the same route | Existing UI harness; actual pointer execution unrun |
| 10: Escape | Esc cancels pending placement/move/trim/extend/leader commands without committing; leader/curved-wall completion uses Enter | Snapshot-preserving cancellation checks and Windows harness |
| 11: Context menu | Compact Properties, Copy, Move, Delete, label editing and visibility actions; specialized geometry actions in a submenu | Actual menu handlers shared with toolbar; Windows execution unrun |
| 12: Shortcuts | Ctrl+Z/Y/S, Ctrl+C/X/V, C/O/M/Del/D/P/Z, T/E, Enter, Ctrl+E and F2; Ctrl+K search | See release readme; T trims drafting lines/arcs, E extends straight drafting/construction lines; member geometry uses its existing properties tools |
| 13: Quiet autosave | Recovery captures immutable state and writes in a worker; unchanged snapshots skipped; no recurring confirmation | Recovery format/atomic-storage regression coverage; old ConfirmAutoSave field retained only for file compatibility |
| 14: Open / save | Worker-based load and atomic file writing; edits during a save remain dirty and are not overwritten; overlapping saves coalesced | Snapshot/save/Undo/failure/retry tests and large project timing |
| 15, 20: Live changes | Model refresh updates drawing, property tables, labels, BOM and engineering state; caches invalidate on snapshot changes | Existing live projection regressions; no restart required |
| 16: Clear errors | Validation explains the required input or action; move/trim/extend report missing selection or invalid destination; failures preserve the model | New operation validation cases; no opaque error-code-only workflow introduced |
| 17, 19 and Delete bug | Select → Delete removes small selections directly, with one Undo. No deletion preview window. Confirm only 20+ removed items, unselected structural dependents or lost shared annotations | Threshold 20 is a stated rebuild policy; direct/cascade/shared/threshold regressions |
| 21: Duplicates | Exact per-plan geometry scan for joists/supports/grids; explicit consolidation of equivalent unissued members, linked references remapped; incompatible properties blocked | Geometry direction, semantic differences, visibility, issued identity and atomic Undo tests; named grid aliases require manual review |
| 22, 23: Search / common tools | Ctrl+K searches actual menu commands and invokes their real handlers; common tools remain on the compact main row | Search ranking/enabled-state tests; no duplicate command implementation |
| 24: No decorations | No decorative animations added; retained rendering targets drawing responsiveness | Implementation review |
| 25, 26: Whole workflow | Existing customer/sample replay plus mixed 500-joist open/copy/edit/move/bridging/dimensions/labels/BOM/sheets/save/reopen/recovery and outputs | Automated shared-engine sequence; live detailer click-count/Windows session acceptance remains external |
| Smarter crosshair | Compact central pickbox with horizontal/vertical arms, longer during commands; snap feedback and ordinary pointer in menus | Source-informed implementation; exact original cursor equivalence not claimed |

## Important interaction details

- Small deletion may remove a member's own attached note in the same Undo transaction. A support that would delete unselected joists, or an annotation shared with surviving members, triggers one confirmation. Cancel does not mutate the project.
- Equal fabrication members at different locations may correctly share a piece mark. New object identity and compatible piece grouping are separate requirements. Cleanup never forces all marks to be unique.
- “Nearest spacing” is a measured perpendicular distance to a parallel joist on the same bearing pair, not a design spacing or a new engineering calculation.
- Save receipts are captured on the UI thread, written from immutable data on a worker, then acknowledged on the UI thread. Saving while editing does not replace newer model content. Save metadata alone does not invalidate a pending drawing command; genuine model changes still invalidate stale previews.
- Duplicate cleanup is opt-in through **Tools → Review duplicate geometry**. It never merges distinct connections, levels, properties or issued member identities just because geometry overlaps. All changes remain one Undo.

## Verification and delivery

Coordinated verification: **1,470 passed / 0 failed**, solution build with **0 warnings / 0 errors**, **95 baseline native DWGs and 49 workbooks** independently checked, plus the separate 500-joist DWG/workbook. Thirteen native preview images and 18 selected workbook ranges were visually inspected; limitations are retained in their reports.

The final release records are in [V42 verification](../outputs/v42-verification/final-verification-summary.json), [mixed workflow measurements](../outputs/v42-verification/mixed-model-workflow-check.json), [selection measurements](../outputs/v42-verification/viewport-hit-performance.json) and [delivery verification](../dist/v42-delivery-verification.json). These records are generated from the final source and package, with hashes.

Windows x64 installer: `dist/JoistDetailer-Setup-v42.exe`. Portable package: `dist/JoistDetailer-Windows-CAD-v42.zip`; run **JoistDetailer.exe at the extracted ZIP root**, with its companion files. The synthetic mixed project is supplied as `Samples/mixed-model-500.joist.json`.

Windows UI/zoom/DPI, actual installer integration, printer output, AutoCAD open/AUDIT/edit/save and engineering/team acceptance remain unrun on this macOS host. Pure geometry and core timings do not prove live WPF smoothness. The [acceptance ledger](41-phase-1-acceptance.md) remains explicit about these external gates.
