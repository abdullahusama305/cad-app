# V13 — remaining detailing tools and Windows review build

Implementation record, 2026-10-16. Build **0.13.0**. This increment delivers
additional detailing interactions; it does not certify structural design or
complete all Phase 1 acceptance gates.

## Implemented workflows

| Workflow | Delivered behavior | Boundary / implementation choice |
|---|---|---|
| Move / copy / offset | Preview selected supports and joists, exact X/Y translation, 1–1000 repeated copies, optional inclusion of joists between two selected supports. One Apply / Undo transaction; collision, bearing, extent and stale-preview checks. | Select all desired supports explicitly. Copies detach grid links, remap column links when their columns are also copied, and use fresh temporary joist marks. Annotations are not copied with assemblies. Axis-aligned bearing geometry only. |
| Beam-to-joist run | Use a selected beam's start/end coordinates, explicit bearing supports and a joist property prototype; initial offset, repeat vector and count. Preview before Apply; optional source removal with dependency guards. | The prototype supplies recorded end/designation/load properties. No beam section-to-joist capacity conversion is inferred. Reference lengths recalculate from bearings. |
| Smart Sections gallery | Search names, condition codes and descriptions; support-kind filter; only-applicable-to-selection filter; left/right/both assignment; original schematic and recorded values; atomic batch preview. | Conditions and applicability come from project-owned templates. Empty applicability means unrestricted. Restricted templates require placed joists with matching bearing support kinds. No production condition library is bundled. |
| Shared-template revisions | Optional **Follow future revisions** at assignment; preview affected/issued members before revising. Following ends receive the new values/reference; fixed assignments and issue archives retain old revisions. | Fixed is the default. Incompatible revisions reject atomically. Changed fabrication properties require re-marking. Manual end edits detach that end's template/follow policy. No silent rewrite of historical issues. |
| Member display / F2 | Show/hide marks and sections; recorded support widths with edge lines; start/midpoint/end anchors, rotation and exact offsets. F2 toggles direct label dragging; Esc exits; dragging changes only labels. | Width must be entered or assigned from a descriptive imported shape. Width edges are schematic, not detailed cross-section geometry. Label settings are excluded from fabrication equality. |
| Column attachments | Beam/wall/girder endpoints follow a same-plan column plus exact offsets. Grid → column → support → joist changes propagate in one transaction. | Explicit links replace a grid link for that endpoint. Columns cannot follow other columns. Invalid/skew geometry and dangling links reject. |
| Support dimensions | Selected parallel beams/walls/girders produce linked exact spacing chains, updated after geometry edits; native DWG dimensions. | Select at least two members and enter the dimension-line coordinate. DWG dimensions are editable but not associative after handoff to AutoCAD. |
| Bridging metadata | Manual Top / Bottom / Both plane and division fields, visible in canvas/DWG text and Excel schedule. | These fields do not determine row counts, size, anchorage or structural suitability. |
| Persistence / outputs | Schema 3 for new detailing fields; reads schemas 1/2; condition/support/follow metadata in the nine-sheet workbook; updated DWG and sample project. | Older builds reject schema 3. Save separate project copies when comparing versions. |

## Recording evidence and design choices

The evidence below motivates each workflow. Dialog organization, preview guards,
exact translation rules and opt-in revision policy are our implementation choices,
not claims of identical legacy behavior.

| Evidence | V13 relationship |
|---|---|
| Smart-section condition picture and left/right values `[S2V19-sample2@1:25]` `[S2V19-sample2@3:33]` | Searchable condition gallery with an original generic schematic and numeric values; no copied proprietary illustration. |
| Support-dependent conditions `[S2V22-sample2@2:49]` `[S2V23-sample2@1:00]` | User-defined typed applicability and selection filtering. |
| Shared section edits affect assigned members `[S2V22-sample2@1:32]` `[S2V24-sample2@0:53]` | Explicit follow-current opt-in, impact preview and retained issue snapshots. |
| Offset a beam into a joist run `[S2V15-sample2@1:56]` `[S2V15-sample2@2:50]` | Beam geometry plus explicit bearings/prototype/count/spacing. |
| Beam width/display controls `[S2V13-sample2@0:18]`; beam/column attachment examples `[S2V11-sample2@0:42]` `[S2V11-sample2@4:16]` | Recorded width display and explicit column links; no inferred section rules. |
| Label position mode and mark side `[S2V02-sample2@3:40]` `[S2V30-sample2@0:39]` | F2 drag plus explicit anchor/rotation/offset controls. |
| Bridging plane/type/division controls `[S2V17-sample2@2:50]` `[S2V17-sample2@3:33]` `[S2V18-sample2@1:01]` | Manual plane/division metadata only. |

