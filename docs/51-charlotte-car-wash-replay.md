# Charlotte car-wash replay and explicit bearing offsets

This is a reproducible **placed customer drawing subset**, covering every one of the 12 car-wash joists on Charlotte sheet JE3.03. It does not claim a complete reconstruction of all 91 joists on the low, high and car-wash roofs. The existing `research/benchmarks/charlotte-observed.json` and `samples/charlotte-observed.joist.json` remain the separate 18-mark / 91-piece BOM transcription.

## Evidence and interpretation

The supplied `CHARLOTTE, NC IFC's.pdf` was rendered and visually inspected on pages 2, 3 and 4. Page 4 is drawing JE3.03. Its SHA256 is `27d2e047b76e1c06d0ee5f5325e20d98470d72c3883f8cf3bab5adc54271fdef`. The retained rendering is `research/reviews/v38/charlotte/source-je3-03.png`. The source BOM is `CHARLOTTE, NC BILL OF MATERIAL.pdf`, page 2, rows J15–J18. End properties and note combinations are reused from the previously checked transcription rather than being independently guessed for this replay.

| Item | Observed source value | Implemented representation |
|---|---|---|
| Joists | 12 × 18KCS2 | Twelve individual placed joists |
| Marks | J15 × 2, J16 × 2, J17 × 2, J18 × 6 | Source design marks applied through the normal identity-checking marking workflow |
| Clear transverse span | 26′-8¾″ | 320.75 inches between inside wall faces |
| Outside transverse width | 28′-0¾″ | 336.75 inches |
| Walls | 8″ each side | Four physical wall centerlines with 8-inch thickness |
| Clear longitudinal length | 46′-8¾″ | 560.75 inches |
| Outside longitudinal length | 48′-0¾″ | 576.75 inches |
| Longitudinal chain | 6″ + 2′-6″ + 2′-6″ + 7 × 5′-1¼″ + 2′-6″ + 2′-6″ + 6″ | Exact joist stations listed below |
| End extensions | 5″ / 5″ in BOM | Overall horizontal length 27′-6¾″, or 330.75 inches |
| Tagged end | Right side of plan | Start on east wall, end on west wall |

The exact stations measured from the south inside face are:

```text
Inches:  6   36   66   127.25 188.5 249.75 311 372.25 433.5 494.75 524.75 554.75
Mark:   J15 J16  J17   J18   J18   J18   J18   J18   J18   J17    J16    J15
```

The source displays a `5/16″:12″` roof-slope note, but its BOM slope cells are blank. The replay preserves that drawing statement as an annotation and leaves numeric rise and computed slope lengths unassigned. The drawing shows H2 bridging and 400 end cross-bridging. It does not dimension the exact row stations or establish the full manufacturer connection values. These have not been invented in this fixture. Roof loading diagrams are evidence, not a complete manufacturer joist design.

The coordinate origin, support direction, title, note placement and drawing scale in the replay are implementation choices. They are not purported source coordinates or title-template matches. Source drawing title/approval stamps are not copied into a software-test issue.

## Bearing-offset behavior

`SupportAttachment.NormalOffset` is an exact signed `Length`, defaulting to zero. Zero retains all legacy placement behavior and is omitted when serializing. Nonzero values promote the project to schema 24. Station still locates a point along the support centerline; normal offset moves the bearing point perpendicular to that directed segment.

```text
                  + offset (left)
                       ↑
support Start ──────────→ End
                       ↓
                  − offset (right)
```

This is a plan-view convention: left/right while looking from the support's start toward its end. The normal is `(-dy/L, dx/L)`. A north-directed wall therefore has positive offsets to its west. Horizontal and vertical arithmetic remains exact at the stored precision. Diagonal displacement uses the existing nearest / away-from-zero 0.000001-inch derived-coordinate policy; the entered offset itself remains exact. A point column has no defined normal and rejects nonzero offsets.

For this fixture the west/east wall centerlines are X = −4 and 324.75 inches. Both point north, from Y = −4 to 564.75. The entered east offset is +4 and the west offset is −4, producing physical bearings at X = 320.75 and 0. Stations along those wall centerlines equal each listed inside-face station plus 4 inches. The south/north wall centerlines are Y = −4 and 564.75. No substitute support has been drawn on an inside face.

Offset input appears in Joist Properties, Joist Placement and repeated joist placement, with the same diagram and sign explanation. A changed normal offset invalidates a prior confirmation of a face-based end condition. It does not silently choose or revise the connection. Moving a support retains the entered offset. Reversing a support's direction changes which physical side is positive; reverse joist ends swaps its complete attachment records. Copying a plan preserves offsets, rotating an assembly preserves their signs, and reflecting an assembly reverses their signs to retain mirrored physical geometry. Changing wall thickness does not silently reassign an entered bearing line.

## Replay and checks

`CustomerReplaySpecs.Fixture()` starts with no placed members or supports, adds the four walls, adds and places each source joist, applies marks, and adds four independently measured dimensions. `CustomerReplaySpecs.Run` covers geometry, save/reopen, legacy/default serialization, invalid stations and column offsets, dialog-buffer retention, face reconfirmation, support edits and re-marking with undo, joist reversal, every orthogonal assembly copy, plan copy, repeated runs, native DWG readback, workbook quantities and package hashes. Normal export is used; there is no unplaced-member or pending-mark bypass.

The generated outputs are in `outputs/dwg-v38/customer-replay/`: editable `.joist.json`, source-style BOM workbook, AutoCAD 2013 and 2018 DWGs, per-file export reports, and a complete package containing that subset's source/BOM/drawing. The independent checker uses Python Decimal and Open XML parsing and optionally a separate LibreDWG reader:

```sh
python3 tools/check_charlotte_replay.py --directory outputs/dwg-v38/customer-replay --reader /private/tmp/libredwg-0.14/programs/dwgread
```

Its result is written to `research/reviews/v38/charlotte/independent-replay-check.json`; the result file, rather than this guide alone, establishes whether an output run passed. LibreDWG is a local test tool and is not distributed with the app.

## Precise remaining acceptance facts

This replay closes the gap between an unplaced BOM-only fixture and an end-to-end placed customer workflow. It does not close all customer acceptance:

- Exact source locations and bearing-face conventions still need to be reconciled for every low-roof edge joist and high-roof substitute joist before claiming an all-91-piece reconstruction. Pages 2/3 were inspected; ambiguities were not filled with invented observed dimensions.
- H2/400 row stations, full manufacturer connection fabrication rules and the interpretation of numeric slope versus the source blank BOM cells need confirmation before this sheet can be treated as a fabrication reproduction.
- The sample PDF does not provide the original editable DWG or XLSX templates. Current files contain native editable geometry and a rebuilt schedule; exact template identity is not established.
- Windows launch, mouse/zoom/DPI and AutoCAD open / AUDIT / edit / save / reopen need an actual target application run. Independent decoding and the app's reader do not assert those results.
- Civil-engineer signoff of design suitability and drawing/BOM accuracy remains distinct from software regression success.

Sample 2 video evidence remains tracked in the existing per-video evidence documents. This fixture derives geometry from the customer PDF and makes no claim that the added signed-offset controls were visible in the videos.
