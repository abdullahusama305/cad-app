# V38 — H and V bridging drafting orientations

Implementation record, 2026-11-02. This extends the V30 drawing workflow. **Observed controls and implemented drafting policies are separate below.** These symbols do not calculate chord elevations, member sizes or connections.

## Source evidence

| Evidence | Classification | Scope |
|---|---|---|
| Category dropdown contains Horizontal, Uplift, X and H [S2V17-sample2@2:38] | Observed | H is selectable in the source. Its resulting geometry is not shown. |
| Four V Bridging buttons [S2V18-sample2@1:16] | Observed | Each glyph contains a top/bottom rail and a rising/falling diagonal between red side boundaries. No button selection and drawing result are demonstrated. |
| X types 001–009 [S2V18-sample2@1:01] | Observed | Descriptive type/attachment table only. |
| Type affects marking [S2V18-sample2@1:12] | Stated | Exact original attachment identity and connection rules are not established. |

Full frame, enlarged icon crop and hashes: [review index](../research/reviews/v38/bridging/review-index.json). The crop is an enlarged source image, not a newly invented reference drawing.

## Implemented policy

| Choice | Geometry | Direction |
|---|---|---|
| Regular X | Two crossing diagonals in each bay | Existing behavior retained. |
| V 1 — Top falling | Top rail; first/top to last/bottom diagonal | First-to-last row direction. |
| V 2 — Top rising | Top rail; first/bottom to last/top diagonal | First-to-last row direction. |
| V 3 — Bottom rising | Bottom rail; first/bottom to last/top diagonal | First-to-last row direction. |
| V 4 — Bottom falling | Bottom rail; first/top to last/bottom diagonal | First-to-last row direction. |
| H | Perpendicular end legs joined by a center bar; adjacent bays share a leg | Explicit H-shaped drafting policy; no claim that the unexercised original H option uses this geometry. |

The V arrangement interprets the visible glyphs [S2V18-sample2@1:16]; applying them bay-by-bay is a rebuild policy. **Top/bottom mean the two sides of the schematic drawing**, not calculated physical chord elevations. The symbol half-height is an adjustable drawing dimension. No member capacity, bolt/weld arrangement, or number of physical bridging pieces is inferred from these lines.

Free rows use their start-to-end direction. Linked rows use the first-to-last order in their stored joist list; intermediate anchors are ordered along that direction. Linking a newly drawn V row preserves its picked direction. Existing linked rows retain their stored order when a V choice is applied. Joist end reversal retains physical geometry. Assembly rotations retain the selected arrangement; reflections exchange top/bottom and rising/falling so that the drawing itself mirrors correctly. Changing member order explicitly changes the directed V arrangement.

H uses horizontal bridging with Both plane. V choices belong to the X category and preserve the selected descriptive X type. Invalid category, plane or enum combinations reject before mutation. Existing rows default to Standard/Regular, preserving their geometry, serialization and attachment identity.

## Windows workflow

The compact General, Type, Material and Orientation groups retain the source arrangement [S2V17-sample2@2:50] [S2V18-sample2@1:16]. This release enables H and the four V buttons. A live schematic makes each selected direction visible; choosing X subtype Regular restores the previous X. Extra drawing/link fields remain under the collapsed expander.

1. Choose **Tools → Bridging**, pick endpoints and choose H or X. For X, select an entered type/material and a V button; inspect the live sample and direction text.
2. Use **Drawing and links** to set the symbol half-height, explicit scheduled quantity, tag and linked joists. No symbol choice changes entered material quantity automatically.
3. Accept, undo/redo, save/reopen and edit the row. Selection grips continue to move endpoints, linked stations or labels using existing rules.
4. Optional **Include linked attachments in piece marking** includes the explicit H/V pattern in the attachment identity. Older drawing-only rows remain unaffected. Orientation changes stale any saved bridging reference review.
5. Export DWG/XLSX. The same core lines drive the viewport and editable native DWG. H/V fields persist in project and export metadata and are reported in the bridging schedule. Horizontal/uplift calibrated dash patterns remain unchanged; H/V use continuous lines.

## Regression coverage and samples

`BridgingOrientationSpecs` checks all four exact corner arrangements, each orthogonal assembly transformation, shared H legs, angled/free rows, end reversal, old X/horizontal behavior, validation atomicity, edit preview/undo/persistence, optional marking distinctions and both native DWG versions. The synthetic sample contains three joists and five rows: H1 plus V1–V4. Its expected bridging output is **21 editable lines and five labels**; scheduled quantities are entered data.

The sample writer emits a `.joist.json`, an `.xlsx`, AutoCAD 2013 and 2018 `.dwg` files, and export reports. Automated geometry checks do not establish real Windows input/DPI behavior or AutoCAD acceptance. Release validation results belong to the parent release record.

## Remaining source uncertainty

The recordings do not demonstrate the actual H result, selection effects of the four V buttons, physical member connections or a manufacturer rule mapping the type codes to fabrication. This release provides explicit, usable drafting choices under the user's instruction to proceed with labelled assumptions. Those original semantics remain unverified and must not be represented as recovered engineering rules.
