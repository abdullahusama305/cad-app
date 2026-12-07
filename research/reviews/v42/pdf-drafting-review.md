# V42 sample PDF drafting review

Reviewed 2026-11-11 using the PDF skill. This is a comparison with supplied project drawings, not a claim of compliance with every structural drafting standard or approval of the drawings' engineering content.

## Documents and inspection

| Supplied source | Pages | Review |
|---|---:|---|
| `/Users/abdullahusama/Downloads/543 MCU (Washington).pdf` | 12 | All sheets rendered at 1800 px and inspected in two contact sheets. Page 2, second-floor joist framing, rendered again at 5400 px; upper plan, grids, dimensions, marks, bridging and callouts inspected at readable crop size. |
| `/Users/abdullahusama/Downloads/759-Joist & Deck (WISCONSIN DELLS,WI).pdf` | 6 | All sheets rendered and contact-reviewed. Page 2, roof joist framing, rendered again at 5400 px and its dense framing/callout/bridging area inspected. |
| `/Users/abdullahusama/Downloads/CHARLOTTE, NC IFC's.pdf` | 5 | All sheets rendered and contact-reviewed. Page 3 / JE3.02, high-roof joist framing, rendered again at 5400 px and its grid, dimension, mark and bridging region inspected. |

`pdf-drafting/source-summary.json` pins source hashes, page counts, object/font summaries and page sizes. `font-examples.json` records actual text/font pairs: ordinary dimensions use ArialMT; H2 and piece marks including J11/TJ14 use Arial-BoldMT. Four contact sheets and three readable plan crops remain beside the summaries. The raster inspection is primary evidence for hierarchy; PDF object summaries corroborate fonts. Raw PDF stroke-width tokens are **not** adopted as universal physical pen widths because transforms, hairlines and imported details can differ.

Poppler initially lacked a writable font cache. The Washington/Wisconsin renders were repeated using a local font configuration and cache; the final detail renders are clean. Washington's complete render log reports unknown marked-content layer tags on some pages. Visible geometry was inspected, but that warning prevents claiming fidelity of every original optional-content layer. No source PDF was changed.

## Observed drafting conventions and current application response

| Convention visible in supplied sheets | Current response / implementation evidence |
|---|---|
| Predominantly black plotted geometry on white paper, distinct from the source videos' colored black working canvas. | Monochrome plotting is already a project setting and native export option. Working colors remain per the prior engineer feedback. ACI 7 remains readable on a CAD background; no conversion of geometry or engineering quantities occurs. |
| Framing and section cuts read more strongly than construction/grid/dimension geometry; extension lines and ticks stay thin. | `FixedDrawingStyle` separates .50 mm framing/section cut, .40 mm walls/bearing, .25 mm bridging, .18 mm grid/dimension/text and .13 mm reference/construction. These are the rebuild's explicit presentation settings, not pen-table values recovered from the PDFs. |
| Axes use thin broken long/short lines and circular bubbles; jogged bubbles and closely spaced fractional axes remain individually identified. | Shared `CadLinePatterns.VideoGrid`, existing bubbles/jogs and dimension tools implement this convention. The exact pattern lengths remain a documented visual calibration, not an extracted proprietary CTB. |
| Arial family; regular dimensions and section designations; stronger erection marks, quantity-mark bars and H2/H3 bridging labels. | This review identified a concrete gap and triggered the V42 targeted emphasis changes described below. |
| Architectural feet/inches/fractions, slash dimension ticks, dimension strings outside the framing and local EOJ/end dimensions adjacent to their conditions. | Native architectural dimension styles and existing linked/member/axis/personalized dimension tools remain. Label offsets and alignment are user-controlled. No automatic claim that every arbitrary layout will be collision-free. |
| Filled arrows on grouped designation/mark spans; ordinary thin dimension ticks remain different. | Existing group-bar triangles and native dimension ticks remain distinct; bold text is not implemented by thickening every dimension or arrow layer. |
| Beam/column sections, diagonal HSS labels, clear member marks, X/horizontal bridging with separate labels, and section callout circles/arrows. | Existing source-based geometry and labels remain; typography change preserves geometry, link IDs and layer hierarchy. |
| Cover sheets, indexed detail sheets, plan titles, legends, revision/status blocks, north symbols and perimeter borders. | Existing drawing pages, template transfer and drafting/annotation tools can compose these. Project-specific title blocks, approved notes, detail arrangements and north orientation are entered/transferred content. The app does not invent contractor instructions or engineering approval text. |
| Wisconsin includes approval questions and review status; Charlotte contains field-use sheets; Washington has varied floor/deck and connection details. | These statuses are source project content. They are not silently applied to every new project or treated as proof that a newly generated drawing is approved. |

## Targeted typography correction

- Shared `DrawingLabelEmphasis.MemberPrefix` identifies only the displayed joist/girder mark prefix. Viewport formatted text and native MTEXT use that exact range; section designation, dimensions and explanatory suffixes remain regular. A mark-only native label remains editable TEXT using Arial Bold.
- Shared generated bridging label styles now use Arial Bold, including explicitly imposed top/bottom marks. Their line geometry, patterns, attachments and quantities do not change.
- Newly created piece-mark bars default to bold. Designation/depth bars remain regular. An explicit user `DrawingTextStyle`, including `Bold=false`, remains authoritative.
- Legacy unstyled mixed group labels carry nonpersistent `DraftLabel.BoldRanges` around quantity plus piece mark. Parenthesized designations remain regular; explicit styles do not receive additional automatic ranges.
- Native text retains the existing explicit .18 mm text lineweight and ACI 7. Font emphasis is separate from lineweight. No geometry, member identity, capacity, piece-mark assignment or BOM calculation changed.

`PdfLabelEmphasisSpecs` covers prefix boundaries, default versus explicit styling, legacy group ranges, bridging, native TEXT/MTEXT font/range preservation in both DWG versions, regular dimension fonts, and hidden joist geometry/labels with retained model quantities. The coordinated regression completed with 1,470 passed and zero failed. `tools/check_pdf_label_emphasis.py` independently read all 95 release DWGs through the LibreDWG JSON, confirming 225 mixed member labels, 36 mark-only labels and 32 generated bridging labels with the intended typography. These release fixtures use modern group bars; legacy mixed group ranges were covered by both-version native regression rather than a separate released fixture. The hash-pinned result is `outputs/v42-verification/pdf-label-emphasis-check.json`. Existing DWG tests that previously required every member label to be TEXT now compare the same visible text across editable TEXT or MTEXT.

## Limits of this review

All 23 sheets received a layout overview, not a complete manual recheck of every detail, note, connection or load diagram. Three representative framing sheets received readable close inspection. This does not establish weld/bolt design rules, manufacturer connection capacities, site-specific uplift/drift calculations or universal lineweight values. Those remain separate from presentation matching.

The implementation is source-informed, not a pixel-identical reproduction of the PDFs or source application. A Windows WPF/DPI run and AutoCAD plot/regen acceptance are external application checks; core/native read-back tests and rendered source PDFs do not substitute for them.
