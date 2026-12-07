# V26 — Selection-based alignment and drawing primitives

Version 0.26.0 implements the next alignment and drafting workflows from Sample
Project 2. V25 and older packages remain available. This phase advances F09,
F13/F14 and F33/F34 in the [feature inventory](33-sample2-feature-audit.md).
It does not finish the remaining marking, transfer, engineering or visual-parity
backlog.

## Evidence and matching decisions

O = observed in frames; S = stated in narration; I = implementation choice.
Targeted frames are retained with source/frame SHA-256 hashes in
`research/reviews/v26/frame-index.json`. The contact sheets are review aids,
not screenshots of our Windows application.

| Workflow | Source evidence | V26 implementation |
|---|---|---|
| Multiple dimensions and alignment | O/S: selected dimension text changes color and lines align [S2V03-sample2@2:38] [S2V03-sample2@2:44] | Ctrl+Shift+click dimensions or select them with a window/crossing box. Choose Tools → Align → Align dimensions. Last pick is the reference. Multiple selected grid dimensions can also be deleted in one undoable operation. |
| Last-selected grid reference | S: reference is the last selected grid [S2V04-sample2@1:24] [S2V04-sample2@1:42]; O: selection and confirmation [S2V04-sample2@1:52] | Ordered selection; selected items blue, reference cyan. Dedicated left/right/top/bottom toolbar and menu commands, with a compact confirmation. Existing table-based alignment remains available. |
| Right-side grid alignment | O/S: selected horizontal axes align at right [S2V05-sample2@2:13] [S2V05-sample2@2:17] [S2V05-sample2@2:21] | Uses the last selected reference's corresponding end. Axis coordinates, jog offsets and dimension measurements remain unchanged. Invalid extents or incompatible frames reject the whole edit. |
| Drag between first and last axis | O/S: complete intervening chain [S2V04-sample2@0:31] [S2V04-sample2@0:40] | Existing drag/click chain now captures the pointer during the drag and retains the click-click alternative. Source distance labels remain geometry-derived. |
| Move crowded dimension text | S: F2 edits labels, dragging text down [S2V04-sample2@0:46] [S2V04-sample2@1:00] | Edit-label mode (default F2) permits two-dimensional grid-text movement. Ordinary label drag remains along the dimension. The numeric editor exposes along/normal offsets; custom text stays intact. |
| Offset to Construction Line | O/S: axis context offset creates construction lines [S2V27-sample2@0:47] [S2V27-sample2@0:58] [S2V27-sample2@1:03] | Enables the existing checkbox in Item Offset (Axes). Count/spacing plus a side pick create construction references and retain the source axis. Construction lines also have properties, repeat offset and delete context commands. |
| Rectangle and line work | O/S: rectangle corners snap to construction intersections; additional lines follow [S2V27-sample2@2:08] [S2V27-sample2@2:17] [S2V27-sample2@2:29] | Standalone Line and Rectangle tools in the second toolbar and Tools → Drawing. Exact clicks, object/grid snap, line Ortho, preview, repeat, cancel, edit, copy and undo. |
| Persistent reference dots | O/S: dot command followed by four dots and deletion of construction lines [S2V27-sample2@2:50] [S2V27-sample2@2:57] [S2V27-sample2@3:07] | Reference point (dot) places independent persistent marks. Removing construction guides leaves the marks and line work in place. Dot centers are snap targets. |
| Ellipse command | O: Ellipse tooltip; S: named drafting command [S2V27-sample2@3:52] | Axis-aligned ellipse from two opposite bounding-box corners, with native DWG ellipse output. The footage names the tool but does not establish its full construction/edit modes; the two-corner method is I. |

The toolbar groups Line, Rectangle, Ellipse and Reference point (dot) together,
using small vector icons and the existing classic shell. Alignment controls are
adjacent. The exact original icon artwork, complete toolbar positions, dialog
sizes and every Windows interaction have not been verified as pixel-identical.

## Behavior and boundaries

- Ctrl+Shift+click adds an item or promotes an already-selected item to reference.
  Selecting a different category starts that category's selection. Mixed axes and
  dimensions are not aligned together. After a box selection, pick the intended
  reference last. Ordinary boxes retain framing selection when they hit framing; otherwise they
  select dimensions, then axes. Ctrl+Shift+box gives grid items priority. This
  ordering is I. Single normal clicks restore single selection.
- Axis-end alignment is restricted to the same system, family and rotation frame.
  Left/right select the world-X extreme; top/bottom select the world-Y extreme.
  At 180° the corresponding local start/end reverses. Unshown arbitrary-frame
  conventions are I. Cross-frame alignment is rejected rather than guessed.
- Ctrl+Shift at a bubble/end still stretches the drawn end; a click without a
  four-pixel drag selects it. Original bubble offsets remain unchanged. A move
  that invalidates an attached intersection rejects without changing the project.
- Normal label offset is in the first axis's local direction; along offset is in
  its perpendicular dimension direction. Geometry and actual distances never
  change when text moves. Both offsets survive save/reopen, undo and DWG export.
- Line/Rectangle/Ellipse use two clicks; dots use one. Each completed item is one
  undo step, and the tool repeats until Esc. Hover and unfinished clicks do not
  write to the project. Alt bypasses object snap for primitive placement; grid
  snap, if enabled, still applies. Ortho constrains only a line's second endpoint.
- Primitive corners/endpoints, line midpoints, ellipse centers/quadrants and dots
  become object-snap targets. Intersection snaps include the existing visible grid
  and construction references. Arbitrary ellipse intersections/tangencies and
  general line-to-line intersection snapping are not implemented in this release.
