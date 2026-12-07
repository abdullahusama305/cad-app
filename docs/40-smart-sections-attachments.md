# V31 — smart-section library and beam attachments

Updated 2026-10-29. Windows package: `dist/JoistDetailer-Windows-CAD-v31.zip`.
This increment implements the supported attachment and gallery workflows. It does **not** close Phase 1 acceptance. See the [requirement-by-requirement closure checklist](41-phase-1-acceptance.md).

## Recorded workflow and implementation

O = visually observed; S = stated in narration. Sample dimensions demonstrate input relationships, not engineering defaults or approved fabrication rules.

| Workflow | Evidence | V31 behavior |
|---|---|---|
| Beam properties | O [S2V11-sample2@0:42] [S2V11-sample2@4:16] | Compact General and paired endpoint controls. Edit mark, division, section, flange-width override and both attachments together. Length updates from the entered geometry. |
| Smart Sections Library | O [S2V19-sample2@1:25] [S2V19-sample2@3:33] | Add Smart Section, Current Section picture, Defined Sections table, Joist K/LH, Girder and Rounding groups, Notes, Apply and Close. The group order and field names follow the recording. |
| Picture selection | O [S2V19-sample2@1:45] [S2V19-sample2@2:03] | Scrollable two-column tiles. Supported codes: 600, 600a, 600b, 600c, 600d, 600e and 607. Original vector schematics approximate the recorded colors and dimensions. |
| Named section and family inputs | O/S [S2V19-sample2@3:33] [S2V19-sample2@4:08] | Named, revisioned library sections; shared EXT, Type and BCX; separate K/LH BD, Min. Clear and SH; notes persist. KCS uses the K input column as a rebuild choice, not a capacity assertion. |
| No-hole selection | O/S [S2V21-sample2@3:56] [S2V21-sample2@4:08] | 600b/600c disable SH in the library and assigned joist editor. Unknown SH remains blank. |
| Per-end assignment | O/S [S2V21-sample2@1:24] [S2V21-sample2@1:39] [S2V23-sample2@1:00] | Left/right joist selectors plus picture buttons; lists use the actual bearing kind and supported designation family. Batch assignment has an impact preview and one undo step. |
| Column-face inputs | O/S [S2V23-sample2@0:20] [S2V23-sample2@1:20] [S2V23-sample2@2:55] | Code 607 accepts the explicit centerline-to-face distance along each joist. Resolved EXT = −(distance + face gap); SH and BCX add that distance when known. |
| Updates and section labels | S [S2V21-sample2@2:03] [S2V21-sample2@2:15] [S2V22-sample2@1:43] | Assigned values feed overall lengths and live BOM. Following ends update on a new revision; fixed ends retain the assigned revision. Section names appear at member ends in the canvas and as editable DWG TEXT. |

## Behavior and boundaries

