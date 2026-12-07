# V30 — Bridging creation and drawing parity

Implementation record, 2026-10-29. O = observed; S = stated. Descriptive catalogs and drawing symbols do not establish structural design rules.

| Feature | Evidence | Implemented behavior |
|---|---|---|
| Bridging Creation | O [S2V17-sample2@2:50] [S2V17-sample2@3:33] | Compact General, Type, Material and Orientation groups in the recorded order; Division, Category, Type, Subtype, Material, OK and Cancel. Drawing/link options are collapsed initially. |
| Horizontal and uplift | O [S2V17-sample2@3:33] [S2V17-sample2@4:22]; S [S2V17-sample2@3:09] | Horizontal uses long dashes; uplift uses closely spaced short dashes to approximate the dotted appearance. Green rows and white tags follow the Sample 2 color preset. Labels rotate with the row. |
| Top/bottom and materials | O [S2V17-sample2@2:50] [S2V17-sample2@4:22] | Horizontal Top/Bottom, Top or Bottom; uplift Bottom; editable material with the five visible stock descriptions. No material is selected automatically for a new session. |
| X type picker | O [S2V18-sample2@1:01] [S2V18-sample2@1:15] | Select Bridging Type table with Code, Description, Model and Attachment type; nine recorded entries, codes 001–009. The code and description persist and appear in the workbook. |
| X drawing | O [S2V18-sample2@1:22] | Solid crossing diagonals and initially hidden tag. A free span has one X; a linked row has one X per bay. The repeated-bay rule and dimensions are rebuild choices. |
| Repeated creation | S [S2V17-sample2@3:09] | Pick/drag two endpoints, edit properties, then continue. The next row retains category, division, material, subtype, type, tag, quantity, label/symbol sizes and link preference during the app session. Esc ends the command. |

## Drawing behavior and explicit choices

- **Tools → Bridging**, also on the toolbar, starts two-endpoint placement with snapping and a transient preview. Cancelling discards the provisional row; each accepted placement, edit or drag is one undo operation. The dialog opens after the endpoints are picked.
- The initial preview is horizontal. Remembered settings apply when the creation dialog opens. There is no structural material/row recommendation. Material/stock strings are labels, not verified weights, capacities or purchasable catalog records.
- **Drawing and links** contains tag, scheduled quantity, text height, X symbol half-height, tag visibility and Link intervening joists. Quantity is explicitly entered; it is not derived from line length or stock length. Automatic H-number generation is not established, so the entered tag is retained.
- Free rows can be angled. Linked rows require a horizontal/vertical transverse span with both ends exactly on parallel joists. Intermediate joists are included at exact stations. Linked rows follow support changes and preserve physical positions through end reversal; invalid stations reject atomically. Other framing directions remain free drawing geometry.
- Selected free rows have endpoint and midpoint grips. Linked rows have a midpoint grip that moves their stations along the joists. The tag grip moves only its label. Double-click opens properties; linked rows also offer **Linked stations…** in the context menu and annotation manager.
- H category and V-orientation controls remain visible but disabled. The first V-orientation button appears enabled in the source X dialog [S2V18-sample2@1:15]; its unexercised effect is unknown. The type picker's Display all types is disabled because only the nine visible entries are transcribed.
- Codes 001–009 and their attachment text are transcribed from the visible table [S2V18-sample2@1:01]. X codes do not alter joist marking, BOM, attachment fabrication, weld sizes or bolt geometry. Narration mentions a marking relationship [S2V18-sample2@1:12], but does not establish the mapping.
- Calibrated paper-inch patterns are `0.16, -0.035` for horizontal and `0.01, -0.03` for uplift, shared by the viewport and DWG. Exact source constants are unknown. Default tag height is 12 model inches, label gap is 0.3 times height, X half-height is 8 inches. These are adjustable drafting dimensions, not structural prescriptions.
- Native output uses LINE and editable MTEXT on BRIDGING and BRIDGING_LABELS. Schema 16 stores the optional drawing style. Older unstyled rows retain their saved rendering; editing through the new dialog explicitly converts them. Transfer profiles remain format 2. Existing gridline patterns are preserved.
- Source frames and hashes are recorded in [the review index](../research/reviews/v30/review-index.json). Exact Windows rendering and every legacy behavior are not claimed verified.

