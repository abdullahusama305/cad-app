# V28 — Additional drawing pages and CAD transfer options

Implementation record, 2026-10-27. O means observed; S means stated. Implementation choices below are not claims of recovered original behavior.

## Evidence and delivered behavior

| Feature | Evidence | V28 implementation |
|---|---|---|
| Additional Title Boxes in General Info | O [S2V28-sample2@2:15]; S [S2V28-sample2@2:16] [S2V28-sample2@2:21] | Project setting for 0–100 additional pages. Transfer creates TB1, TB2, etc. after model rows. Pages can also be added, removed and reordered in the transfer profile. |
| Extra rows alongside deck/joist divisions | O [S2V28-sample2@2:55]; S [S2V28-sample2@3:46] | Separate filename, title, Page #, Erec. #, revision, template and sheet size. Additional pages have a blank paper drawing area, no model entities and no viewport showing another plan. |
| Transfer controls and grouped/above choices | O [S2V28-sample2@2:55] | Two-column options/title-block layout, original control labels/order, TB table, Transfer on the left and Close on the right. Grouped preserves native dimension labels, including displacement below the line. Above exports a native dimension with suppressed text plus separate MTEXT above it. |
| Transfer external references only | O control [S2V28-sample2@2:55] | Attach DWGs to a model row using External references. Transfer writes native xref overlays and copies source files unchanged into References. The checkbox omits project members, grids and annotations while retaining the selected sheet's title layout. Additional TB pages remain blank. This scope is a rebuild choice. |
| Show Plan Size | O control [S2V28-sample2@2:55] | Adds the model drawing's width/height extents in inches along the paper sheet's top edge. No label on empty TB pages. Extents include labels, bubbles and attached references; they are not structural span dimensions. Original meaning is unconfirmed. |
| Office address, statuses, dates and Total of Pages | O [S2V28-sample2@2:55] | Recorded office-address input; switches and dates populate generated title strips or matching imported attributes. Field-use choices are mutually exclusive. Calendar controls display local date formatting; profiles store ISO dates. |
| Template selection and size | O [S2V28-sample2@2:55]; S [S2V28-sample2@2:55] | Existing native static title-block workflow applies to model and TB rows. A row overrides default size/template/dimension-label mode. The synthetic sample template is 24 × 36 inches. |

## Explicit rebuild choices and limits

| Area | Behavior / boundary |
|---|---|
| Output organization | One DWG per selected row with Layout1. A single DWG with multiple layouts is not implemented; the footage does not establish the original output organization. |
| Additional content | TB pages are CAD detailing canvases. They do not automatically generate sections or infer drawings from their titles. Project-level count persists with undo; detailed row edits are saved in transfer profiles and the exported profile. |
| Numbering | Blank Page # uses selected row order. Entered numbers are retained, including repeated numbers. Blank total uses the greater of selected row count and highest explicit page number. Explicit total must cover both. Reordering changes automatic numbers only. |
| Above labels | Native geometry remains measurable/editable. Separate text retains original/custom values but does not update when dimensions are edited in CAD. Export warns about this. Source geometric model and BOM are unchanged. |
| Xref placement | Transfer-only overlays; not shown on the WPF drawing canvas. Offsets in inches, angle in degrees, uniform additional scale. INSUNITS converts inch/foot/mm/cm/m sources; unitless or other units require an explicit inches-per-source-unit value. Source insertion base is retained. |
| Xref portability | One copied source per distinct path, with collision-free numbered filenames and relative Windows reference paths. Source bytes are not rewritten. References with nested xrefs, images/underlays or unsupported inspection data reject explicitly, requesting a self-contained source. Fonts and other CAD support resources are not bundled. Reference colors remain those of the source, including with With Layer cleared. |
| Xref verification | Source hashes are checked across preview/copy. Native paths, transforms and overlay flags are checked on read-back. AutoCAD loading/reloading and plotted appearance still need target acceptance. Keep the References folder beside the drawings. |
| Template tags | Adds `OFFICE_ADDRESS` to the V27 mapping. Row values override `TITLE`, `SHEET`, `REVISION`, `PAGE`, `PAGES`, status/date/address tags. A custom template must contain the matching attribute to display a field; unknown original customer tags remain unmapped. |
| Profiles | Format 2 saves all new settings, page order and reference placements. Version 1 loads with defaults; saving promotes to 2 and validates dates. Original template DWGs must remain available when rerunning profiles with imported templates; they are embedded in the exported drawing but not copied as separate profile assets. Invalid/future profiles and invalid table cells produce errors. Project schema 14 guards additional-page and address data; prior schemas still load. |
| Responsiveness | Preview/export run off the UI thread. Progress identifies the drawing; Stop cancels after the current file operation and removes staging. Closing while busy requests cancellation. No new folder is published until all files pass. Existing transfers remain untouched. |
| Polish | Compact aligned field rows, calendar dates, human-readable sizes, all/none, move up/down, per-row error context, scrollable results, open output folder, saved auto-open preference, next unused output-folder suggestion, fixed General Info buttons and input validation. |