| Area | Implemented / explicit boundary |
|---|---|
| Beam endpoints | Free global coordinates, existing columns on the same plan, or X/Y axes in an existing reference system. Column values are offsets from the column center; grid offsets use the reference frame. Links remain live through later geometry edits. Both endpoints commit atomically. |
| Column distance | An entered distance measured along the joist. It is **not** inferred from an HSS/W name, flange width or column rotation, and does not automatically change when that section is edited. Users must update it when its basis changes. |
| Library transactions | Add creates an unsaved local draft; Apply saves a revision and updates opted-in ends. Close/Cancel without Apply leaves the project unchanged. Switching selected rows discards unapplied field edits. Undo restores each applied operation. |
| Revisions and marking | A fixed revision still supplies the matching K or LH values if designation family changes. Follow updates is optional. Resolved dimensions, revision and face distance affect piece identity. Relevant changes require re-marking; archived issue snapshots remain unchanged. |
| Manual values | Choosing Manual clears that end's library link and retains its entered values. Editing an end dimension or connection clears its reference on acceptance. Connection fabrication is edited separately. |
| Unknowns | Blank BD/Clear/SH/BCX stay unknown. A new section starts with explicitly displayed zero EXT; the user supplies dimensions. Pictures do not provide capacities, bolts, welds, weights or structural approvals. |
| Source controls not implemented | F formula, Edge, Offset, hole-type mapping, gallery girder fields and rounding behavior remain disabled or absent. These controls are visible in the source library, but their calculation rules are not established [S2V19-sample2@1:25]. The separate girder/connection editors remain available. |
| Additional picture families | The source also shows codes 706a, 707, 707a, 707b, 708a and 709a [S2V19-sample2@1:55]. They are not represented as completed conditions. The T.J. assignment tile is visible [S2V23-sample2@1:00]; existing tie-joist classification remains separate because its relationship to this tile is unknown. |
| Additional beam fields | Source Gauge, Orientation, Shear studs, Level and Drawn Length controls are visible [S2V11-sample2@4:16]. This increment does not infer their calculation or attachment behavior. Beam-to-beam connection choices and full legacy support-end adjustments remain open. |
| Output | Project schema 17 adds optional smart profiles and per-end face distance. Null distances preserve legacy template fingerprint serialization. Existing manual templates remain compatible. Excel adds Smart Sections and Smart Section Assignments with raw family inputs and resolved end values. |
| Drawing choices | End labels use a 6-inch model text height, 18-inch maximum inset and 6-inch normal offset. These are rebuild drawing choices, not recovered original constants. They share MEMBER_LABELS visibility. Existing gridline patterns are preserved. |

Source frames and hashes: [review index](../research/reviews/v31/review-index.json). Windows rendering has not been compared with these frames on a running Windows build; pixel-identical parity is not claimed.

## Test the build

1. Extract **all** of `JoistDetailer-Windows-CAD-v31.zip`. Run `JoistDetailer.exe` on Windows with its DLLs and folders beside it. It is a self-contained x64 package.
2. Choose **? → Load smart-section and attachment study**. It contains three synthetic joists, two beam sections of different families, a column-face assignment and a beam attached to two columns.
3. Open **Libraries → Smart sections gallery…**. Select library 1 and compare K/LH fields. Select library 2 for code 607. Use **…** under Add Smart Section to inspect the seven picture tiles; enter a unique library name and click Add, then supply values and Apply.
4. Double-click each joist. Use the left/right picture button or dropdown. The right end of the column-supported joist offers the column condition; its face distance is 3 inches. Its signed right extension is −3½ inches and horizontal OAL is 39′-10″. The two beam-to-beam joists have OAL 40′-3″.
5. Revise section 1's EXT to 2 inches and Apply. The first two joists follow the new revision, producing OAL 40′-4″. The third keeps its fixed section revision. Re-mark changed members before final Excel export. Undo returns the prior values.
6. Double-click B1. Edit both endpoint offsets, confirm, inspect connected joist lengths, then undo. Test Cancel and Save/Open. Invalid or stale operations must leave the project intact.
7. Export DWG with **Draft export** enabled for the synthetic unverified designations. Inspect `Sample-DWG/smart-sections/` for supplied AutoCAD 2013/2018 drawings and an XLSX. Verify the six section-name TEXT entities and the raw/resolved workbook fields.
8. Optionally run `Review-Windows-UI.cmd` to prepare actual Windows captures through 125. Review the captures at 100%, 150% and 200% DPI and test mouse/keyboard interaction. The harness has not run here.

## Verification

600 regression checks pass. Independent LibreDWG checks cover **28 native DWGs**, including two new smart-section drawings and 26 retained baseline cases. Detailed checks verify the six end labels, coordinates/rotation, existing grid patterns, and three XLSX workbooks, including the new family and assignment sheets. Source/build/publish logs and file hashes are retained in the package. The pinned ACadSharp attribute patch is unchanged.

These checks establish code and file behavior. They do not establish structural adequacy, actual Windows rendering or AutoCAD production acceptance. Phase 1 remains approximately **70–75% implemented** as a planning estimate, with **25–30% of delivery effort** still in engineering rules, full condition catalogs/output comparisons and acceptance; see the [closure checklist](41-phase-1-acceptance.md).