## Test the Windows build

1. Extract all of `JoistDetailer-Windows-CAD-v30.zip` and run `JoistDetailer.exe` on Windows. Keep all DLLs and folders together; the desktop runtime is included.
2. Open **? → Load bridging drawing study**. Inspect green horizontal dashes, dotted uplift rows, white H2 tags, vertical text and X symbols. This is synthetic demonstration data.
3. Double-click each kind and inspect the compact controls. For X, use **…** beside Type to open the nine-row table. Change a type/material and verify save/reopen and undo/redo.
4. Use **Tools → Bridging**. Click or drag between two new endpoints, choose material/category and click OK. Place another row to check retained settings. Cancel a dialog and press Esc; no provisional row should be saved.
5. Select a free row and drag each endpoint, its midpoint and tag. Zoom in if grips overlap. For a linked row, drag its midpoint along its joists; its tag grip must leave stations unchanged. Right-click **Linked stations…** to edit explicit stations or detach.
6. Create a linked horizontal row between joists in the study. Move a supporting beam, reverse joist ends, undo and reopen; the row should retain its defined relationship. Invalid/out-of-span edits must leave the previous project intact.
7. Export DWG/XLSX or inspect `Sample-DWG/bridging/`. In AutoCAD verify line types, X geometry, tag rotation, layer toggles and plot scale, then edit/save/reopen. In Excel inspect Bridging Schedule type, material, plane, quantity, stations and tag fields.

The optional Windows review harness now prepares captures through 118, including the three category dialogs, type picker, preview/cancel, linked midpoint and tag-grip checks. It has not run on this Mac. Real Windows mouse/keyboard, clipboard, zoom/DPI and AutoCAD acceptance remain pending.

## Verification

**571 regression checks pass.** **26 native DWGs** pass independent LibreDWG checks: two new bridging examples plus 24 previous page/template/drafting/text examples. Independent detailed checks validate the new drawings' 10 lines and 4 tags, exact free/linked/X coordinates, shared patterns, text orientation and colors; two workbooks are independently inspected, including all seven bridging schedule rows. Release and publish logs, reader results and package hashes are retained under `outputs/v30-verification/` and included in the package.

## Work remaining

Estimated **70–75% of the agreed Phase 1 joist app is implemented; roughly 25–30% of delivery effort remains**. This is a planning judgment, not measured task hours, an engineering approval or a production acceptance score. The weighted midpoint is 72.5%; rounding avoids false precision. Deck Phase 2 is additional and excluded.

| Workstream | Weight | Estimated implemented | Main remaining work |
|---|---:|---:|---|
| Model, persistence, workspace | 15% | 95% | Larger project migration/recovery/performance cases |
| Drafting and interaction | 20% | 90% | Remaining toolbar/dialog matching, offset/attachment choices, independent designation-run grips and numeric-depth mode |
| Engineering and fabrication rules | 25% | 50% | Automatic bridging points/row sizing, manufacturer end-condition rules and complete fabrication/connection geometry |
| Marking and libraries | 10% | 90% | Design-mark semantics, type-to-mark mapping, complete customer condition catalogs |
| DWG and Excel deliverables | 15% | 90% | Customer templates/tag maps, legacy output organization and full sample-job comparisons |
| Windows and release acceptance | 15% | 35% | Actual Windows launch/input/DPI/recovery/performance, AutoCAD open/edit/plot/save, installer/signing |

The next useful increment is the remaining smart-section/end-condition gallery and attachment workflow, followed by complete sample-job replay and customer-output comparisons. Structural rules whose source is not established must remain explicit, even where similar drafting behavior can be implemented.
