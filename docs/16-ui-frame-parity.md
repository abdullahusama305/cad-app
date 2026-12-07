# Frame review and V7 interface implementation

Reviewed 2026-09-23. This records direct visual observations separately from our
implementation. The user requested the video interface as the priority. This
supersedes the earlier proposed change of visual style. No vendor icon artwork
or help-page image is included in the shipped application.

## Reviewed frames

Paths below are relative to `research/sessions/`. The original local frames are
research evidence; packaged Windows captures are generated separately.

| Source frame | Observed arrangement | V7 counterpart | Remaining differences |
|---|---|---|---|
| `V01-intro/frames/f0002_00h00m12s.png` `[V01-intro@0:12]` | Ten menus, two compact icon rows, full black drawing area, bottom status strip; yellow dimensions, magenta members and white marks. | Maximized classic shell, original vector icons, unified model/grid canvas and coordinate status. | Icons are original. The second toolbar exposes reference/plan/filter/snap selectors. Not every legacy command exists. Exact spacing/font/rendering comparison needs Windows. |
| `V01-intro/frames/f0014_00h02m39s.png` `[V01-intro@2:39]` | General Information belongs to Preferences, shortcut Ctrl+I. | Preferences → General Information, Ctrl+I. | Other menu entries expose the currently implemented subset. Unsupported structural/output commands remain unavailable. |
| `V01-intro/frames/f0015_00h02m42s.png` `[V01-intro@2:42]` | Project parties on the left; office/detailer/checker and dates on the right; joist/transfer settings below. | Editable project header and parties, nullable dates, plant, grade, paint, recorded ASD/LRFD choice. | No joist fabrication rounding, automatic marks, Canadian mode or native CAD transfer. Metadata does not run engineering checks. |
| `G01-grids/frames/f0030_00h02m00s.png` `[G01-grids@2:00]` | Compact Item Offset (Axes), count/distance/total, auto-mark parts and number ordering. | Narrow dialog with total distance, prefix/auto-mark/suffix and ascending/descending choice. | Arbitrary-angle/arc offsets remain disabled; only axis-aligned grids are supported. |
| Side selection after the offset form `[G01-grids@2:07]` `[G01-grids@2:15]` | Choose the side in the drawing. | OK starts side selection; click commits all axes as one undoable edit; Esc cancels. | Exact legacy treatment of every input combination remains unverified. |
| `G01-grids/frames/f0073_00h04m58s.png` `[G01-grids@4:58]` | Floating Axes window; X/Y tabs; Name, Spacing, Running, Start, End, Length, Side, State. | Reusable floating Axes table, both tabs and those columns. | Our window also exposes reference-system and attached-dimension controls. Keep Spacing/Keep Running semantics remain Q37. |
| `V04-intro/frames/f0048_00h04m29s.png` `[V04-intro@4:29]` | General fields above left/right end groups, a central joist sketch, positions/notes below. | General tab, EXT/Type/BD/C/SH/BCX, attachment names/positions, original schematic, notes and OK/Cancel. | Help-page evidence, not a completed edit transaction. F and unsupported engineering fields are not guessed. Diagram is not to scale. |

## Implementation conventions

- New drawings start with perpendicular A1 and 1 axes at zero. Their -10′ to 50′
  extents are a useful starter convention, not recovered numeric defaults.
- The video color preset applies to new drawings and explicitly loaded demo
  copies. Saved projects retain their stored colors. Display → Restore video
  colors is undoable and preserves other custom layers.
- Empty templates remain settings-only projects. Charlotte contains observed
  list data; unrecorded CAD positions are not invented to fill the canvas.
- Current libraries and tables remain functional floating editors. Their full
  internal layout is not claimed identical to every legacy library window.

## Verification boundary

The solution compiles with zero warnings/errors and 99 core/workspace/export
checks pass. These verify exact arithmetic, transactions and persistence; they
do not execute WPF.

On x64 Windows, run **Review-Windows-UI.cmd** from the extracted V7 package. It
loads the bundled CAD demo, renders actual WPF content, opens/closes/reopens all
six floating editors, captures the three redesigned dialogs, checks selection,
and checks offset cancellation/commit/undo. It writes PNGs and a JSON result to a
new directory under `%LOCALAPPDATA%\JoistDetailer\UI-Review`. It skips normal
recovery prompts/checkpoints and uses an in-memory sample copy.

The harness is compiled but has not run on this Mac. Its screenshots exclude
the operating-system title bar. A human comparison with the frames above is
still required, including 100%/150% display scaling, text clipping, keyboard
navigation and the complete manual exercise in [Windows preview](15-windows-preview.md).
Do not call this interface an exact replica until those results have been reviewed.
