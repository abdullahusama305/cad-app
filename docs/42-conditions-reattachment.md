# V32 — additional conditions and reattachment

Updated 2026-10-29. Windows x64 package: `dist/JoistDetailer-Windows-CAD-v32.zip`, version 0.32.0. This increment extends the gallery from 7 to **26 choices** and makes joist attachment supports/stations editable. Phase 1 still has the gaps listed in the [acceptance checklist](41-phase-1-acceptance.md).

## Recording evidence

O = observed picture/control; S = narration; I = explicit rebuild interpretation. Pictures identify a drawing family; they do not establish a complete manufacturer's fabrication algorithm.

| Evidence | Implemented behavior |
|---|---|
| O opposed beam pictures 601, 601a, 601c [S2V19-sample2@1:59] [S2V22-sample2@3:59] | Mirrored red joist schematics, with/without shoe-hole and beam-over-column variants. Each selected joist receives its own end condition. |
| O girder-bearing 602, 602a, 603, 603a, 603b [S2V22-sample2@4:03] [S2V22-sample2@4:05] [S2V22-sample2@4:07] | Gold girder support sketches; opposed, single, extended and no-hole variants. I: these codes apply to joists bearing on a JoistGirder support, not to a girder's own end detail. |
| O wall pictures 604a, 604b, 604c, 605, 605a [S2V22-sample2@4:08] [S2V22-sample2@4:09] | Hatched wall, pocket/top and opposed variants. Duplicate visible 604b/604c tiles are represented once per code. Their differing hidden parameters are not invented. |
| O column-top/face pictures 605b, 605c, 606, 606a, 607a [S2V22-sample2@4:11] [S2V22-sample2@4:13] [S2V22-sample2@4:17] | Opposed column-top, tall/terminating face and single terminating-face variants; original 607 remains. I: 606/606a/607a use the previously established explicit face-gap convention, pending full worked examples. |
| O SP Joist Section text tile [S2V19-sample2@1:56] [S2V19-sample2@1:57] | Named special joist profile with an explicitly chosen bearing kind and dimension reference. I: stored code `SP-JOIST`; it is not a source numeric code or a generic structural solver. |
| O/S Attach controls and support-compatible picture selection [S2V23-sample2@1:00] | Editable left/right supports, entered stations and live global positions in the joist dialog; applicable conditions refresh after changes. I: station entry, zero initial station, atomic save and validation behavior are rebuild choices. |
| S copying global beam X/Y to align endpoints [S2V11-sample2@0:37] [S2V11-sample2@1:18] [S2V11-sample2@2:10] | Beam endpoint X/Y now default to Global. Attachment offsets remain available; changing coordinate mode preserves the valid point and selected grid axes. |
| O/S separate high/low library entries and different bearing depths [S2V24-sample2@0:53] [S2V24-sample2@3:16] | Existing independent names/revisions retained. New Duplicate command copies entered values into a separately named local draft. I: the command is a convenience, not an observed original button. |
| S hole Type excluded from the demonstrated requested workflow [S2V19-sample2@4:33] [S2V21-sample2@0:30] | Hole Type stays inactive. This field is not required merely because it is visible. Explicit connection/bolt editors remain separate. |

The library keeps the recorded Add/Current/Defined Sections grouping, K/LH fields, Notes/Apply actions, gray two-column gallery, red joists and dimension labels. The expanded drawings are original schematic vectors. They have not been compared against an executing Windows build, and pixel-identical parity is not claimed. Source hashes and reviewed crops are in [the V32 review index](../research/reviews/v32/review-index.json).

## Dimension references and limits

Wall, column-top and special conditions require a reference choice before Apply. The source pictures alone do not establish all signs or measurement origins; these choices make the rebuild's arithmetic explicit.

| Choice | Resolved end values |
|---|---|
| Reference centerline | EXT is signed; SH/BCX remain as entered. A face-distance input is rejected. |
| Near face — gap | EXT = −(entered centerline-to-face distance + entered gap). SH/BCX add the face distance when known. |
| Near face — penetration | EXT = entered penetration − entered centerline-to-face distance. SH/BCX add the face distance when known. |

Face distance is measured along that joist and must be nonnegative. It is never inferred from a section name or an assumed wall/column width. Face-relative gap/penetration inputs must be nonnegative; choose Centerline for signed values. Existing 607 profiles keep their previous behavior and serialized fingerprints. All face conversions describe entered geometry, not a calculated capacity or connection approval.

Paired pictures do **not** create a second member, join two joists or check opposing-end clearance. Assign the required ends independently or with the existing batch operation. K/KCS uses K values and LH uses LH values; unsupported designation families require manual ends. Blank quantities remain unknown. SP-JOIST targets one explicitly selected support kind. It does not enable arbitrary fabricated section drawing.

