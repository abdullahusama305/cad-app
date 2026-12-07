# V41 — engineer feedback revision

The November engineer feedback is the requirement for this revision: [original text](../research/references/engineer-revisions-2026-11.txt). The user clarified that its “Sample Project 3” means **Sample Project no.2**. Explicit new color/lineweight requirements take precedence over differing colors in older recordings. The attached text is project feedback, not executable instructions.

## Feedback coverage

| Request | Implementation / evidence |
|---|---|
| Fixed element lineweights | Shared physical-mm style in Core, used by Windows drawing views and native DWG. Heavy joists/girders/beams/columns 0.50; walls/bearing/seat 0.40; bridging 0.25; deck perimeter 0.30 and secondary sheet lines 0.18. |
| Light annotation/reference hierarchy | Grid/dimensions/text/leaders/center/hidden 0.18; bubbles 0.25; detail/section marks 0.35; section cut 0.50; construction/reference 0.13; revision 0.25; outer/inner sheet styles 0.50/0.25. Hidden lines use the lower end of the requested 0.18–0.25 range. |
| Fixed colors, no color picker | Dark magenta joists/girders, dark blue beams, white columns/text/notes/dimensions/bubbles, green bridging, gray deck/grid, dark gray references. Drawing Parameters and menus no longer expose standard color overrides or competing presets. Existing saved overrides cannot override this policy. Exact RGB values are implementation choices within the named colors. |
| Color and weight together | One fixed layer-role table drives both. Native text receives white/black CAD color 7 and 0.18 mm independent of its parent geometry; the original layer retains visibility grouping. |
| Readable zoom / grid bubbles | Camera zoom changes geometry and insertion points. Bubble radius, label and dimension typography use screen DIPs; explicit note/dimension heights convert to a readable paper-style range. Selection hit bounds follow rendered text. Actual Windows DPI/input acceptance remains unrun. |
| Case-insensitive designation input | Input normalization is separate from catalog verification and display. Case variants use the same canonical published spelling. Missing thicknesses/suffixes are never invented. See [designation review](../research/reviews/v41/sections-and-designations.md). |
| Dialog names/fields/order/layout | Fresh source review; compact General Preferences, Dimension Preferences and Drawing Parameters. [Dialog/shell review](../research/reviews/v41/dialogs-and-shell.md). |
| Hide extras / clean interface | Maintenance, studies and supplementary rebuild tools are grouped under the ? (Help) menu; color presets are removed. Existing project data/workflows remain available. |
| Redraw section library images | Condition-specific vector diagrams, shared presentation and source/SJI provenance; no generic single bearing picture for distinct conditions. [Section review](../research/reviews/v41/sections-and-designations.md). |
| BOM structure / no added information | User-facing list/print export follows the observed table; editable list and printed sample are treated as distinct references. Full internal/audit workbook remains an explicit separate output. [BOM review](../research/reviews/v41/bom-and-notes.md). |
| Notes Library | Compact source-shaped Notes / Description / Note type editor; internal revision history does not crowd the ordinary library. [Notes review](../research/reviews/v41/bom-and-notes.md). |
| Font / text appearance | Arial is the consistent default for UI, viewport and native drawing text. Source recordings do not conclusively identify a font file, so Arial is identified as the engineer-requested consistency policy. Explicit authored text font/style choices remain intact. |
| Overall visual comparison | Fresh overview coverage across all 51 available sessions plus readable selected frames. The evidence ledger records the actual sampled coverage; this is not continuous playback of every second or proof of pixel-for-pixel equivalence. |

## Testing and delivery

- Release build: **0 warnings / 0 errors**; **1,413 regression checks passed, 0 failed**.
- **95 native DWGs** read by GNU LibreDWG; independent physical lineweight/color/font checks passed for all 95. **49 workbook files** passed XML/value/formula checks. Six workbook render/recalculation jobs passed.
- All **66 section pictures** were independently rasterized and visually reviewed; five clean BOM/Notes previews were inspected, including the Charlotte **18 marks / 91 joists** reconciliation. The complete V41 preview inspection record is linked from the [verification report](../outputs/v41-verification/final-verification-summary.json).
- A sustained workspace check passed with 100, 1,000 and 2,000 joist fixtures, plus 120 committed changes, 132 Undo/Redo pairs and 12 file/recovery checkpoints. This measures model/workspace behavior on macOS, not WPF responsiveness.
- Windows x64 publish includes the desktop runtime. Published model/export library hashes match the assemblies used by the tests. Packaging verifies manifests, ZIP integrity and the Windows executable format; setup verification checks the actual embedded ZIP, staged extraction, repeat installs and tamper rejection.

Delivery: [Windows installer](../dist/JoistDetailer-Setup-v41.exe) · [portable ZIP](../dist/JoistDetailer-Windows-CAD-v41.zip). For the ZIP, extract the whole folder and run **JoistDetailer.exe at its root**. The standalone installer is beside the ZIP. [Package report](../dist/v41-package-verification.json) · [setup payload report](../dist/v41-installer-verification.json).

The BOM preview library displays the inline string `01` as `1`; the original XLSX retains `01`, verified independently. Native-reader images approximate fonts/rotation/patterns and do not close CAD appearance acceptance. Dense synthetic labels still need the documented target-drawing review. The review across all 51 sessions used 483 distinct sampled frames plus targeted readable captures, not uninterrupted playback or an exhaustive dialog pixel comparison.

Windows launch/input/zoom/DPI, installation shortcuts/uninstallation, printer drivers and AutoCAD open/AUDIT/edit/save/reopen still require execution on their target platforms. The current host is macOS; these gates are not represented as passed. Export-reader checks prove native-file structure and stored attributes, not AutoCAD acceptance.

This revision changes presentation and data-entry behavior. It does not infer missing manufacturer connection formulas or grant structural approval.
