# V27 — Combined marking and DWG template transfer

Implementation record, 2026-10-27. Video observations, rebuild choices and acceptance limits remain separate.

## Evidence and behavior

| Feature | Evidence | V27 implementation / boundary |
|---|---|---|
| One joist/girder marker, independent prefixes and starting numbers | O [S2V30-sample2@1:45] | Both kinds in one preview and one undoable transaction. Joist, tie-joist and girder prefixes must differ when both kinds are enabled. |
| Selected items, replace existing and regroup with retained/other items | O [S2V30-sample2@1:45] | Mixed selections, kind switches and scope filters; consistent recorded properties share marks within each kind. Retained/issued labels reserve a shared namespace. |
| Four corner diagrams and bottom/top level order | O [S2V30-sample2@1:45], S [S2V30-sample2@1:35] | Gray corner panels with red arrows; midpoint Y/X scan. Recorded plan elevations control level order. Missing elevations follow known levels by name with a warning. Tie-breaking is a rebuild choice. |
| Division scope | O [S2V30-sample2@1:45] | Joist `SequenceId` and support `DivisionId` are the current model's scope fields. A separate division/sequence hierarchy is not inferred. |
| Use design marks | O, unchecked [S2V30-sample2@1:45] | Visible but disabled, with explanation; no verified mapping to a design-mark data field. |
| Filename, directory, with-layer and sheet table | O [S2V28-sample2@2:55], S [S2V28-sample2@2:31] | Two-column transfer window; editable filenames, titles, sheet/revision fields, row selection, size/reference editor. Each row exports a separate native DWG containing model space and a paper layout. |
| Default template file, named title block, size and per-row overrides | O [S2V28-sample2@2:55] | Reads a supplied DWG, lists named blocks and imports the selected static native block. Row templates override the default. Generated sheets remain available. |
| Approval/check/field-use flags and dates | O [S2V28-sample2@2:55] | Fill corresponding imported attributes. These are drawing labels, not engineering approval. Contradictory field-use flags are rejected. |
| Automatic CAD opening | O [S2V28-sample2@2:55] | Opens the first exported drawing through the Windows file association when selected. |

## Template details — rebuild design decisions

| Area | Behavior |
|---|---|
| Native content | Static lines, lightweight polylines, circles/arcs/ellipses, solids, text, single-line attribute definitions and nested inserts. Dynamic blocks, xrefs, images/proxies and other unsupported entities reject explicitly. Reader loss warnings stop import. |
| Coordinates | Paper units are inches. Recorded inch, foot, millimeter, centimeter and meter units convert uniformly. Unknown/unitless templates require an explicit inches-per-unit value. Offsets and viewport margins are editable in paper inches. Original block base points are preserved. |
| Block dependencies | Imported layers, text styles, line types and nested blocks receive a `JD_TEMPLATE_` prefix to isolate them from project definitions. Root block name is retained unless it conflicts. Source files are not modified. |
| Attributes | Native editable ATTRIBs retain tags, text styles and paper-space placement. Constant attributes remain definitions without duplicate visible ATTRIBs. Unknown tags keep template defaults unless overridden. |
| Standard tags | `PROJECT`, `PROJECT_NUMBER`, `LOCATION`, `CUSTOMER`, `ARCHITECT`, `ENGINEER`, `DETAILER`, `CHECKER`, `OFFICE`, `TITLE`, `SHEET`, `REVISION`, `SCALE`, `CHECKING_DATE`, `APPROVAL_DATE`, `USE_DATE`, `PAGE`, `PAGES`. Transfer also fills `FOR_APPROVAL`, `FOR_CHECK`, `NOT_FOR_FIELD_USE`, `FOR_FIELD_USE`. These tag names are our mapping, not claimed original customer names. |
| Overrides | Template dialog allows explicit custom tag values. Transfer row title/sheet/revision and page/status/date controls take precedence over those standard tags. Unknown font files are not embedded. |
| Persistence | Transfer profiles save default and per-row templates/settings in JSON with relative template paths. Missing plans/templates report errors when previewed. Project schema remains 13; profiles have their own format 1. |
| Delivery | All rows are validated before writing. Files stage in a temporary folder, then the whole new output folder is published. Existing transfer folders are preserved. Failure removes staging files. |
| Preview | Reports pending marks, model omission/clipping and unmapped attributes. Draft export remains explicit. It does not provide a rendered AutoCAD plot preview. |

## Test it on Windows

1. Extract the complete V27 ZIP and run `JoistDetailer.exe`.
2. Open **? → Load combined marking and template study**. This is synthetic data.
3. Open **Tools → Joists and girders piecemarker**. Preview and apply both kinds: 18 joists form eight J/TJ groups; two identical girders form G1. Undo restores both kinds together.
4. Open **File → CAD software transfer**. Choose an existing directory and a new output-folder name.
5. Choose **Template File / Title Block Name**, open `Samples/synthetic-title-block.dwg`, select `StudyTitle`, and accept. It is a synthetic 24 × 36-inch template, not the customer's original DWG.
6. Use `AlternateTitle` as a row override, edit the sheet number/title, preview and transfer. Save/load a transfer profile to repeat the setup.
7. In AutoCAD open `Layout1`, inspect the border and block attributes, edit an attribute, save/reopen, then inspect plotted margins and fonts. Supplied `Sample-DWG` files include both DWG versions and inch/mm template studies.

## Verification and remaining boundaries

| Check | Result |
|---|---|
| Regression suite | 485 passed, zero failed; includes combined scope, grouping, ordering, replacement/regroup, issued labels, undo, native attributes/constant attributes, units/base points, profiles and failure preservation. |
| Independent reader | Six template outputs plus four prior drafting outputs: LibreDWG 0.14 SUCCESS 0x0, no ERROR lines. Template geometry, nested logo, eight attribute values/positions/styles and mm conversion checked independently. |
| Workbook | 18 joists / eight groups and two girders / one group; no cross-kind mark collision or Excel error cells. |
| Library compatibility | Pinned MIT source fork of ACadSharp 3.8.0 adds the omitted R2010+ ATTRIB duplicate-record byte in writer/reader. Provenance and minimal patch: `third-party/acadsharp-patched`. Upstream source produces 35 existing compiler/analyzer warnings; application code keeps warnings-as-errors. |
| Windows harness | Adds captures 99–103 and combined undo/native-template checks. Prepared, **not executed on this Mac**. |
| Acceptance | Actual Windows rendering, input/DPI and AutoCAD edit/save/plot acceptance remain unverified. Exact pixel parity and all original template/entity types are not claimed. |
| Source gaps | Design marks; exact division hierarchy; original attribute tags; xref-only transfer; grouped/above dimension export; additional blank-page workflow; one-file/multiple-layout legacy behavior. See Q-V27-1/2. |

The attribute correction follows the pinned library's [writer source](https://github.com/DomCR/ACadSharp/blob/3a1c66b9932f9e2dbfbbf3f03660c97d52e49b02/src/ACadSharp/IO/DWG/DwgStreamWriters/DwgObjectWriter.Entities.cs) and the independently checked field sequence. No GPL reader code is included in the application.
