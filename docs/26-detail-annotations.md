# V17 — linked detail annotations and joist end diagrams

Implementation record, 2026-10-18. Windows build **0.17.0**.
This increment completes another set of drafting tools. It does not add
unverified engineering formulas or fabrication rules.

## Delivered behavior

| Tool | Behavior | Boundary |
|---|---|---|
| Linked leader note | Multiline note with an orthogonal leader and arrow; optional live member mark/designation. Use a free point or a support/placed-joist start, midpoint or end plus exact offsets. | Links are explicit. No automatic note selection or load/connection interpretation. Maximum 50 lines / 5,000 characters. |
| Detail / sheet callout | Split circular bubble with detail number and sheet reference, linked or free arrow point, editable position and text size. | References are drafting text, not validated links to an external drawing. The circle grows to fit the recorded text. |
| Point-to-point dimension | Two free or linked points, exact horizontal/vertical projected separation, explicit dimension-line position, optional caption. Both points may belong to one member. | No diagonal distance, slope or skew cut calculation. Zero projected separation is rejected. |
| Joist end-detail diagram | Live mark/designation, reference basis, recorded slope description, reference/OAL dimensions, left/right end values, template and note revisions. | A line schematic of recorded data, not chord/web/seat/connection fabrication geometry. The displayed OAL remains the existing horizontal reference-plus-extension quantity. |
| Links and edits | Member moves update anchor locations; re-marking updates summaries. Reversing joist ends swaps start/end anchors to retain their physical points. Dependency deletion includes linked annotations. | Pure annotation edits do not alter member properties or marks. |
| Copy / transform | Plan copies remap anchor IDs; assembly transforms rotate/mirror linked offsets, free points and dimension direction. Annotation copies shift free points/labels while retaining linked anchors. | Free annotations are outside assembly selection. Leaders/diagrams remain upright. Copying a linked dimension creates another dimension of the same referenced points. |
| Detach | Preview conversion to current absolute point coordinates; a leader's live member summary becomes fixed text. | Detached annotations no longer follow geometry or marks. Joist end diagrams remain linked and cannot be detached through this tool. |
| Persistence and issues | Schema 7 stores exact anchor metadata. Reads schemas 1–6. Preview/apply, undo/redo, archive comparison and immutable issued snapshots cover the new tools. | Older builds reject schema 7; save separate project copies when comparing versions. |
| DWG / Excel | Editable native lines, arcs, text and linear dimensions; an optional Detail References workbook sheet carries exact resolved/input coordinates and measurement strings. | DWG is a one-way handoff; CAD edits do not update the source. The new demo has 13 sheets. |

Text size is entered in model inches, from 1 through 120. UI placement uses the
current classic menus and numeric coordinate editors. Pointer-driven annotation
placement and drag editing are not claimed for this increment.

## Evidence and choices

The reviewed frame shows equipment annotations and numbered circular detail
symbols `[S2V27-sample2@3:33]`; the equipment workflow is explicitly described as
drafting line work `[S2V27-sample2@0:10]` `[S2V27-sample2@2:30]`. Free text and
rotation are part of the demonstrated workflow `[S2V12-sample2@2:50]`
`[S2V12-sample2@3:05]`.

V17's split detail/sheet bubble, anchor data model, orthogonal leader path,
projected point dimensions and recorded joist end diagrams are implementation
choices. They are not a claim of identical legacy symbols, gestures or engineering
calculations. Q35/Q44 in [open questions](06-open-questions.md) remain applicable.

## Dimension export correction

Independent geometry inspection exposed a generated-block problem: ACadSharp's
dimension block used paper-sized MTEXT height without applying the style's
DIMSCALE. V17 writes explicit model-sized text/arrows/gaps with DIMSCALE=1, keeping
both initial display and the stored style consistent. The physical text height
at the configured viewport scale remains 0.1 inch. A separate JD_DETAIL style
enables extension lines for real point origins; earlier grid/member-chain styles
retain their suppression convention. Generated text blocks also receive the
dimension direction and half-height clearance, with the intended text location
persisted on the native dimension. This prevents vertical text crossing its
dimension line on initial display. These are software adapter corrections.

Regression checks read native block text heights and extension visibility after
saving. Independent LibreDWG checks retain exact measurements, units and viewport
scale. Target AutoCAD regeneration, AUDIT and plotting still require acceptance.

## Windows test exercise

1. Extract **JoistDetailer-Windows-CAD-v17.zip** on x64 Windows. Open
   `windows-cad-preview-v17/JoistDetailer.exe` with Samples and ThirdParty beside
   it. The runtime is included; this is an unsigned portable development build.
2. Choose **? → Load V17 detail annotation demo**. It retains the V16 synthetic
   joist/girder model and adds a leader, a 1/S-2 callout, two point dimensions and
   a joist end diagram. Dimensions include a 480-inch linked support separation
   and a 250.125-inch free-point horizontal projection. These are test data.
3. **Tools → Detail annotations** opens each new editor. Select a member first
   to prefill its link. For two points on one member, select that member and use
   start/end anchors. Enter label/dimension coordinates, preview, then apply.
4. **Tools → Annotations, member dimensions and group bars**: edit, copy with an
   offset, detach links with preview, or delete. Verify that copying a linked
   leader moves its label while retaining the arrow's member reference.
5. Move a bearing support, re-mark as needed, and inspect the leader's mark and
   dimensions. Reverse a joist's ends: its linked leader point stays physically
   fixed. Undo restores the whole edit. The issued snapshot remains unchanged.
6. Open `Sample-DWG/markup-workflow-demo.dwg` in AutoCAD and its paired workbook.
   Compare the six detail anchors, point dimensions, end values and sheet callout
   with the Detail References sheet. Check readable dimension text before and
   after REGEN, run AUDIT, save/reopen, and plot at the specified viewport scale.
7. **Review-Windows-UI.cmd** includes 62 WPF captures and workflow checks. It has
   not run on the macOS build host. Check Windows launch, typing, selection,
   preview/apply, undo and save/reopen at 100% and 150% display scaling.

## Verification

**295 regression checks** and the Release C#/XAML build pass. Independent reads
cover eleven main DWGs, two complete-package drawings and 128 metadata-boundary
samples. Six workbooks reconcile, including the new exact anchor and measurement
records. The package includes reports and geometry previews rendered from the
independent DWG read; these are not Windows or AutoCAD screenshots.

## How much remains

**Planning estimate: approximately 65–70% of Phase 1 is implemented; 30–35% of
the effort remains.** This updates the historical V11 estimate using the same
weights. It is an engineering estimate, not a measured acceptance percentage.

| Workstream | Phase 1 weight | Estimated implemented share |
|---|---:|---:|
| Workspace, project model, persistence/recovery | 15% | 95% |
| Drawing interaction, grids, supports and placement | 20% | 90% |
| Engineering selection and end/detail rules | 25% | 30% |
| Marking and revisioned libraries | 10% | 90% |
| DWG and Excel deliverables | 15% | 85% |
| Windows qualification, packaging and full-job acceptance | 15% | 35% |

The weighted midpoint is approximately 67%. Most remaining effort is concentrated
in approved production SJI/AISC data and complete rules; sloped/skew and fabricated
chord/web/connection details; final shop identity/rounding conventions; original
customer DWG/XLSX templates; a complete sample-job reconciliation with the
engineers; Windows/AutoCAD performance and acceptance; installer/signing.
Annotation placement gestures and broader CAD interaction polish also remain.

Deck is Phase 2 and excluded from this estimate. There is not enough agreed deck
scope to give a defensible percentage for the combined joist-and-deck product.