Reviewed frames: `research/sessions/S2V19-sample2/frames/overview_00h01m25s.png`,
`research/sessions/S2V13-sample2/frames/overview_00h00m00s.png` and
`research/sessions/S2V15-sample2/frames/overview_00h02m50s.png`.
The classic shell remains; pixel-level parity has not been established on Windows.

## Test V13 on Windows

1. Extract **JoistDetailer-Windows-CAD-v13.zip** completely on x64 Windows.
   Open `windows-cad-preview-v13/JoistDetailer.exe`. The .NET runtime is included.
   Keep `Samples` and `ThirdParty` beside the EXE. Do not launch inside the ZIP.
2. Choose **? → Load V13 detailing demo**. It is synthetic, not engineering data:
   18 joists, two beams, two column links, a sample condition, width/rotated labels,
   linked beam/joist dimensions, manual bridging and archived issue A.
3. Select joists with Ctrl-click or a box. **Libraries → Smart sections gallery**:
   choose TEST CONDITION, Left/Right/Both, optionally follow revisions, Preview,
   then Apply. **Libraries → End-detail template table** revises the condition.
   Change revision to r2 and an extension; preview the affected members. Re-mark
   through **Tools → Joist piece marker** before ordinary export.
4. **Tools → Member labels and display** edits the selected labels. Press F2 and
   drag a label; verify member geometry stays fixed. Undo, then Esc to return.
   Width edges display only when a support has a recorded width.
5. Select both beams and both columns. **Tools → Move / copy / offset members**:
   Copy, X = `100'`, Y = `0"`, count 1, include contained joists, Preview, Apply.
   The new bay has temporary marks and independent support IDs. Undo restores
   the original drawing in one step. Save and reopen to check persistence.
6. Use a separate synthetic drawing with a beam reference line whose endpoints
   lie on two other supports to exercise **Create joist run from beam**. Choose
   those two bearings and an existing joist prototype; preview the resulting
   run. Invalid bearings, overlaps or removal of a depended-on beam must reject.
7. Select two parallel supports and open **Tools → Annotations… → Add**; choose
   SupportDimensions. For horizontal beams Start X sets the dimension line;
   for vertical beams Start Y sets it. Move geometry and check the spacing.
8. Open `Sample-DWG/detailing-workflow-demo.dwg` in AutoCAD. Check width edges,
   rotated labels, three dimensions, layers, bridging text and the locked
   layout. Run AUDIT, edit/save/reopen, and compare with the paired `.xlsx`.
9. Run **Review-Windows-UI.cmd** to capture the WPF shell and 37 review views.
   Reports appear under `%LOCALAPPDATA%\JoistDetailer\UI-Review`. The harness
   checks label mode, persisted movement and Windows exports as well as prior
   workflows. Review at 100% and 150% display scaling. Pointer-level drag and
   visual parity still require a real interactive check.

If startup fails, inspect `%LOCALAPPDATA%\JoistDetailer\startup-error.log`.
A Windows EXE does not run directly on macOS.

## Verification and remaining acceptance

Verification completed on the macOS build host: **210 tests passed**, Release
C#/XAML build with zero warnings/errors, self-contained Windows x64 publish,
six independent DWG reads (SUCCESS 0x0), and two nine-sheet Excel workbooks with
18-member quantity/length/metadata reconciliation. 381 recording citations resolve
across 51 sessions; the Charlotte benchmark remains 18 marks / 91 joists.
Windows execution and AutoCAD acceptance remain pending.

Release build, regression count, publish log and independent workbook checks are
saved in `outputs/v13-verification/`. Independent LibreDWG read results and hashes
are in `outputs/dwg-v13/validation/independent-checks.json`; SDK diagnostic warnings
remain documented in [native DWG compatibility](20-native-dwg-export.md).
`dist/v13-package-verification.json` records the final package checks.

Still required: approved production catalogs and worked end/slope/skew/bridging/
girder rules; final fabrication equality/rounding conventions; real customer
DWG/XLSX templates; full-job engineer acceptance; Windows/AutoCAD execution and
visual review; installer/signing. Advanced angled editing, structural shape/detail
geometry, automatic bridging and automatic tie classification are not implemented.
Deck remains Phase 2. See [open questions](06-open-questions.md) for unresolved rules.
