# Fixed drawing style and zoom

Source: [engineer feedback](../../references/engineer-revisions-2026-11.txt). These numeric weights and named colors are explicit requested revisions, not recovered video constants. The user clarified Sample Project 3 means Sample Project 2.

- Core `FixedDrawingStyle` fixes element colors and physical lineweights. Legacy saved styles remain readable, but rendering resolves the new fixed standard. Linetype choices remain independent, including the existing video long/short grid dash pattern.
- Main and placement viewports use 96-DIP/inch physical-mm strokes. Member and section labels are white; selection colors are transient interaction feedback.
- Text/dimension/note heights resolve from paper scale (readable 10–48-DIP range for explicit heights), without camera zoom. Grid bubble radius is 13 DIP. Insertion points and leader anchors still follow model geometry. These screen sizing constants are rebuild policy, not claimed proprietary source measurements.
- Native DWG uses distinct perimeter/rib/bearing/section/border roles, fixed standard layer weights and explicit 0.18-mm text/dimension weights. Plot lineweights remain enabled in color and monochrome exports. External title-block geometry is retained as authored.
- Windows drawing-overview print uses a separate internal monochrome paper mode, preserving the same vector stroke hierarchy without exposing workspace color editing. It remains a fit-to-page overview; native DWG retains engineering sheet scale.
- Windows UI harness measures actual WPF text-layout sizes over 0.25/0.5/1/2/4 zoom, verifies cancel/no-mutation and captures preferences. Compiled, not executed on macOS.

Regression checks cover legacy style overrides, derived styles for legacy projects, deck perimeter/rib classification, both native DWG versions in color/monochrome, and native plot/text/dimension weights. Final independent reader results are in `outputs/v41-verification`.
