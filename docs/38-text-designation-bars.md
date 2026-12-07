# V29 — Text Editor and designation bars

Implementation record, 2026-10-28. O = observed, S = stated. Implementation choices are separate from recovered source behavior.

| Feature | Evidence | Implemented behavior |
|---|---|---|
| Text Editor | O [S2V12-sample2@2:12] | Compact Text, Style, Justification and Properties groups. Multiline text, font, architectural height, Italic/Bold/Underline, nine justification points, rotation, layer and OK/Cancel. |
| HIGH/LOW text | O [S2V12-sample2@2:25]; S [S2V12-sample2@2:03] | Independent text rotates and scales in model inches; editing text does not change beam geometry or engineering properties. |
| Copy/paste and edit | S [S2V12-sample2@2:46] [S2V12-sample2@3:05] | Ctrl+C retains text/style/rotation. Ctrl+V shows a movable preview; click commits one undo operation, Esc cancels. Double-click edits. Plain clipboard text is supported; copying independent drawing primitives also works. |
| Depth or Designation | O [S2V17-sample2@0:42] [S2V17-sample2@1:10]; S [S2V17-sample2@0:30] | First/last parallel-member selection produces consecutive designation groups with `(N) designation`, centered labels and outward filled arrows. Bar spans each run's first/last member. Horizontal members produce vertical bars and rotated labels. |
| Move annotations | S [S2V17-sample2@0:52] [S2V17-sample2@0:58] | Square grips and Ctrl+Shift drag reposition text/bar chains. Reference members stay linked. Group content recomputes after designation edits or re-marking. |
| Drawing colors | O [S2V12-sample2@2:25] [S2V17-sample2@1:10] | Display → Match Sample 2 colors applies a black background, red joists, purple beams, yellow text/dimensions and gray grids. Color values are visual approximations; existing saved colors change only on request. |

## Explicit choices and remaining differences

- Default text height is 12 model inches; allowed range is 1/8–120 inches. Default alignment is Top Left. Four Windows font families are available: Arial, Arial Narrow, Courier New and Times New Roman. The source's complete font list and defaults are unconfirmed.
- New designation bars use Arial, 12-inch height, a 3-inch label gap and arrow length 0.9 times text height, capped at one-third of the span. These are calibrated rebuild values, not recovered formulas. Singletons display `(1) designation` without a zero-length bar or arrows; source singleton handling is unconfirmed.
- A selection spanning multiple designation runs creates one linked chain. Moving its grip moves the entire chain. To move runs separately, create each run separately. Independent grips for every run in one chain remain open.
- The tool's visible name is retained, but numeric-depth-only output is not inferred from a designation string. That mode and its detailed controls remain unconfirmed.
- Legacy piece-mark bars and unstyled notes retain their saved behavior. The bar properties dialog offers explicit conversion. New text and designation styles promote saved projects to schema 15. Transfer profile format remains 2.
- Clipboard format version 1 supports independent text and drawing primitives. Linked framing, dimensions, bars and rich text from external applications are not clipboard-imported. Existing member copy tools remain available.
- Styled text exports as native MTEXT with literal user content escaped before formatting. Bars export as LINE, SOLID and MTEXT. Fonts must be installed on the CAD machine. CAD entity edits do not update the application's source project.
- The CAD library reports only MTEXT insertion points for extents. Sheet fitting therefore uses a conservative text envelope, including rotation and justification, to avoid clipping; it does not infer structural dimensions.
- Source frames are indexed in [the V29 review index](../research/reviews/v29/review-index.json). Exact Windows rendering, input/clipboard behavior, DPI, AutoCAD plotting and complete video equivalence are not claimed verified.

## Test the Windows build

1. Extract the entire `JoistDetailer-Windows-CAD-v29.zip`; run `JoistDetailer.exe` on Windows. Keep its DLLs and folders together. The desktop runtime is included.
2. Open **? → Load text and designation bars study**. This is synthetic demonstration data, not an engineered customer project.
3. Double-click a LOW/HIGH note. Change height, justification, styles or rotation; save, reopen and undo. Use the **A** toolbar icon for a new note, then click its insertion point.
4. Select a note, press Ctrl+C then Ctrl+V. Move the preview, cancel once with Esc, then paste again and click. Test undo/redo and pasting on another plan. Text-box shortcuts retain their usual editing behavior.
5. Select a bar and drag its square grip, or Ctrl+Shift-drag its line/text. Use **Tools → Depth or Designation** to create another bar across parallel members. Change a member designation and verify the quantity groups refresh.
6. Try **Display → Match Sample 2 colors** and **Match video gridlines**. Undo restores the previous settings.
7. Export native DWG or open `Sample-DWG/text-bars/` in AutoCAD. Check horizontal/vertical arrows, MTEXT rotation, styles, multiline literals, layer visibility and plot fitting. Save/reopen the edited drawing.

The Windows review harness includes captures through 110, text-editor/bar dialogs, rotated selection, transient paste and undo checks. These are prepared tests; they have not executed on this Mac.

## Verification

The Release build passes with zero warnings/errors. **553 regression checks passed; 24 DWGs passed independent LibreDWG verification**, including 2 new text/bar drawings and 22 baseline page/template/drafting drawings. Additional independent checks verify the combined workbook, page/xref metadata, 7 native MTEXT entities and 8 filled arrows in each new drawing, font files, multiline literals, insertion points, attachment, rotation, fitting and colors.

Final build, regression, native-reader and package results are recorded under `outputs/v29-verification/` and copied into the Windows package's `Verification` folder. The package manifest lists hashes and explicitly records unrun Windows/AutoCAD acceptance.
