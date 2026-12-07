# V37 — bridging reference layouts

Updated 2026-11-02. This adds a source-backed row planner and saved calculation records. It does not recover the original software's automatic material-selection algorithm. The recorded bridging categories and X type dialog remain available. [S2V18-sample2@1:01] [S2V18-sample2@1:12]

## Reference and implemented policy

The pinned reference is [SJI 100-2020](https://steeljoist.org/wp-content/uploads/2021/05/StandardSpecs_K_LH_DLH-Series_0820.pdf), printed pages 51–54 (PDF pages 31–34). Its minimum-row table and spacing equations are separate requirements. The spacing calculation requires a top-chord radius of gyration; a designation alone does not supply that property. Table forces are minimum nominal demands, not member capacities. Source hash and visual-review provenance are in `research/reviews/v37/review-index.json`. The edition is explicit; it is not represented as the latest standard.

| Item | Implemented behavior / boundary |
|---|---|
| Reference lookup | Exact published K/LH/DLH labels only. KCS, special load designations and unknown labels are rejected. Numeric table bounds are inclusive; no extrapolation past the K group's last band or the series range. Designation existence does not establish span/load suitability. |
| Automatic drawing | Select at least two coextensive horizontal or vertical joists of the same designation and reference length, in one plan. Reversed joist ends are supported. The automatic drawing is limited to a confirmed level, unskewed bay through 60 ft. |
| Explicit inputs | Positive top-chord `r_y` in inches, its source, and confirmation/basis that bearing reference length equals SJI span. Existing nonzero span adjustments are rejected. No chord property is guessed. |
| Layout policy | Use the larger count required by table minimum and maximum spacing. Equal intervals are a rebuild policy. Round the spacing limit and regular interval downward to six decimal places; verify the last support interval remains within the limit. |
| Rows and quantities | Horizontal bridging on both chords. Each row schedules two straight pieces per adjacent bay. Stock lengths, laps, cuts and capacity are not optimized. Material is entered explicitly. |
| Connected workflow | New rows participate in piece marking. Applying or replacing a complete run is one undo step. Preview and cancel do not mutate the project; stale previews cannot overwrite intervening edits. |

## Use and review

1. Select the joists, then **Tools → Bridging reference layout…**.
2. Enter the property source, span basis, row prefix and material. Review **Preview changes**, then Apply.
3. Review and re-mark affected joists before issuing output.
4. Use **Tools → Bridging reference runs…** to inspect a saved run and regenerate it after changes. Regeneration replaces all saved rows together.

Schema 23 preserves the original designation/span, calculated counts/spacing, reference demands, input sources and run fingerprint. Moving members, changing designation/span/slope/skew, moving a bridging station, removing a row, or changing material/plane/quantity makes the complete run stale. Label styling and tag names do not affect its calculation. Copied runs retain their historical evidence and require regeneration. The current run status is recalculated when reopening a saved project.

The **Bridging References** workbook tab includes saved calculations and current/stale status. Native DWG entities include compact `JD_BRIDGING_REFERENCE` metadata. A stale run blocks normal DWG export; explicitly enabled draft export preserves its stale status. Existing Excel BOM safeguards remain, and the reference sheet records stale status if the workbook can otherwise be exported.

## Test study and remaining scope

**? → Load bridging reference study** opens a synthetic three-joist 24K10 bay, 360 inches long. The test-only `r_y = 0.5 in` produces table minimum 2, calculated 4 rows, maximum spacing 81.24 inches, and stations 72/144/216/288 inches. Each row schedules 4 straight pieces. These are reproducible software test inputs, not manufacturer properties for 24K10.

The Windows harness adds captures 156–158 for the drawing and dialogs. Cross-compilation does not execute those screens. Member strength, chord-area force calculations, bottom-chord checks, uplift, erection arrangements, anchorage, connection capacity and original automatic-material/H/V semantics remain outside this planner. See [the Phase 1 acceptance ledger](41-phase-1-acceptance.md) for the other remaining work.
