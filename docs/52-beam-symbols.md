# V38 — Beam orientation cues and stud symbol choices

Implementation record, 2026-11-02. The recording shows U-section Near/Far/Top/Bottom options, an HSS inversion checkbox and a stud Symbol dropdown [S2V11-sample2@3:49]. **The dropdown is not opened; its glyph catalog and the effect of each channel orientation are not demonstrated.** The following are explicitly labelled drafting policies, not recovered structural rules.

The original frame is retained at [S2V11-0349.png](../research/reviews/v35/frames/S2V11-0349.png); its provenance is recorded in the V35 review. The compact Beam dialog retains its General, Orientation, Shear stud(s), Attaches/Positions and Drawn Length groups [S2V11-sample2@3:49]. This increment replaces the prior symbol text field with a dropdown and retains the text as a separate tag.

## Implemented drafting choices

| Choice | Behavior | Compatibility |
|---|---|---|
| Legacy stud glyph | Circle and global-axis cross. | Existing viewport size of 2.5 pixels and export radius of 0.025 paper inch are retained. The historic screen/paper sizing distinction remains intentional. |
| Circle | One editable circle at each calculated visible stud station. | New explicit choice; default model radius 2.4 inches. |
| Cross | Two perpendicular lines at each station, following the beam's local axes. | New explicit choice. |
| CircleCross | Circle plus the two local-axis lines. | New explicit choice. |
| Tick | One line perpendicular to the beam. | New explicit choice. |
| None | Hide the glyph without removing its calculated quantity or station. | New explicit choice. |
| U Near / Far | Three-line U cue at the visible beam midpoint, opening right/left of the start-to-end direction respectively. | Only verified C/MC channels; the reference line and display width do not shift. |
| U Top / Bottom | U cue opening toward the end/start of the beam respectively. | Existing published-depth display-width behavior remains in place. |

The U is a fixed six-inch half-size **schematic direction cue**, not a physical section projection, web offset or hidden-line model. This interpretation is an implementation policy because the controls are only visible, not exercised [S2V11-sample2@3:49]. Unspecified orientation, unknown sections and non-channel sections draw no U cue. Rotations preserve local direction; mirrors exchange Near/Far so the geometry mirrors correctly. Top/Bottom remain relative to the transformed start/end direction. Direct endpoint edits define a new beam direction; no separate beam-end reversal command exists.

New stud glyphs use an optional model radius of 1/8 through 120 inches, with 2.4 inches when blank. Circle/cross/tick geometry is shared by the viewport and native DWG exporter. Legacy remains the default and omits new properties from serialization. Text tags remain independent from glyph choice, so existing tags such as S1 retain their text.

## Use and review

1. Open Beam Properties and choose the U orientation for a verified channel. Inspect the live schematic and direction description.
2. Choose a stud Symbol. The dropdown names and added shapes are rebuild choices; the unopened source catalog is not claimed copied.
3. Use Calculate to establish fixed-spacing positions. Manual quantity/spacing stays recorded data and does not create invented stud positions. Select None to hide glyphs while retaining scheduled quantities.
4. Change the tag or radius, accept, undo and save/reopen. Drawn Length still clips only visible symbols; stud count and full beam references remain unchanged.
5. Export DWG/XLSX and inspect Beam Details glyph/radius fields. The DWG uses editable circles/lines with beam identity metadata. The existing project detail metadata preserves the selected glyph and radius.

## Regression and independent sample checks

`BeamSymbolSpecs` checks each glyph, exact sizes, angled ticks, all four U arrangements through all five orthogonal transforms, assembly mirror integration, published width/reference preservation, unknown and non-channel behavior, manual quantity, atomic validation, preview/undo/save/reopen and both DWG versions. Its synthetic sample contains six channel beams, one per glyph, with 18 calculated stud stations. Expected output is **nine circles and 51 lines on BEAMS**, including twelve U cue lines. None contributes quantity and schedule positions without drawn stud geometry.

`tools/check_beam_symbol_samples.py` independently inspects LibreDWG output and workbook XML. Test execution and package verification are reported by the release record; Windows interaction/DPI and AutoCAD acceptance require their actual platforms and are not established by these automated checks.

The exact original stud catalog, physical channel orientation projection and manufacturer connection details remain unverified. The chosen drawings do not determine stud capacity, shear transfer, weld dimensions or fabrication suitability.
