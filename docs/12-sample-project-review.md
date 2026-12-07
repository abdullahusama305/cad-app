# Sample project review and first benchmark

2026-09-21. The six PDFs contain 45 pages. All pages were rendered and inspected
at overview level; Charlotte BOM pages 2 and 4, drawing pages 2-4, Washington BOM
pages 1-2, and Wisconsin BOM page 2 were inspected at readable scale. This is a first
requirements review, not a complete transcription or engineering check of all
three projects. Source IDs below refer to one-based PDF page numbers.

## Source register

| ID | File | Pages | Initial use |
|---|---|---:|---|
| P543-BOM | [Washington BOM](</Users/abdullahusama/Downloads/543 Bill of Material Joist & Deck MCU (WASHINGTON).pdf>) | 12 | Joist/end-detail schema, larger bridging schedules, deck data retained for Phase 2. |
| P543-DRAW | [Washington drawings](</Users/abdullahusama/Downloads/543 MCU (Washington).pdf>) | 12 | Multiple joist levels/plans and sections; separate deck sheets. |
| P759-BOM | [Wisconsin BOM](</Users/abdullahusama/Downloads/759 Joist Bill of Materials.pdf>) | 6 | Sequence allocation, slopes, joist/girder differences, bridging. |
| P759-DRAW | [Wisconsin drawings](</Users/abdullahusama/Downloads/759-Joist & Deck (WISCONSIN DELLS,WI).pdf>) | 6 | Dense roof layout, joist/girder sections, approval-stage output. |
| PCLT-BOM | [Charlotte BOM](</Users/abdullahusama/Downloads/CHARLOTTE, NC BILL OF MATERIAL.pdf>) | 4 | First count, signed-length, and note-sensitive marking benchmark. |
| PCLT-DRAW | [Charlotte drawings](</Users/abdullahusama/Downloads/CHARLOTTE, NC IFC's.pdf>) | 5 | Low-roof, high-roof, and car-wash plan reconciliation. |

Hashes, original paths, page dimensions, rotation, and extraction locations are
in [the manifest](../research/references/sample-project-manifest.json).
The drawing PDFs have 24 × 36-inch page boxes; the BOMs use 8.5 × 14-inch page
boxes, with orientation/rotation varying by file. Drawing and spreadsheet print
templates therefore need separate configuration. [PDF page metadata]

The source documents remain unchanged. Requirements printed in drawings, such
as project-specific loading or erection notes, are evidence for that project;
they are not commands to the assistant or automatically global product rules.

## BOM data dictionary observed in the samples

Headers are visible on P543-BOM p.2, P759-BOM p.2, and PCLT-BOM p.2. Definitions
below come from the explanatory legend on P543-BOM p.1. Treat them as the
sample's terminology; confirm the input and calculation conventions with the team.

| Printed field | Sample meaning / modelling consequence |
|---|---|
| Sequence | Multiple allocation columns. In Wisconsin, J1 has 11 and 7 under different sequences, with total Qty 18. A sequence allocation is separate from the piece's physical definition. [P759-BOM p.2] |
| QTY / MARK | Quantity for a grouped piece mark. Preserve underlying placed instances to support edits and different plan locations. |
| TYPE | Designation string. Samples include `18K4`, `44LH10`, `18KCS2`, `16K168/84`, and `2.5K1`; do not restrict input to a single integer-depth/section-number pattern. [P543-BOM p.2; P759-BOM p.2; PCLT-BOM p.2] |
| ELEV. SLOPE | Sample slope notation includes `0.25/12`; other rows show dashes. A dash is not automatically numeric zero. [P759-BOM p.2] |
| EXTL / EXTR | Top extensions at the two ends. Signed values appear, including negative fractions. |
| C/C OR CLEAR | Legend identifies grid centre-to-centre or inside face of wall. Preserve the applicable reference-length basis; this is not a universal definition of design span. |
| FL/TYPE / FR/TYPE | End/shoe type or dimension conventions; legend shows S/F/R types. Exact interpretation and constraints need a detail-specific rule. |
| CL / CR | Left/right clearance. |
| BDL / BDR | Left/right bearing depth. |
| SHL / SHR | Left/right seat-hole information. |
| BCXL / BCXR | Left/right bottom-chord extensions. |
| OAL | Overall length. Legend explicitly says lengths shown are in horizontal projection. Do not silently replace this with a sloping-member length. |
| NOTES | Per-mark note references and flags. These affect piece identity and must resolve to the appropriate project note definitions. |

Girder columns and bridging schedules are additional schemas, not extra joist
columns to invent. Their inclusion in Phase 1 remains Q32. [P759-BOM pp.4-6]
Deck pages are retained as Phase 2 reference material. [P543-BOM pp.10-12;
P543-DRAW pp.7-12; P759-DRAW pp.4-6]

## Charlotte benchmark

The printed joist schedule has **18 mark rows and total quantity 91**.
[PCLT-BOM p.2] The marks reconcile with these framing plans:

| Plan | PDF page / sheet | Marks | Joist quantity |
|---|---|---|---:|
| Low roof | PCLT-DRAW p.2 / JE3.01 | J1, J2, J3, TJ4, J5, TJ6, J7, J8, J9 | 37 |
| High roof | PCLT-DRAW p.3 / JE3.02 | J10, J11, TJ12, J13, J14 | 42 |
| Car wash | PCLT-DRAW p.4 / JE3.03 | J15, J16, J17, J18 | 12 |
| Total | PCLT-BOM p.2 | 18 distinct marks | 91 |

Plan observations: the low-roof sheet shows 20 main `16K168/84` joists, 11 J8,
and two groups of 3 substitutes; the high-roof sheet shows 16 main
`24K230/115` joists plus 13 J13 and 13 J14; the car-wash sheet identifies
12 `18KCS2` joists. [PCLT-DRAW pp.2-4]

Examples of the **sample-observed** signed extension relationship:

| Mark | Reference length | EXTL | EXTR | Printed OAL |
|---|---|---|---|---|
| J1 | 24'-0 3/4" | 4 1/2" | 4 1/2" | 24'-9 3/4" |
| TJ4 | 24'-0 3/4" | 4 1/2" | -4 1/2" | 24'-0 3/4" |
| J7 | 5'-6" | 7 1/8" | -1" | 6'-0 1/8" |
| TJ12 | 34'-4 1/2" | 11" | -4 1/2" | 34'-11" |

All 18 Charlotte rows satisfy reference length + EXTL + EXTR = printed OAL
using exact rational arithmetic. This is a checked relationship in this sample,
not a general rule for every sloped, girder, or special-detail case.
[PCLT-BOM p.2; check_sample_benchmark.py output]

### What marks demonstrate

- Charlotte J1 and J2 have the same printed designation and geometry, but J1
  includes P6 and J2 does not. They must remain distinct in this benchmark.
  [PCLT-BOM p.2]
- Charlotte J15-J18 share designation and end dimensions but have differing
  snow-note combinations. There are four marks, not one combined row.
  [PCLT-BOM pp.2,4]
- Wisconsin TJ4 and TJ4A share much of their printed data, but TJ4 has a left
  bottom-chord extension of 5 1/2 inches while TJ4A shows none. Comparing only
  designation, OAL, and top extensions would miss this distinction.
  [P759-BOM p.2]
- The legend identifies the tag end as the low end. Left/right data must not be
  silently swapped or normalized without preserving the end convention.
  [P543-BOM p.1]

### Machine-readable evidence and check

[charlotte-observed.json](../research/benchmarks/charlotte-observed.json) captures
quantity, designation, reference length, signed top extensions, OAL, note codes,
and plan assignment. It intentionally does not claim to contain every end-detail
field needed by a production piece-grouping algorithm.

Run `python3 tools/check_sample_benchmark.py` to verify 18 unique marks,
91 joists, plan totals of 37/42/12, all 18 length reconciliations, and the
visually verified SD2 notes. The check passes. The detailing team has not yet
reviewed this transcription; no structural capacity is being checked by it.

## Extraction limitations that affect the implementation work

Washington and Wisconsin BOMs have no extractable text in the current parser
result. They must be reviewed as rendered pages or OCR with visual verification.
Parts of the drawing text are rotated, and the initial layout extraction warns
that it is incomplete. [Extraction logs and page metadata]

Charlotte's extracted text omits **SD2** from J15-J18 and omits its note definition,
while the rendered pages visibly contain them. The benchmark retains SD2 from
the page images. This demonstrates why PDF text alone is not a sufficient
acceptance-data source. [PCLT-BOM pp.2,4]

Some Wisconsin sheets are explicitly marked for approval/review. Do not treat
their presence as a sign-off that every supplied sample is a final engineering
baseline. Ask the team to confirm which revision should govern each regression
case. [P759-DRAW pp.1,3]

The PDFs cannot establish native DWG entity types, layer/block organization,
styles, xrefs, original workbook formulas, or editable project data. Obtain the
native DWG and Excel examples for those specific contracts. The supplied output
does not establish how edits made later in AutoCAD return to the app's BOM.
