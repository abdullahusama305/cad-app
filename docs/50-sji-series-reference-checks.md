# SJI KCS and DLH reference screening — Phase 1 / V38

The extended catalog adds **40 KCS envelope records and 1,206 DLH span cells covering 78 DLH designations**, alongside the existing 6,158 K/LH cells. Use **Reference data and designation checks → Use bundled SJI 2020 ASD K/KCS/LH/DLH reference data**. Set the actual span convention, uniform service TL/LL in lb/ft, self-weight treatment, and live-deflection denominator before finding candidates. Batch selection supports all four series and ranks passing candidates by approximate weight, nominal depth, then designation.

This is a versioned published-reference calculation, not a reconstruction of an unseen video formula. It closes the supported KCS/DLH designation-screening gap in P1-005/P1-009. A passing result identifies the checks performed; it does not certify a complete structural design.

## Sources and reproducibility

- Numerical source: [SJI 45th Edition, SJI 100-2020, pinned full catalog](https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf), printed pages 80/83 and 152–153/157–158. SHA-256: `c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029`.
- Visual/rule cross-check: [official SJI 2020 load tables](https://steeljoist.org/wp-content/uploads/2021/05/LoadTables_K_LH_DLH-Series_0820.pdf), printed pages 82–83 and 156–158. SHA-256: `a644ba245373a6d4b02c0171006bdf7bcd4051345680767676d1d46eff88e2d1`.
- Deflection: [SJI 45th Edition errata, February 7, 2022](https://steeljoist.org/wp-content/uploads/2022/02/SJI-45th-Edition-Errata-Final_020722.pdf), printed page 12.
- Standard designation/seat scope: [SJI 100-2020 specification](https://steeljoist.org/wp-content/uploads/2021/05/StandardSpecs_K_LH_DLH-Series_0820.pdf), §1.4, Figure 5.2-1 and Tables 5.4-1/2/3. KCS span/depth limits also appear in [SJI, Properly Specifying Steel Joists](https://steeljoist.org/wp-content/uploads/SJI_Properly-Specifying-Steel-Joists_Final_021819.pdf), slide 36.

The app deliberately retains this named 2020 profile. It does not silently change an existing project's design basis to a newer edition.

`tools/extract_sji_extended_reference.py` extracts numerical facts from the hash-pinned PDF. It checks every ASD strength value against its companion LRFD value (1.5 multiplier, allowing integer rounding), verifies identical weight/deflection/inertia data, checks span headings and short-span boundaries, and fails rather than guessing missing metadata. The extraction report is `research/reviews/v38/engineering/sji-extended-extraction.json`. **All 1,206 DLH cells and all 40 KCS records passed; zero conflicts were substituted.** PDF artwork and prose are not bundled.

```sh
python3 tools/extract_sji_extended_reference.py /path/to/SJI-45-Edition-120221-akbmaj.pdf \
  --output-directory src/JoistDetailer.Core/ReferenceData \
  --report research/reviews/v38/engineering/sji-extended-extraction.json
```

## KCS implementation and explicit assumption

The catalog records moment in **kip-in**, shear in **lb**, approximate self-weight in **lb/ft**, gross inertia in **in⁴**, and the published bridging-table metadata. It does not mislabel KCS envelopes as uniform-load table cells.

The implementation evaluates a horizontal simply supported member under the entered uniform load. For full entered table span `L` in inches and checked load `w` in lb/ft:

```text
moment demand, kip-in = w L² / 96000
shear demand, lb       = w L / 24
TL limit, lb/ft        = min(550, M_capacity × 96000/L², V_capacity × 24/L)
live deflection, in   = 1.15 × 5 × (LL/12) × L⁴ / (384 × 29,000,000 × I_gross)
allowed deflection    = L / entered denominator
```

The 1.15 factor accounts approximately for web shear deformation, as described in the SJI errata. **Software assumption:** KCS calculations conservatively use the full entered table span. The four-inch design-length reduction shown in the SJI example is not inferred from drawing supports. This assumption is visible in each result and must be reconsidered if the actual structural span is longer. Screening accepts spans from 10 ft through the smaller of 60 ft and 24 times nominal depth.

Choosing “add joist weight” adds the candidate's tabulated approximate weight to TL once; LL remains the entered live component. Accessories belong in entered TL. Tightening the deflection denominator recomputes the candidate list. Standard KCS seats use the K-series reference group; the KCS bridging metadata does not automatically approve a bridging arrangement.

## DLH implementation

The official table rules support linear interpolation between adjacent published columns, including 3-, 4- and 5-ft increments. Each embedded cell records its next published span; a missing intermediate cell cannot accidentally be bridged by interpolation. No extrapolation above the last span is allowed.

Below the first paired column, the app uses the stated MAX LOAD or SAFE LOAD rule. MAX LOAD is **lb/ft**; SAFE LOAD is **total lb**, divided by actual span in feet. The short-span live value uses the first paired live value multiplied by `((first_span_ft − 0.33)/(actual_span_ft − 0.33))²`, capped at total capacity. Other deflection denominators scale L/360 capacity by `360/denominator`, again capped at total capacity. [Official rules, printed page 156](https://steeljoist.org/wp-content/uploads/2021/05/LoadTables_K_LH_DLH-Series_0820.pdf).

The repeated shading columns on page 158 do not change units: for example, 104DLH18 retains 733 lb/ft through the 100–104 ft column, then uses 76,980 lb from 105 ft; 120DLH20 starts its 99,100-lb rule at 121 ft. Regression tests protect these boundaries. As an explicit software scope limit, DLH short-span screening stops below 10 ft; this is not presented as an SJI-published minimum DLH span.

## Persistence, exports and regression evidence

- `BuiltInReferenceCatalog.Sji2020Asd` remains the original schema-2 K/LH profile. Existing fingerprints and projects are preserved.
- `BuiltInReferenceCatalog.Sji2020ExtendedAsd` has distinct ID `SJI-2020-ASD-K-KCS-LH-DLH` and catalog schema 3. Project schema 24 is selected only when new data is present.
- Optional `KcsRows`, `DlhRules` and `NextPublishedSpan` serialize only when present. Their numeric data participates in catalog fingerprints. Relevant member/catalog edits expire prior selection and acknowledgement stamps.
- `SjiTableEvaluation.Kcs` exposes numeric moment, shear, inertia and deflection results. `ShortSpanCalculated` distinguishes a DLH formula result from an exact cell or interpolation. Existing numeric capacity/source workbook columns remain populated.
- `ExtendedReferenceSpecs` checks exact boundaries, just-over-limit failures, units, full-span assumptions, self-weight, span/depth limits, alternate deflection criteria, every DLH cell, every short-span rule, missing-row gaps, candidate filtering, standard seats, catalog round trips, and selection invalidation/Undo.
- `extended-reference-demo.joist.json`, `.xlsx`, `.dwg` and `extended-reference-checks.json` contain five synthetic members spanning KCS, exact DLH, interpolation, and both short-span branches. They are reproducible test fixtures, not approved building designs.

```sh
python3 tools/check_extended_reference_exports.py --directory /path/to/sample-output \
  --report /path/to/extended-reference-validation.json
```

The checker independently uses feet-based moment/shear expressions and unit-load deflection, verifies workbook numeric/source cells, and checks the native DWG signature. When the global independent DWG reader has generated its JSON, it also verifies five model-space JOISTS lines. Automated output checks do not establish Windows/AutoCAD visual acceptance.

## Boundaries that remain engineering inputs

No published capacities are invented for sloped, pitched or skewed members; concentrated/nonuniform loads; cantilevers/extensions; uplift/lateral effects; joist-girder panel-point design; end connections; manufacturer-specific chord/web/seat construction; or project-specific load combinations. Although KCS is intended for broader load envelopes, this application currently accepts only TL/LL uniform-load input and therefore does not claim that broader design scope. These cases retain their drafting data and explicit unsupported/reference-review status. Final member selection, connection/bridging design, the project’s governing edition, and issued engineering approval remain external decisions, not software features to infer from a video.
