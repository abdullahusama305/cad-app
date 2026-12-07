# V42 workflow and performance response

## Evidence and interpretation

The request in `/Users/abdullahusama/.codex/attachments/23f46a64-2a99-4e68-8592-76ebfc027745/Pasted text.txt` explicitly asks for stable copy/move associations, multi-member operations, duplicate prevention/review, and a mixed drawing with 300–500+ joists. These are current user requirements, not newly claimed observations of the original application. Existing recorded multi-copy/group operations remain covered by their earlier feature records. This audit does not claim to have watched every video again.

## Changes

| Area | Implemented change | Limits / verification |
|---|---|---|
| Repeated UI projections | Workspace BOM and engineering status cache the current immutable snapshot. Any edit, Undo, Redo or saved-history snapshot invalidates the cache by reference identity. | No stale cross-project/global cache and no unbounded history retention. Regression checks retained values after edit/Undo/Redo. |
| Copy/move collisions | One indexed exact geometry pass replaces repeated full support lookup and joist resolution for each changed object. Existing prevention in assembly, clipboard and model transforms uses it. | Same-plan, same-type, exact endpoints; arcs also compare center, radius and midpoint. No near-overlap tolerance or structural-equivalence inference. |
| Primitive snap visibility | Each primitive uses its assigned drawing layer when offering snap points. A visible BEAMS primitive remains snappable with OTHER hidden; a hidden BEAMS primitive offers no snaps. | Regression covers both directions, both hidden and another plan. |
| Selection filtering | Support-to-reference-system relationships are indexed once per query, instead of scanning every support for every joist. | Query filters and visible-level behavior retained. |
| Batch updates | No-op detection compares the changed model arrays and notes by value instead of serializing the entire project twice. | Invalid batches still validate before any commit. No-op assignment retains the original snapshot and Undo history. |
| Duplicate review | Reports coincident joists, beams, girders, walls, columns and grid axes per plan. Equal fabrication marks at distinct positions are not reported as geometry duplicates. | Shared/named grid axes are review-only: automatic consolidation does not renumber grid references. Reversed support geometry is detected but is not automatically consolidated. |
| Commands during background save | Workspace source guards recognize a snapshot whose only differences are successful save metadata/schema. Pending copy, marking and canvas commands retain their captured geometry and the latest save history. | Actual drawing changes, issue changes and altered creation provenance still reject stale previews. Preview results cannot write document history. |
| Explicit duplicate cleanup | Chosen unissued equivalent member identities are removed in one preview/commit; bearings, column links, continuation references and drawing anchors follow the chosen survivor. | All saved properties except identity/name/current mark must agree. Conflicting definitions, visibility or review data block cleanup. Removing an issued identity or collapsing two distinct annotation anchors is rejected. Preview cancellation changes nothing; Undo restores original IDs and references exactly. |
| Realistic workload | Shared synthetic fixture has 500 joists in ten bays, five detailed girders, 15 beams, 22 columns, 13 axes, 20 bridging rows, 20 dimensions and ten generated deck zones. | Geometry and entered member choices are benchmark data, not a customer reconstruction or engineering approval. |

## Verification

`WorkflowPerformanceSpecs.Run(Test)` covers plan/type/exact-geometry distinctions, equivalent cleanup, dependent bearing offsets, column connections, issued-history protection, incompatible-property rejection, anchor-collapse rejection, grid review, immutable projection caches, no-op batches, 500-member linked moves, and multi-copy/automatic mark behavior.

Run the separate benchmark after the coordinated source build:

```sh
dotnet run --project tools/MixedModelWorkflowVerifier/MixedModelWorkflowVerifier.csproj -c Release -- "$PWD" "$PWD/outputs/v42-verification/mixed-model-workflow-check.json"
```

It records actual host/runtime, model counts, repeated-query timing distributions, 20 moves of 50 joists with exact accumulated Undo/Redo, copying, batch designation/division changes, bridging, labels, dimensions, sheet edits, save/reopen/recovery, XLSX and native DWG export. The output includes artifact hashes. The benchmark checks linked geometry and quantity consistency rather than assuming a successful return is sufficient.

All fourteen workflow regressions passed in the coordinated run, including primitive-layer snaps and background-save command continuity/provenance. Broader release regression results are recorded separately by the release coordinator.

The mixed benchmark passed on macOS 26.5.1 / .NET 10.0.12; actual report: `outputs/v42-verification/mixed-model-workflow-check.json`.

| Measured operation | Result |
|---|---:|
| Move 50 joists, 20 committed moves | median 47.99 ms; maximum 204.75 ms |
| Open 500-joist project | 304.62 ms |
| Batch designation/division change on 100 joists | 143.09 ms |
| Save completed project | 45.27 ms |
| Select all visible drawing items | median 0.335 ms |
| Exact duplicate geometry scan | median 2.885 ms |
| Generate all annotation geometry | median 16.864 ms |
| Export audit workbook | 187.84 ms |
| Export native DWG | 393.58 ms |

These measurements come from the final rerun whose saved project SHA-256 is `00c46b9e1767c0efc7fd6c4de17a21b9693992f454377ec14a5a4b1452d2203f`. The workload includes 340 generated deck sheets; all 20 accumulated move Undo/Redo pairs and save/reopen/recovery equality checks passed. Timing measurements include normal runtime variation and are not performance acceptance thresholds. The repeated cached getters were below stopwatch display resolution for most calls; that result is not a claim of zero cost.

These are core/workspace measurements. Windows input latency, viewport pan/zoom, Windows printing and AutoCAD acceptance must be evaluated on the target applications; this host cannot establish those outcomes.
## Independent final artifact verification

Both final reports have `status: passed` and record the actual source/project and output file SHA-256 values:

- `outputs/v42-verification/mixed-model-native-check.json`: GNU LibreDWG 0.14 independently decoded 3,718 model-space entities. The check reconciled 500 unique joist IDs and bearing endpoints, 500 editable mark/designation labels, all 42 supports, 13 exact grid lines with 26 bubbles and labels, 21 native dimensions, 1,029 anchored segments across 21 bridging rows, and 340 full-width deck-sheet rectangles across ten zones. The final locked paper viewport at 1:480 contains the checked model geometry. The generic reader additionally checked inch units, paper media, file version and CRC.
- `outputs/v42-verification/mixed-model-workbook-check.json`: an independent Python ZIP/OpenXML reader checked 44,136 cells across 22 audit worksheets. Quantities reconcile to 500 joists (400 J1/18K4 in division 01 and 100 J2/18K5 in division 02), five girders, 42 supports, 21 bridging rows and 340 deck sheets. The deck full-strip area is 30,600 square feet, versus 30,000 square feet within the zone perimeters; the expected extra width remains visible. Missing engineering loads and deck weights remain unknown. This workbook contains saved values and zero formulas, so no formula recalculation is claimed.

The read-only verifier is `outputs/v42-verification/check-mixed-model.py`; execution logs are `mixed-model-native-reader.log` and `mixed-model-independent-check.log` in the same verification directory. These checks establish native decoding, geometry, identity and schedule consistency; they do not substitute for AutoCAD open/edit/save/reopen, Excel desktop visual review, or Windows UI acceptance.
