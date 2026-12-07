# V20 — slope and skew drafting geometry

Implementation record, 2026-10-22. These are explicit implementation assumptions
under the user's instruction to proceed with reasonable assumptions. They are
not a recovered manufacturer algorithm or engineer-approved fabrication rules.
The recorded slope edit/undo and later re-marking remain the behavior evidence:
`[S2V31-sample2@0:22]` `[S2V31-sample2@0:29]` `[S2V31-sample2@2:39]`.

## Implemented

| Workflow | Behavior in this build |
|---|---|
| Joist Properties → Slope and skew | Signed rise between the two reference bearings; optional start/end seat runs and transverse widths; calculated preview. General slope text stays descriptive. |
| Individual placement | Diagonal joists between beam/wall segments; normalized positions or stations along angled supports. Columns remain point supports with unknown bearing-line skew. Parallel member/bearing lines are rejected. |
| Repeated placement | Existing project-coordinate mode remains. Separate support-station mode accepts independent first stations and signed steps at both ends, including unequal steps and angled supports. Steps are along the supports, not perpendicular joist spacing. |
| Bulk edit | A checked geometry change replaces the complete rise/seat-size profile. Blank rise plus blank seat sizes clears it. Unchecked geometry remains unchanged. |
| Marking and changes | Numeric rise, seat sizes and derived bearing skew participate in piece identity. Support/grid changes recompute lengths and skew; changed definitions require re-marking. |
| Reverse / mirror | Reverse swaps seat runs/widths and end details, negates rise and swaps bearing skew. Mirror reverses skew handedness. Plan rotation preserves rise. All remain undoable. |
| DWG and canvas end diagrams | Sloped reference line, projected reference/OAL dimensions, true-length and tip-elevation labels, entered seat-fall/skew-offset values and local bearing-line sketches. Native plan labels show rise and skew. |
| Excel | Conditional **Slope and Skew** sheet stores each member's numeric geometry, inputs and convention separately from the existing horizontal BOM lengths. Blank means unknown. |
| Persistence | Schema 9; reads schemas 1–8. Legacy slope descriptions are never parsed into rise. Old projects with newly recognized skew receive derived metadata and stale marks when applicable. Issued archives remain fixed. Older builds reject schema 9. |

## Geometry convention

- All stored dimensions and model calculations use decimal inches. Diagonal plan
  distances, sloped lengths, station coordinate deltas, elevations and offsets
  round to **0.000001 inch**, nearest with midpoint away from zero. Existing
  axis-aligned dimensions keep their exact stored values. Skew and reported
  inches-per-foot ratios use 12 decimal places. Display fraction rounding never
  replaces those values. This precision is a software convention, not shop approval.
- `ReferenceLength` is the horizontal plan distance between attachment points.
  `Rise` is end elevation minus start elevation at those bearings. A positive
  value rises toward the end; zero confirms level; blank remains unknown.
- `sloped reference = sqrt(reference² + rise²)`.
  `plan OAL = reference + start extension + end extension`.
  `sloped OAL = plan OAL × sqrt(1 + (rise/reference)²)`.
  The top extensions follow that same straight line. These are reference-line
  lengths, not chord cuts, panel lengths, cambers or fabricated joist lengths.
- Start tip elevation relative to the start bearing is
  `−start extension × rise/reference`; end tip elevation is
  `rise + end extension × rise/reference`.
- Seat fall is `entered horizontal seat run × rise/reference`, measured in the
  member's start-to-end direction. It is **not required bearing-seat depth**.
- For plan member vector `u` and bearing-segment vector `v`, end-skew ratio is
  `dot(u,v)/cross(u,v)`. It describes axial offset per inch along the member's
  left normal when looking start-to-end. Reversing the support's endpoints does
  not change it. `skew offset = entered transverse width × skew ratio`.
  Angles shown beside ratios are approximate display values.
- Station endpoints remain exact at 0/full length. Intermediate diagonal station
  deltas are rounded before adding the support origin. Fractions/coordinates are
  not silently replaced by a fabricated dimension.

## Engineering boundary

SJI distinguishes sloped seats from standard flat seats and calls for additional
high-end seat depth at the specified slope threshold. Its bearing-seat guidance
also identifies manufacturer coordination for skew conditions. See the official
[SJI 100-2020 specification, §5.4.3](https://steeljoist.org/wp-content/uploads/2021/05/StandardSpecs_K_LH_DLH-Series_0820.pdf)
and [SJI bearing-seat-depth guidance](https://steeljoist.org/faqs/topic/bearing-seat-depth/).
V20 therefore excludes numeric nonzero slope and derived nonzero skew from
horizontal load-table passes and automatic standard flat-seat assignment. Existing
manual depths remain recorded values. The app does not use geometric seat fall
as a substitute for those requirements.

Manufacturer seat design, skewed connections/clearances, eccentric reactions,
chord/web fabrication, slope-specific structural selection and engineer acceptance
remain open. Existing linked bridging still requires parallel horizontal/vertical
joists; moving those members into unsupported geometry fails transactionally.
Selected-member translation and beam-to-joist conversion still require axis-aligned
bearing supports; complete skew assemblies support quarter-turns and mirrors.
There is no arbitrary-angle assembly rotation in this build.

## Windows test exercise

1. Extract `dist/JoistDetailer-Windows-CAD-v20.zip` completely. Run
   `windows-cad-preview-v20/JoistDetailer.exe` on x64 Windows.
2. Choose **? → Load V20 slope and skew demo**: eight synthetic members, four with
   a 20-inch rise and four with a −36-inch rise. Two linked end diagrams are placed
   beside the plan. The second group has an unknown start seat run.
3. Open a joist's properties. In **Slope and skew**, preview its lengths/offsets;
   change rise, save, re-mark and undo. Confirm the ordinary BOM still uses plan OAL.
4. Select several members and use Ctrl+E. Check **Replace rise / seat geometry**,
   supply rise and optional sizes, apply, then verify one Undo restores the batch.
5. Use repeated joist placement with **Separate support stations / skew run**.
   Select B1/B2; use first stations `10"` / `20"`, steps `100"` / `110"`, count 3.
   Try a final station beyond the beam: no partial run should be created.
6. Reverse one joist and mirror a complete assembly; confirm signed rise and skew
   and re-marking requirements. Move a bearing and confirm derived updates.
7. Export DWG and Excel. Compare **Slope and Skew**, **Member Details**, projected
   BOM lengths and the end diagrams. In AutoCAD run AUDIT, then edit/save/reopen.
8. Run `Review-Windows-UI.cmd` for the existing suite plus V20 stages 73–76.
   This harness has not been run on the macOS build host.

## Verification

360 regression checks pass, including 28 new geometry/workspace/export checks.
Release C#/XAML builds with zero warnings/errors. Independent LibreDWG reads
14 main samples, two complete-package sheets and 128 metadata-boundary drawings.
Nine XLSX examples reconcile. A separate 60-digit Decimal calculation checks all
eight slope/skew members and both native end diagrams; two decoded-DWG renders
were visually inspected. The renders are not WPF screenshots or AutoCAD captures.
Windows launch/input/DPI, AutoCAD qualification, and final engineer review remain pending.