- A square center grip moves an entire primitive; round endpoint/opposite-corner
  grips reshape it. Double-click/Enter opens exact coordinates. Right-click offers
  copy-by-offset and delete. These editing controls are I where not demonstrated.
- Draft shapes are independent of structural members. They never create a beam,
  equipment load or BOM quantity. Text/equipment annotations remain separate tools.
  A snapped drafting point is a recorded coordinate, not a live member attachment.
- Dot diameter defaults to six model inches and is editable. The viewport keeps
  a two-pixel minimum radius for visibility. These size choices are I. Native DWG
  dots are filled zero-hole donuts made from closed, wide two-arc polylines; they
  are not engineering load objects or AutoCAD POINT entities.
- Construction-line offsets use a documented left/right convention looking from
  start to end. Generated names use `_n`; exact original naming and context-dialog
  flow remain unverified. Axis offsets retain the recorded side-pick sequence.
  Construction guides remain nonplotting in DWG as in the existing exporter.
- New video-default drawings use yellow DETAILS line work/dots, matching the
  observed frame. Existing saved layer colors stay unchanged. Display → Restore
  video colors applies that palette to an older project and is undoable.

## Files and compatibility

New projects use schema 13. V26 reads schemas 1–12; absent primitive fields and
normal offsets retain earlier behavior. Saving a primitive or displaced label
promotes an older project to schema 13. Keep a pre-upgrade copy if an older app
must still open it. New enum values are appended; prior annotation kinds retain
their saved numeric values.

Native DWG exports contain editable LINE edges, ELLIPSE entities, filled donut
polylines and native dimensions. The first selected dimension axis defines text
coordinates correctly through quarter-turn rotations and reversed directions.
The Excel Drawing Annotations sheet records primitive coordinates and dot diameter;
Dimension Labels records measured values, display text and both label offsets.
Neither sheet turns drawing geometry into a material quantity.

## Windows test steps

Extract all of `dist/JoistDetailer-Windows-CAD-v26.zip`, then run
`JoistDetailer.exe`. Keep its DLLs, Samples and ThirdParty folders together. The
Windows x64 runtime is included. The EXE cannot run directly on macOS.

1. Choose **? → Load alignment and drafting study**. It is a synthetic drafting
   fixture with three vertical axes, two grid dimensions, four construction guides,
   a rectangle, one line, two ellipses and four dots.
2. Ctrl+Shift+click X2, X1 and A1 **last**, on their axis lines. A1 becomes cyan.
   Choose **Tools → Align → Align axes top**, then Yes. Their top extents match
   A1; spacing stays 10′. Undo restores the original extents. Repeat for bottom.
3. Ctrl+Shift+click the `EQ.` dimension and the higher `10′-0″` dimension last.
   Choose Align dimensions. Both lines align; `EQ.` remains displaced below its
   line and both measured values remain 120 inches. Undo the alignment.
4. Press the assigned Edit labels key (F2 by default). Drag `EQ.` horizontally
   and vertically. Double-click it to inspect exact along/normal offsets and the
   measured distance. Clear custom text separately if desired. Save/reopen.
5. Right-click A1 → Offset. Check **Offset to Construction Line**, enter count
   and distance, accept, then click a side. A1 remains unchanged. Right-click a
   new construction line to offset, edit or remove it. One Undo reverses each edit.
6. Use Rectangle to click two construction intersections. Use Line to connect
   points; use Ellipse to pick opposite corners; place dots on the corners. Esc
   exits a repeated command. Esc before the second click leaves nothing behind.
7. Select a shape and drag its square center or round endpoint/corner grip. Esc
   during a drag restores it. Double-click to edit exact coordinates; right-click
   to copy. Delete construction guides and check that the shapes/dots remain.
8. Export native DWG/Excel. `Sample-DWG` includes before/aligned projects, both
   AutoCAD 2013 and 2018 outputs, and two workbooks for comparison.

## Verification and remaining work

Release build: zero warnings/errors. **467 regression checks passed**, including
21 new checks for ordered selections, all four alignment sides at 0°/180°, linked
reference rejection, atomic dimension deletion, construction offsets, primitive
preview/cancel/stale-source/edit/copy/undo, exact geometry, legacy schema loading,
plan-copy remapping, rotated text and native DWG persistence.

LibreDWG 0.14 independently reads all four exports with `SUCCESS 0x0`. Independent
checks verify ellipse axes/ratios, four closed filled dots and their exact centers,
four rectangle edges, a line, retained JD_GRID, yellow details, unchanged 120-inch
measurements and the expected native label positions before/after alignment.
Openpyxl verifies both workbooks. Evidence is in `outputs/v26-verification/` and
`outputs/dwg-v26/validation/`, with compact reports in the ZIP's Verification folder.

The Windows review harness adds captures 92–98 and assertions for selection order,
line preview/commit/repeat and undo. **It was not executed on the Mac build host.**
Windows 100/150/200% DPI, real mouse/keyboard gestures and AutoCAD audit/edit/regen/
save/reopen/plot acceptance remain pending. Cross-compilation and independent DWG
parsing do not establish those results.

Still open: exact member equal-spacing/group-arrow presentation, broader shared
beam/joist offset and attachment choices, ellipse construction variants, original
clipboard workflow, combined joist/girder marking, customer DWG-template transfer,
and engineering-derived bridging/end rules. See the inventory for the full list.
