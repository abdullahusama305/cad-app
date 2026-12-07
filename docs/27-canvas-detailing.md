# V18 — canvas placement and detail grips

Implementation record, 2026-10-18. Windows build **0.18.0**.

V18 makes the V17 detail annotations available through point picking and grip
editing in the classic drawing workspace. It retains the numeric editors and
schema 7. This is a drafting interaction increment, not an engineering-rule
or fabrication-design release.

## Delivered behavior

| Tool | Implemented behavior | Boundary |
|---|---|---|
| Place on drawing | One options dialog selects leader, detail/sheet bubble, horizontal/vertical point dimension or joist end diagram, with text, height and repeat setting. | Existing numeric coordinate dialogs remain available. Other annotation kinds retain their existing editors. |
| Leaders and callouts | Pick the arrow/reference point, inspect the live preview, then click the label/bubble position. | Callout numbering remains explicit. Repeating does not increment its number. |
| Point dimensions | Pick two points, then the dimension-line position. Both references may belong to one member. | Direction is chosen in the options dialog. Zero projected separation is rejected without consuming the second pick. |
| End diagrams | Pick a placed joist endpoint/midpoint, then its diagram origin. | This remains a recorded-data schematic without fabricated chord/web/connection geometry. |
| Member snaps | Exact support and placed-joist start/midpoint/end points; a column supplies its start point. A linked snap is labelled on screen. | The object-snap toggle governs availability. Overlapping candidates use nearest screen distance; zoom in or use the numeric editor to disambiguate. |
| Free points | Hold Alt while picking a reference to retain the snapped coordinates as a free point. Grid snapping and visible grid intersections remain available. | Free points do not follow later member moves. Grid intersection picks store coordinates, not grid links. |
| Selection and properties | Click detail text/linework to highlight it and expose grips. Double-click or Enter opens its numeric editor. Right-click offers properties, detach where applicable, and delete. | Canvas selection/grips cover the four V17 detail kinds; mixed member/detail box selection is not included. |
| Label grip | Drag the square grip to move the note, bubble, dimension-line location or diagram origin. | Reference points stay fixed, including free points. Existing copy-with-offset behavior is unchanged. |
| Point grips | Drag round grips to change references. Member snaps create/reassign live links; Alt makes the target free. | Joist diagram reassignment uses its properties editor. No member geometry is changed. |
| Repeat, cancel, undo | Each completed item or grip edit commits once. Repeat reuses the selected settings. Esc discards the unfinished operation and ends the tool; completed items remain. Lost mouse capture cancels a drag. | Invalid drags keep the original annotation. Changing project/plan/tool cancels transient work; a stale source is rejected at commit. |
| Persistence/output | Same schema 7 records, immutable issued drawings, live DWG geometry and Detail References workbook rows. | Native DWG remains a one-way handoff. No new engineering or marking equality rules. |

## Evidence and implementation choices

The recording demonstrates drafting text, rotation and copy behavior
`[S2V12-sample2@2:50]` `[S2V12-sample2@3:05]`. V18's click sequence, Alt modifier,
square/round grips, nearest-member snap priority and context menu are our
implementation choices. They are not asserted to reproduce the legacy gestures
exactly. The classic menus and existing numeric editor layout remain in use.

## Windows exercise

1. Fully extract **JoistDetailer-Windows-CAD-v18.zip** on x64 Windows. Run
   `windows-cad-preview-v18/JoistDetailer.exe` with its Samples and ThirdParty
   folders beside it. The .NET runtime is included; the portable build is unsigned.
2. Choose **? → Load V18 canvas detailing demo**. This synthetic model contains
   18 joists, two detailed girders and five detail annotations produced through
   the new placement operations. Its leader was moved with the label operation;
   the free dimension's second point was changed to produce **275.25 inches**.
3. Use **Tools → Detail annotations → Place on drawing…**. Choose a leader,
   enter text, enable repeat and object snap. Click a joist midpoint; confirm the
   on-screen linked member name, move to the note location, then click again.
   Repeat once, then Esc. Each completed leader has its own Undo.
4. Place a horizontal or vertical point dimension with three clicks. Try a
   second point with zero separation in the chosen direction: it should be
   rejected while the first pick remains. Hover previews must not change the BOM,
   saved-state flag or undo history. Esc before the final click creates nothing.
5. Select a leader or callout. Drag its square grip to move only its label;
   drag its round grip to another member snap. Hold Alt during a point pick to
   make it free. Drag then press Esc; the original must remain intact.
6. Double-click a detail or press Enter to edit it numerically. Right-click to
   detach its references or delete it. Undo should restore the exact references.
   Move a bearing support: linked points follow; free points stay fixed.
7. Save/reopen and export native DWG/Excel. Compare
   `Sample-DWG/canvas-detail-workflow-demo.dwg` with its paired 13-sheet workbook:
   five detail annotations, six explicit anchors and a Detail References sheet.
   In AutoCAD check AUDIT, editing, REGEN, save/reopen and plotting.
8. Run **Review-Windows-UI.cmd**. The harness adds **five V18 capture stages (63–67)** and drives
   the same canvas placement/drag handlers for previews, links, repeat, cancel
   and undo. Real mouse/keyboard input, 100%/150% DPI, Windows launch and AutoCAD
   acceptance still need execution on a Windows host.

## Verification and remaining work

**310 core/workspace/export checks pass.** The Release C#/XAML build and x64
self-contained publish pass. Independent LibreDWG checks cover twelve main
drawings, two package drawings and 128 metadata-boundary drawings. Seven workbooks
reconcile; both detail demos retain exact coordinates and native dimensions.
The package includes verification reports and independent geometry renders.
Those renders are not Windows or AutoCAD screenshots.

This reduces the interaction work remaining after V17. The broad Phase 1 estimate
remains **65–70% implemented**, because the larger outstanding areas are unchanged:
approved SJI/AISC reference data and complete rules; slope/skew and fabricated
details; final shop identity/rounding policy; customer DWG/XLSX templates; complete
job review with the engineers; Windows/AutoCAD qualification, performance and
installer/signing. Pointer placement for other annotation types, multi-selection
and broader drafting polish remain. Deck Phase 2 is excluded from this estimate.
