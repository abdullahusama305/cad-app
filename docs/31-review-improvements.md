# V22 — reviewer improvements

Implementation report, 2026-10-26. The change request is the supplied **Additonal Instructions.pdf**, pp.1–11. This document describes the rebuilt app, not additional observed behavior of the original software.

Historical V22 report. [V23](32-reference-properties-and-acceptance.md) adds published AISC properties, preserves exact HSS source contexts, extends acceptance helpers and records a complete sampled chronology review. V22 acceptance statements below remain historical; V23 still does not claim Windows or AutoCAD execution.

## Implemented

| Review requirement | V22 behavior | Verification |
|---|---|---|
| Official designation validation | Exact-name library: 1,904 AISC source records and 346 SJI K/KCS/LH/DLH records. Separate categories; no generated name combinations, suffix stripping or automatic substitutions. | Source inventory, positive/negative assignments, atomic rejection, persistence, audit exports. |
| Unsupported entries | Exact requested error; explicit retention as UNVERIFIED/nonstandard, or rejection. Existing unmatched project entries remain unverified. | New/edit/batch paths and stale acknowledgements. |
| Existence versus suitability | VERIFIED refers to catalog identity only. Project suitability stays ENGINEERING REVIEW REQUIRED unless covered by a separate, limited reference check. | UI messages, DWG warnings/labels and Excel audit. |
| Provenance | Source URL, edition, source record/page, SHA-256 and verification date; published properties remain separate from entered dimensions and calculated lengths. | Saved project and Designation Audit worksheet round trips. |
| Appearance and zoom | Black default canvas, compact Arial Narrow drafting text, fixed DIP text/ticks/grid bubbles, fixed screen layout for leaders, callout symbols and schedule rows. Geometry still zooms in model units. | C#/XAML build; actual WPF zoom/DPI acceptance pending. |
| Arbitrary grid rotation | Whole system or selected axis, exact 0–360° angle, direction, typed/picked pivot, preview/apply/cancel. Linked columns, beams and joists follow. | 37.25° pivot tests, inverse/quadrant rotations, precision, dependency protection and native rotated DWG. |
| Visibility/layers | Saved independent columns, beams, joists, girders, walls, dimensions, labels, grid lines, grid marks, construction and other layers; show all. No geometry or BOM deletion. | Save/reopen, quantity invariance and native DWG layer flags. |
| Construction references | Horizontal, vertical, angle/length or exact endpoints; pick snapped points, move, rotate, hide, delete; convert a non-first grid axis to a construction line from its right-click menu or Tools. | Geometry, reference updates, invalid deletion rollback, plan copying. |
| Column placement | Click, coordinate edit, grid attachment, move, copy and assembly transforms require real intersections. New columns store reference IDs. | Free placement and offset rejection; target linking; moved-reference propagation. |
| Dimensions | Individual/overall grid dimensions, dragged intervening grid chains, mixed beam/joist spacing chains, designation bars, aligned/H/V point dimensions, extension origins and movable linked dimension lines. | Decimal measurements, angled/parallel cases, mixed-member chains, native DWG dimension blocks and Excel reconciliation. |

The original videos demonstrate fixed readable grid marks and axis substitution [S2V01-sample2@0:45], bubble/label editing [S2V02-sample2@0:20], grid chains and alignment [S2V04-sample2@0:30], mixed beam/joist spacing [S2V15-sample2@0:54], retained nonstandard designation prompts [S2V16-sample2@1:30], and designation bars [S2V17-sample2@0:42]. These are targeted evidence anchors, not a claim that every video instruction has received final acceptance testing.

## Approved reference snapshots