Change picture preserves entered dimensions/notes but clears SH when the new picture has no hole. Ambiguous conditions require a fresh reference choice. Apply saves a revision; incompatible following assignments cause the entire revision to reject. Duplicate creates a new ID/name and r1 draft; existing assignments retain the original. Changing the selected library row still discards unapplied edits.

Schema 18 stores the additional condition/reference choices. Serialization of projects containing only the original seven profiles can retain schema 17. Older binaries should not edit V32 files.

## Attachment editing

The joist dialog lists supports on the same plan. Station is the distance from the support's start, along its centerline; columns use station zero. Changing the support starts at a visibly entered zero station. Enter the desired station, check global X/Y, then choose a compatible end condition or Manual values. Missing, negative, beyond-end, cross-plan and invalid paired geometry reject before committing.

An incompatible assigned condition remains visible and flagged. A changed support with an unchanged face condition requires explicit reselection/confirmation of its distance; it is not silently carried over as confirmed. Manually editing end dimensions detaches that end's template reference under the existing rules. Manual values retain entered dimensions; check them for the new support.

Both ends, reference length, derived skew and end details save in one transaction. Cancel leaves the project untouched. Undo restores the prior placement, end values and marks. Relevant changes flag re-marking; old issued snapshots stay immutable. Existing linked-detail validity checks still apply.

The support station uses the current support start direction, not an undocumented legacy insertion point. Beam Global mode resolves column offsets or grid-frame offsets internally; switching display mode preserves the current valid point. Invalid partial text is shown as an error. Other beam attachment types, orientation/stud/level/gauge and drawn-length semantics remain open.

## Test on Windows

1. Extract the **entire** V32 ZIP and run `JoistDetailer.exe` with its DLLs/folders alongside it. The included desktop runtime is self-contained; the package is unsigned.
2. Choose **? → Load additional conditions and reattachment study**. This synthetic project contains three joists. The wall end uses W-PEN/604a, the girder end uses G-SEAT/603b, and the column end uses C-TOP/607a.
3. Check horizontal OAL: W-PEN member **49′-10½″**, G-SEAT member **60′-3½″**, C-TOP member **49′-8½″**. Their new reference lengths are 50′, 60′ and 50′ respectively. Marks are J1, J3 and J2 after the sample's re-mark operation.
4. Open **Libraries → Smart sections gallery…**. Inspect W-PEN's penetration reference, OPPOSED's no-hole picture and SPECIAL's explicit bearing/reference. Use the picture picker to browse all 26 choices. Duplicate a section, change its values and Apply; the original should remain unchanged. Undo the add/revision.
5. Double-click the wall-supported joist. Change its right support to G1 and station to 100 inches. Its wall condition must remain flagged until you choose G-SEAT or Manual values. Cancel must preserve the project. Repeat, select a compatible condition and save; inspect the changed length/BOM and re-mark notice. Undo restores the wall attachment.
6. Try blank/invalid face distance and out-of-range station; saving must fail without changing the model. Re-select an unchanged face condition when moving to a different column and explicitly verify the distance. Try Save/Open and Undo/Redo.
7. Double-click B1: Global displays actual plan X/Y. Switch to Attachment offsets and back; the endpoint must stay fixed. Edit both endpoints, inspect length, then Cancel/Undo.
8. Re-mark before final workbook output. For synthetic unverified references, enable **Draft export** for DWG. The package's `Sample-DWG/conditions` contains both native DWG versions, the project JSON and XLSX. Inspect end labels, endpoints, raw input/reference columns and resolved dimensions.
9. `Review-Windows-UI.cmd` includes captures/checks through **134**, including condition/reference dialogs, invalid-input retention, incompatible reattachment and cancellation. Run at relevant DPI settings. This harness has been compiled but has not executed on the build Mac.

## Verification and remaining work

**639 regression checks pass**, including 39 additional condition/attachment checks. Release build succeeds with zero warnings/errors. Independent LibreDWG checks pass for **30 DWGs** (2 new and 28 baseline); detailed checks verify native end labels and updated reference endpoints. Openpyxl independently checks **4 XLSX workbooks**, including the new 14 family rows, 6 end assignments, 3 BOM quantities and exact lengths. Published library hashes match the tested binaries. The patched ACadSharp native-attribute dependency remains pinned with its provenance/licenses.

Still unimplemented or unaccepted: 608–611 edge-related variants, the 700-series girder gallery and SP Girder Section, formula/edge/offset/rounding rules, complete source attachment/beam behaviors, automatic engineering/bridging/fabrication rules, full customer drawing/workbook reconciliation, and Windows/AutoCAD acceptance. Existing separate girder and connection editors do not close gallery parity. Hole Type is excluded by the recorded workflow, rather than counted as a mandatory missing feature.

Phase 1 remains roughly **70–75% implemented / 25–30% remaining delivery effort**. This is a planning estimate, not a tested acceptance percentage. [Every remaining requirement is listed here](41-phase-1-acceptance.md); this increment does not justify declaring Phase 1 complete.
