# V12 — reference data, drawing issues and detailing workflows

Implementation record, 2026-10-16. Build 0.12.0. This is an expanded Windows
review build, not a completed or engineer-approved Phase 1 release.
The user requested all remaining work, including girders and bridging. No new
SJI/AISC tables or worked end-detail rules accompanied that instruction.

## Delivered in this increment

| Workflow | Implemented behavior | Boundary |
|---|---|---|
| Reference catalog | Import a project-owned JSON catalog with edition/source/reviewer/date; validate rows and duplicate keys; preserve it in project files and issued archives. | No production SJI/AISC dataset is bundled. Reviewer metadata records what the importer supplies; it does not independently certify the source. |
| Loads and designation checks | Paired uniform service TL/LL inputs in lb/ft; exact designation/span/basis lookup; missing, incomplete, unsupported, outside and pass results with reasons; ranked exact-span candidates. Selection records its source edition/page and input fingerprint. | A pass covers only the imported TL/LL criteria. No inferred interpolation, self-weight, deflection, concentrated-load, slope or bridging calculation. Other span conventions need an approved rule and schema extension. |
| Nonstandard retention | Property dialog asks Yes/No for a failed/unsupported check. Record reviewer/reason; show retained/expired status. Reference manager also supports explicit retention and clearing. | Missing data/inputs cannot be acknowledged as a pass. Acknowledgement never changes the failed status and expires after input or catalog changes. Bulk edits leave visible check results for review. |
| Drawing issues | Archive a complete project snapshot with revision/person/purpose/time. Compare additions/removals/changes to members, supports, annotations, reference systems, libraries, settings and catalog. Save the archived drawing as a separate project. | Local drafting history, not a tamper-proof audit service or structural approval. Existing issues survive undo; an issue is not a publish/send action. |
| Issued marks | Reserve every historic label; retain unchanged issued labels regardless of scan order; give changed definitions unused labels. Deleted members do not free historic labels. | Conservative implementation policy; exact match uses current modeled properties, including loads. No fuzzy equivalence or inferred issued merge policy. |
| Grid attachments | Attach each support endpoint/column point to an X/Y intersection plus exact offsets. Grid edits move attached supports and recalculate attached joist lengths atomically. | Explicit opt-in links. Snapping alone does not attach. Unsupported skew/zero span rejects the entire edit. Detach before deleting referenced axes or manually editing that endpoint. |
| Girder and section records | Manual joist-girder segments can support placed joists, draw on their own layer and appear in support schedules. A searchable imported steel-shape list assigns descriptive sections. | No girder panel/load design, fabrication design, automatic shape geometry or beam/column capacity calculation. |
| Member dimensions and bars | Selected parallel horizontal/vertical joists drive exact spacing chains and quantity/mark/designation group bars. Bars regenerate after re-marking; linked-member deletion is guarded. | User supplies the dimension/bar line coordinate. Native DWG dimensions are editable, not associative inside AutoCAD. |
| Equipment/openings/notes | Manual rectangle outlines, labels, optional equipment weights and free notes. Saved label offsets move individual joist marks without changing piece identity. | Equipment weights are annotations, not automatic distributed loads. Text rotation and exact-offset copying are supported; general model conversion and detail galleries remain future work. |
| Alignment / revision clouds | Explicit-reference grid-end and dimension-line alignment; rectangular clouds with editable DWG arcs and a bounded arc count. | Presentation changes preserve measured coordinates. Cloud shape is our implementation choice. |
| Bridging | Manually entered horizontal, cross and uplift categories, plan endpoints, tag, material and quantity; canvas/DWG schematic line and Excel schedule. | No automatic row count, sizing, end anchorage or top/bottom structural rule. A category label is not fabrication geometry. |
| Excel / DWG | Nine workbook sheets, new annotations and editable member dimensions in native DWG. Drawing footer reports limited TL/LL check count. | Output remains for review. Original customer title block/workbook fidelity and AutoCAD acceptance remain open. |

The classic menu/two-toolbar/black-canvas shell remains. New workflows open as
floating dialogs; actual Windows rendering has not been measured on this Mac.

## Evidence and implementation choices

| Recording evidence | V12 relationship |
|---|---|
| Member/equidistant dimensions and designation groups: `[S2V15-sample2@0:54]` `[S2V17-sample2@0:42]` | Implements exact linked joist chains and group bars; gesture and placement policy are our choices. |
| Bridging categories/material controls: `[S2V17-sample2@2:50]` `[S2V17-sample2@3:33]` `[S2V18-sample2@1:01]` | Implements manual categories/material/quantity, not an inferred selection algorithm. |
| Equipment outlines/weights are drafting information: `[S2V27-sample2@0:10]` `[S2V27-sample2@2:30]` `[S2V27-sample2@4:48]` | Annotation-only baseline. |
| Group marks and mark side: `[S2V30-sample2@0:39]` `[S2V30-sample2@3:56]` | Implements linked bars and numeric label offsets; does not claim the original F2/drag interaction. |
| Explicit nonstandard retention: `[S2V16-sample2@2:16]` | Implements Yes/No retention with provenance; no source capacities inferred from the picture. |

Archive schema, grid-link behavior and issued-mark reservation are implementation
choices awaiting team acceptance. They are not claims about unobserved legacy behavior.

## Test the Windows build

1. Extract `dist/JoistDetailer-Windows-CAD-v12.zip` completely on x64 Windows.
   Run `JoistDetailer.exe` inside `windows-cad-preview-v12`. Runtime included;
   unsigned portable build. A Windows EXE does not run directly on macOS.