The CAD implementation follows Autodesk's [BLOCK flags and xref path definition](https://help.autodesk.com/cloudhelp/2020/ENU/AutoCAD-DXF/files/GUID-66D32572-005A-4E23-8B8B-8726E8C14302.htm). Suppressing native dimension text with a single blank follows the [Autodesk DXF reference](https://images.autodesk.com/adsk/files/autocad_2014_pdf_dxf_reference_enu.pdf). These describe CAD representation, not original Joist Modeler semantics.

## Windows test steps

1. Extract **all** of `JoistDetailer-Windows-CAD-v28.zip`, then run `JoistDetailer.exe` on Windows x64. The runtime is included; DLLs and Samples must remain beside the EXE.
2. Open **? → Load additional drawing pages study**. General Info starts with two Additional Title Boxes and a synthetic office address. Change the count, save/reopen and undo to test project persistence.
3. Open **File → CAD software transfer**. Set a new output folder; edit TB1 to JOIST SECTIONS / JE4.0. Give TB2 a different template and size; try explicit page numbers and move up/down. Preview and transfer.
4. Try Grouped and Above. Compare the displaced EQ. label in Model space. Above should appear separately above its dimension; inspect the native measurement as well.
5. Enable Show Plan Size / Add drawing office address and change dates/statuses. Check generated layouts and imported matching attributes separately.
6. Select the model row, choose **External references**, and attach `Sample-DWG/source-reference.dwg`. Edit insertion offset/angle/scale. Compare normal transfer with **Transfer external references only**. Reopen a saved transfer profile after moving the whole output folder.
7. Open the supplied DWGs in AutoCAD, reload references if required, inspect Layout1, edit/save/reopen, and plot. The sample files and title template are synthetic studies, not engineered deliverables.

## Verification

| Check | Result / scope |
|---|---|
| Regression suite | 508 checks, zero failures. Page persistence/undo/schema, validation, template/native attributes, grouped/above text, unit/base-point transforms, copied references, cancellation and failure preservation. |
| New independent drawings | 12 DWGs in AutoCAD 2013/2018 formats: grouped/above plan, generated/template additional pages, plan with xref and references-only. LibreDWG verifies file structure, units, media, viewports, dimensions, attributes, native overlay flags/paths/placement and copied source hashes. |
| Prior export coverage | Six V27 template/unit examples plus four V26 drafting examples regenerated; combined workbook quantities checked. |
| Build | Release application and pinned CAD dependency, self-contained win-x64 publish. Existing third-party compiler warnings remain documented; application projects use warnings-as-errors. |
| Windows harness | Additional captures 104–105 cover General Info and the transfer dialog; a three-page transfer check is prepared. **Not executed on this Mac.** |
| Remaining acceptance | Actual Windows rendering/input/DPI, AutoCAD regeneration/xref reload/plot, exact customer templates and exact original option semantics remain unverified. Pixel-identical parity is not claimed. |

See [the feature inventory](33-sample2-feature-audit.md) and [open questions](06-open-questions.md). This release implements these controls; it does not certify every feature in the full application.