- [AISC Structural Steel Dimensioning Tool](https://www.aisc.org/aisc/solutions-center/structural-steel-dimensioning-tool/): all 238 published category pages reachable through its embedded AISC tool were captured on 2026-10-26. The 1,904 records include repeated names in different source contexts. They are not 1,904 unique section designations. Exact source URLs are retained. Physical dimensions/weights not reliably captured remain **unknown**; a name is never parsed into a fabricated physical property.
- [SJI 45th Edition catalog](https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf): SHA-256 `c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029`. Exact-name index: 63 K, 40 KCS, 165 LH and 78 DLH. Existing limited ASD screening uses 6,158 K/LH rows across 228 designations. DLH/KCS name recognition does not provide load selection. Girder panel/load notation is retained intact for engineering review; no finite girder catalog is inferred from a naming convention.
- Re-extracting the approved full catalog corrected two previous component-PDF values: 28LH07 at 54 ft, total ASD load **316 plf**; 32LH09 at 59 ft, L/360 load **198 plf**. LH source page references were also updated. See `research/references/review-v22/sji-row-comparison.json`.
- The existing limited seat-depth rules now cite the approved full catalog: Table 5.4-3 printed p.48/PDF p.54 and COSP Table 2.2-2 printed p.181/PDF p.187. Both pages were visually checked. Records referencing the older component sources become stale; reapply after review. Engineering limits from V21 still apply.

`tools/build_approved_designations.py` rebuilds the embedded name index from the captured records. `tools/extract_sji45_reference.py` extracts and cross-checks ASD rows against companion LRFD tables. No online service is required when using the packaged app.

## Windows test exercise

1. Extract the entire V22 ZIP on x64 Windows and launch `JoistDetailer.exe`. Open **? → Load V22 review improvements demo**. Keep `Samples` beside the EXE.
2. The roof grid is rotated 30°. Four columns retain intersections, two beams follow the columns, and five 24K8 joists follow their supports. The synthetic geometry demonstrates workflow, not a reviewed building design.
3. Open **Tools → Approved designation library**. Search `W24x55`, `24K8`, `14KCS3`, and a DLH source entry. Check source details and unknown property fields. Try `W24x9999` in a member editor; reject it, then explicitly retain it and check UNVERIFIED in the export. `W24X55` is intentionally not silently normalized to `W24x55`.
4. **Tools → Rotate grid / reference system**: enter 37.25°, pick/type a nonzero pivot, preview, cancel. Confirm no change. Apply and Undo. Rotating an individual axis with dependent parallel dimensions is blocked until those dimensions are removed.
5. **Display → Elements to display** (also **Layers and marks**): toggle grid marks, labels and structural layers independently. Show all and reopen the saved project. The construction layer starts hidden in the demo; enable it before snapping to it.
6. **Tools → Construction lines**: pick endpoints or enter an exact angle/length; add crossing guides. Place a column at their intersection, then edit a guide. Try placing away from an intersection, moving the column to free space, and deleting its guide: each must reject without partial changes. A copy must target another valid intersection.
7. Use **Dimension chain between axes** by dragging first to last. Use **Member spacing chain (beams / joists)** to drag across a parallel row. Use **Member designation bar** for the same sweep. Select a result and drag its square grip to move the annotation line. Use point dimensions with Horizontal, Vertical or Aligned direction. Confirm measurements remain stable after zoom and member edits.
8. At several zoom levels and 100%/150% Windows display scale, check bubbles, text, arrows, callouts, schedule rows, hit targets and overlap. Native DWG uses drawing/plot units; fixed screen annotations are a viewport behavior.
9. Export DWG and Excel. Open `Sample-DWG/review-workflow-demo.dwg` in the target AutoCAD version; inspect the 600-inch rotated dimension, extensions, editable entities and layer states. Run AUDIT, edit/save/reopen, and plot. Compare the `Designation Audit` worksheet with the exact original member names.
10. Run `Review-Windows-UI.cmd`. Stages 81–85 capture the V22 plan and dialogs. Its output belongs under `%LOCALAPPDATA%\JoistDetailer\UI-Review`. This harness has been built but has not been executed on the macOS build host.

## Build and export verification

V22 (`0.22.0`) release build: **zero warnings/errors; 420 regression checks passed**. Self-contained Windows x64 publish completed. The packaged EXE was checked as PE AMD64. ZIP CRC and every packaged SHA-256 were verified.

Independent LibreDWG reads passed for **16 sample DWGs, two complete-package drawings and 128 metadata-boundary drawings**. Independent openpyxl checks passed for **11 workbooks**, plus complete-package worksheet/cell/hash reconciliation. V22 checks independently reconstruct the rotated column intersections, compare exact source-name multiplicities/provenance, inspect all sample dimension blocks for finite coordinates, and confirm the 600-inch rotated dimension's displayed text without a static native text override. Reader diagnostic warnings are retained in the reports.

The audit and reports are in `outputs/v22-verification` and the Windows ZIP's `Verification` folder. These checks do not replace the pending acceptance items below.

## Remaining acceptance and boundaries

- Actual Windows launch, pointer/keyboard workflows, font/DPI/zoom appearance, and AutoCAD open/edit/save/plot acceptance remain **pending**. Cross-compilation and independent DWG reads do not establish these results.
- The archive contains 51 video sessions with transcripts and sampled frames. V22 used targeted transcript/frame review for the changes above. A fresh beginning-to-end audiovisual review of all 51 sessions and an exhaustive video-to-Windows acceptance matrix are **not complete**. The PDF's final verification requirement must not be reported as satisfied yet.
- AISC physical properties not captured in the snapshot, full DLH/KCS load checks, manufacturer-specific girder/load notation, complete structural/connection design, and full-job engineer acceptance remain outside the verified calculations. Missing data is visible; no properties or capacities are fabricated.
- Existing legacy columns at free coordinates remain readable; creating/copying/repositioning a column must meet the new intersection rule. Add legitimate references before copying such a plan. References cannot be deleted or shortened past a linked column without resolving the dependency.
- Single-axis rotation can invalidate parallel dimensions or remove a column intersection. Those changes reject atomically. Alignment commands require a common rotation frame.
- New reference/layer/designation data saves as schema 11. Older executables cannot read schema 11; keep separate files when comparing builds.
- This is a development review package, unsigned and portable. Deck, customer template fidelity, installer/signing and production qualification retain their previously documented scope.

The native-dimension display block now uses explicit finite projected coordinates. This avoids zero-extension and rotated-intersection failures in [ACadSharp 3.8's block generator](https://github.com/DomCR/ACadSharp/blob/v3.8.0/src/ACadSharp/Entities/DimensionLinear.cs), while keeping a native editable dimension entity and its original reference points.