2. Choose **? → Load V12 workflow demo**. This synthetic fixture contains 18
   joists, two attached beams, four grid axes, two member dimensions, a group
   bar, equipment/opening rectangles and one manually specified bridging line and a revision cloud.
3. Open **Tools → Drawing issues and changes**. Revision A should show one
   changed joist. That member now has J9; its unchanged J1 peer retains J1.
   Save A as a separate project and open it to inspect the original drawing.
4. Select the upper beam; open **Tools → Attach selected support to grids**.
   Inspect its existing start/end links. Edit grid 2 from 40′ to 41′ in the axes
   table. Both upper-beam ends and all joist reference lengths should update;
   automatic labels require re-marking. Undo restores the full geometry.
5. Select at least two parallel joists and use **Tools → Annotations, member
   dimensions and group bars → Add**. Choose MemberDimensions/GroupMark and
   enter the line position. Vertical joists use Start Y; horizontal joists use
   Start X. The annotation manager also edits/removes notes, equipment and bridging.
6. Open **Libraries → Engineering reference catalog**. The demonstration has
   no installed catalog and must report unavailable checks. Import only the
   team's reviewed data, enter TL/LL, find candidates and inspect source/reasons.
7. Re-mark changed pieces, export native DWG and Excel, and reopen the saved
   project. The workbook has BOM, Notes, End Details, Support Schedule,
   Reference Checks, Issue History, Bridging Schedule, Drawing Annotations,
   and Member Details (first three sheet names follow the existing exporter).
8. Run `Review-Windows-UI.cmd`. It now captures the V12 canvas/reference/history/
   annotation/grid-link/catalog dialogs and exports the workflow drawing/workbook.
   The command must actually run on Windows; compilation alone is not its result.

`Sample-DWG/completion-workflow-demo.dwg` and the paired XLSX/project are ready to
inspect without first building a drawing. No sample capacities are distributed.
The earlier CAD/marking/grid study DWGs are included too.

## Reference data contract

The dialog can save an empty JSON shell. Fill it using
[schema 1](../samples/reference-catalog.schema.json); no numerical engineering
values are provided by this repository.

| Field | Contract |
|---|---|
| SchemaVersion | `1` for a reference catalog (distinct from project schema 2). |
| Id / Edition / Source | Stable dataset identifier, exact edition/errata and source including redistribution permission. |
| ReviewedBy / ReviewedOn | Team reviewer and ISO date `YYYY-MM-DD`. |
| Rows | Designation, Series, Span (`{"Inches": …}`), SpanBasis, TotalCapacityPlf, LiveCapacityPlf, SourcePage, SelectionOrder. |
| SpanBasis | Numeric `1` = recorded grid center-to-center; `2` = recorded inside-wall faces. Neither is inferred as the correct basis for a source table. |
| Capacities | Uniform service lb/ft; positive total and nonnegative live ≤ total. Import cannot establish whether the source's structural assumptions fit a job. |
| SelectionOrder | Nonnegative integer supplied by the team; lower sorts first. This is not a weight or optimization calculation. |
| Shapes | Designation, Depth/Width (`{"Inches": …}`), SourcePage. Descriptive assignment only. |
| DemonstrationOnly | Optional boolean. If true, rows cannot return a passing check or selectable production shape. |

At least one row or shape is required. Duplicate designation/span/basis and shape
names are rejected. Missing exact spans do not interpolate. Changing catalog
content invalidates prior input fingerprints. Previously selected source metadata
remains recorded; issued archives also retain the complete old catalog.

## Verification

Release verification is recorded in `dist/v12-package-verification.json`.
The suite has 188 regression cases: previous behavior plus catalog boundaries,
selection/acknowledgement expiry, property-load parsing, archive integrity,
issued-label preservation, geometry rollback, annotation linkage/copy/rotation, revision-cloud arcs, grid alignment, member dimensions
and nine-sheet XLSX/DWG read-back. Synthetic capacities exist only in test code.

LibreDWG 0.14 independently decodes the five V12 sample DWGs, including the new
18-joist / two-dimension workflow drawing. Its known SDK diagnostic
warnings remain in `outputs/dwg-v12/validation`; see the [V11 compatibility
record](20-native-dwg-export.md). Reader success is not AutoCAD acceptance.

## Work still required for completion

| Remaining work | Needed to close it |
|---|---|
| Production SJI/AISC data and full engineering checks | Approved editions, permitted data, span/load conventions, expected results and worked end/slope/skew/bridging/girder rules. Current exact TL/LL lookup is deliberately narrower. |
| Remaining detailing behavior | Condition gallery/applicability, general model offset/conversion, extra section/label controls, approved automatic shared-template propagation and complete fabrication grouping policy. |
| Customer deliverables | Original DWG/title block/fonts and XLSX/template/formulas; full placed Washington/Wisconsin/Charlotte jobs reconciled and accepted by the engineers. Current PDF fixtures do not specify every placement. |
| Windows release qualification | Run the EXE/capture harness, interactive tests at display scales, crash/recovery and representative large-job tests. Target AutoCAD AUDIT/open/edit/save/reopen. Installer and code signing for final distribution. |
| Deck | Remains the separately agreed Phase 2 scope; this increment does not implement deck detailing. |

V12 closes substantial software workflow gaps, but does not justify a 100%
completion claim. The V11 percentage was a rough planning estimate, not an
acceptance measurement. The remaining gates above are a more useful status.
