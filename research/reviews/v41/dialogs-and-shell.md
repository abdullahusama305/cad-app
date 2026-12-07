# V41 dialogs and shell review

Reviewed 2026-11-11. Scope: engineer feedback in attachment `5a1e7723-97cc-4871-84c1-451bca4ea1b3/Pasted text.txt`, shell, preferences, typography, and standard presentation controls. Notes/BOM and section galleries have separate owners and evidence records.

## Reference identity and coverage

The user clarified that “Sample Project 3” in the feedback means the supplied **Complete Sample Project no.2** ZIP. Sample 2 is therefore the confirmed target; there is no unresolved Sample 3 input request. The separate `Sample Project (Grids Layout_3)` clip is only the third grid-layout segment.

Fresh visual review opened all 13 chronological overview contact sheets in `dialogs/overview-00.jpg` through `dialogs/overview-12.jpg`. They cover all 51 existing research sessions: 3 grid-layout clips, 16 introduction clips, 31 Sample 2 clips, and the additional legacy `V01-sample` session. [dialog-overview-index.json](dialog-overview-index.json) lists exact timestamps, source frames and contact sheets.

- 612 overview slots, 483 distinct source frames; some sparse sessions repeat their nearest extracted frame.
- Every overview sheet was actually opened and visually reviewed from its first to last chronological slot.
- This is **sampled chronological coverage**, not continuous real-time playback or a claim to have inspected every frame or every transient dialog.
- Target dialogs below were separately opened at full source resolution. The inventory exposes gaps in sampling rather than treating omitted intermediate seconds as reviewed.

## Full-resolution observations and implemented changes

| Source | Observed | V41 implementation | Boundary |
|---|---|---|---|
| [V05-intro@0:00] `research/sessions/V05-intro/frames/f0001_00h00m00s.png` | “Dimension Preferences”; two-column Length Accuracy, Angle Accuracy, Number of elements for equidistant dimensions, Show quantity; checkbox in Automatic leader creation group header; Minimum space required; Show metric values; OK then Cancel. | Compact two-column dialog with these fields, group and action order. Minimum-space entry follows the leader checkbox. Existing new-dimensions-only persistence retained. | DPI-independent WPF sizing replaces literal source pixel dimensions. Existing supported accuracies retained; no new calculation rules inferred. |
| [V07-intro@3:15] and [V07-intro@3:43] `research/sessions/V07-intro/frames/f0038_00h03m15s.png`, `f0040_00h03m43s.png` | “General Preferences”; Auto Save → Plan with Activate, Confirm saving, Minutes; Positions with Global/Reference System radio buttons; AutoCAD Version; OK then Cancel. A List only autosave control is inactive in the shown context. | Compact grouped window, exact functional captions and radio controls. Auto Save controls enable/disable together. Long explanatory paragraphs moved to a concise tooltip. | Rebuild keeps separate recovery copies and its supported AutoCAD 2013/2018 formats. Does not introduce a nonfunctional List only control or claim support for the source's older 2005/2006 format. |
| [V01-intro@2:42] `research/sessions/V01-intro/frames/f0015_00h02m42s.png` | Dense “General Info” dialog, grouped fields and ordinary small sans-serif controls, no oversized heading. | Reinforces compact standard control typography used in the preference revisions. | This frame is General Info, **not** evidence for a Drawing Parameters layout. Existing Drawing Parameters fields are retained in a compact rebuild layout. |
| [S2V05-sample2@1:24] and overview coverage | Classic compact menu/toolbar shell and black drafting canvas. | Existing ten top-level menus and drawing toolbars retained. Standard color-preset commands removed; duplicate display route and nonfunctional status menu item removed. | No claim that the complete rebuilt menu tree is pixel-identical. Existing additional implementation tools remain accessible under the ? (Help) menu → Advanced tools; studies remain under ? (Help) → Sample studies. |

### Engineer-requested policies, distinct from recovered source facts

- **Arial** is the shared application-window default. This follows the engineer's consistency request; the raster video does not identify an installed font file. Existing explicitly chosen drafting-text fonts are retained by the drawing-text model.
- Drawing Parameters no longer exposes editable workspace background, standard layer color, standard lineweight, or a checkbox for disabling required plot lineweights. Saving applies `WithFixedDrawingStyle()`; root-owned style code supplies the fixed palette and weights.
- Linetype editing and restoring drawing defaults remain under a collapsed Advanced expander. The user specifically requested video-style gridlines, so linetype behavior is retained rather than conflated with color customization.
- General and Dimension Preferences preserve source field order and meaningful groups. The drawing-settings dialog was compacted and stripped of implementation prose; its remaining fields are existing rebuild settings, not a claim to recover an unseen source dialog.
- Reference catalog/verification tools, manual table entry, reference-bridging review and compatibility gridline normalization are still available under the ? (Help) menu → Advanced tools. Model-editor commands that previously appeared under Preferences without editing any preference were removed from that menu; the same model editors remain in Option/Tools.
- Notes Library now routes to the source-style dialog implemented by the Notes/BOM agent. Its editing semantics are recorded separately.

## Gridline and drawing-style cross-check

Read-only review confirms `CadLinePatterns.VideoGrid` remains `JD_GRID`, with alternating long dash / short dash calibration `.625, -.125, .125, -.125` paper inches. Both viewport and native DWG use the same catalog. This numeric calibration is an implementation policy; the visible pattern is supported by [S2V02-sample2@0:45] and [S2V05-sample2@1:30], not a recovered proprietary numeric setting. Selection changes divide out pen width so dash spacing does not stretch when selected. The V41 fixed-palette work preserves the saved linetype choice.

Root-owned style review also confirmed native TEXT/MTEXT receives explicit white-on-dark AutoCAD index 7 and 0.18 mm in the shared exporter Add helper, independent of parent geometry layer; the original layer is retained for visibility. Therefore green bridging geometry does not imply green exported bridging text. Print-preview layer brushes are black on white. No source edits were made in those root-owned files during this review.

## Validation and limits

- `App.xaml`, `MainWindow.xaml`, and `ProjectSettingsDialog.xaml` parse as valid XML after the scoped edits.
- `MainWindow.UiReview.Preferences.cs` adds **Windows-only, not yet executed here** checks and screenshots for the actual WPF dialogs: Arial inheritance, General Preferences field enablement, leader minimum-space enablement, source OK action, no background/color/lineweight editor, collapsed Advanced fields, preserved Help routes, and no project mutation on cancel.
- No .NET builds were run by this agent; the parent coordinates solution builds and packaging.
- macOS cannot execute the WPF windows. Exact rendered alignment, DPI behavior and Windows font metrics remain Windows acceptance checks, not facts inferred from XML or compile success.
- This pass does not claim all dialogs or every video second are visually identical. It records the complete sampled inventory and the exact full-resolution comparisons made in this pass.
