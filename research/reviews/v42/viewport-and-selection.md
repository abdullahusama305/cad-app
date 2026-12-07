# V42 — viewport responsiveness and selection

## Request and evidence boundaries

The V42 engineer feedback (`23f46a64-2a99-4e68-8592-76ebfc027745/Pasted text.txt`) explicitly requests smooth pan/zoom, practical picking of nearby members, a smarter cross cursor, fewer context-menu items, direct Move, and unconditional Escape cancellation. These are authorized usability changes. The algorithms and tolerances below are implementation policy, not recovered proprietary algorithms.

Fresh full-resolution frame checks:

| Frame | Observed |
|---|---|
| `research/reviews/v26/frames/S2V03-158.png` | Selected dimensions differ from normal grid graphics; the pointer is an arrow over the drawing. [S2V03@2:38] |
| `research/reviews/v26/frames/S2V04-096.png` | Black drawing canvas, fine axis lines, chain-pattern grid line, ordinary arrow cursor during grid work. [S2V04@1:36] |
| `research/reviews/v26/frames/S2V05-137.png` | Selected grid axes and the alignment confirmation are visible; pointer shape is an arrow. [S2V05@2:17] |
| `research/reviews/v35/frames/S2V11-0315.png` | Beam properties over the drawing; visible columns and beams retain their distinct colors. [S2V11@3:15] |
| `research/sessions/V15-intro/frames/f0049_00h02m43s.png` | Help describes attached arched beams and right-click Convert to Arc/Line commands. Those commands remain in the compact menu's secondary submenu. [V15-intro@2:43] |

These sampled frames do **not** establish a precise crosshair arm length, pick aperture, wheel acceleration, overlap-cycling algorithm, or renderer performance. The new 8-DIP pickbox, short four-arm crosshair, 10-DIP hit aperture, and Tab cycling are explicitly inferred usability policy under the user's current request. They are not described as pixel-identical recovery. The crosshair enlarges for active drawing tools, gives way to the pan cursor, and uses the existing exact snap marker. No saved drawing geometry or exported cursor graphics are added.

## Inspected code-path problems and changes

| Previous code path | V42 implementation |
|---|---|
| Every idle `MouseMove` rebuilt all drawing commands, member labels, annotation geometry and hit bounds. | Retain the base `DrawingGroup`; pointer/snap/tool-preview overlays reuse it. Model, setting, selection, scale, size and DPI changes invalidate the scene. |
| Every pan event regenerated the full drawing. | Translate the retained vector drawing during a pan; rebuild hit bounds once on release. The drawing is retained outside the viewport clip, so newly exposed content is available without blank tiles. |
| Every wheel event applied a full 20% step regardless of its delta. | Cursor-anchored proportional wheel input: `1.15^(delta/120)`, including small wheel deltas, with the existing scale limits. No animation. |
| Each snap search regenerated all reference intersections and resolved all member snaps. | Cache exact world-space candidates per project/plan/reference/settings snapshot; only cursor-dependent nearest points on arcs remain live. |
| Selection-only shell refreshes repeated placement and BOM mark analysis. | Identity guards skip unchanged model and annotation inputs. Geometry and fixed-style text are cached independently of view translation. |
| Joists were always considered before supports, both at 6 DIP. | A bounded spatial index ranks joists/supports together by actual segment or label distance within 10 DIP; stable ID breaks ties. Curved polylines and endpoint/column points are supported. |
| Overlapping members could be unreachable. | Tab / Shift+Tab cycles the nearby candidates under the pointer. Double-click retains the selected candidate when it remains in that hit set. Ctrl+click keeps existing multiple-selection behavior. |
| Member context actions differed by type and omitted common operations for columns. | Shared compact Properties, Copy, Move, Delete, Label position actions for every member type. Secondary offset/arc operations remain available in More drafting tools; existing visibility controls remain. |
| Move required opening the transform dialog. | Two canvas picks (base/destination), lightweight member ghost, existing snap/Shift tracking, one callback to the existing workspace transform. Escape discards the preview. |
| Escape completed an unfinished leader or advanced wall creation. | Enter completes/advances these commands; Escape always cancels. Prompt text was updated. |

The source IDs, support attachments, station references, and decimal project geometry are unchanged by viewport operations. The pan/zoom/index math uses doubles only for transient screen coordinates. Direct Move is committed through the existing workspace operation, which retains IDs and enforces association validity; this viewport does not bypass those checks.

## Verification scope

`ViewportInteractionSpecs` covers anchored zoom, partial-delta composition, zero delta, zoom limits, exact pan displacement, unbiased nearby ranking, endpoint/column/label/curved hits, stable forward/reverse cycling, very long off-screen members, and indexed-vs-brute-force agreement across 1,200 random positions with 600 members.

`WritePerformanceReport` records index build and 10,000 indexed/linear hit-query timings with equal hit totals. This is a repeatable CPU selection microbenchmark, **not** Windows WPF frame-rate evidence. The separate realistic 500-joist workspace fixture is owned by the sample/workflow verification work.

`ReviewViewportInteractions` is a Windows-only harness: repeated hover does not rebuild the scene; pan reuses it; release refreshes hit bounds once; 9-DIP picking works; the move ghost is visible; cancellation does not invoke its commit callback; project serialization is unchanged. It has not been executed on this macOS host. Actual Windows input, GPU/rendering, high-DPI display, and visual smoothness still require the Windows run.

No source-video algorithm or exact proprietary cursor parity is claimed. PDF line hierarchy and shared drawing style are handled by the parallel V42 drawing-standard review; this change preserves those line/text styles in retained rendering.

## Final integration additions

- Automatic joist/girder mark prefixes and generated quantity/mark ranges use the shared PDF-supported bold emphasis. Designation and dimension text stays regular. The retained text cache includes its emphasis ranges in the key; explicit text styles continue to control their own typography.
- Display management now supports every structural member, including joists, beams and girders. Hiding removes the member from drawing, picking and snap candidates; its exact model, bearing links and BOM quantity remain unchanged. The hidden-object catalog can restore it even when it cannot be clicked. The native exporter uses the same visibility rule.
- `MemberVisibilitySpecs` covers eligibility, owned-level rejection, unchanged geometry/marks/BOM, selection and snap exclusion/restoration, persistence, undo/redo, plan-copy ID remapping and deletion cleanup. The same stored visibility record is used; no schema migration or structural calculation is introduced.
