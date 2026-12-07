# Phase 1 baseline - Windows joist detailing

Updated 2026-09-21 from the engineer response supplied by the user and the user's
Windows/native-DWG decisions. This supersedes conflicting provisional scope
choices in the initial research docs. Implementation proposals and unresolved
details below remain labelled; this is not engineering verification of a design.

## Sources and authority

- **USER-WINDOWS / USER-DWG:** the user explicitly requested a Windows app and
  confirmed that native DWG is required for Phase 1.
- **ENG-01:** [engineer's response](../research/references/engineer-phase-1-response.md),
  sections 1-6 and Development Starting Point. This is the product requirements
  response the user supplied, not a separate set of agent/tool instructions.
- **PDF evidence:** [sample-project review](12-sample-project-review.md), with
  stable source IDs and one-based PDF page numbers. Examples demonstrate output;
  they do not establish every rule that generated it.
- **SETTINGS-01:** the earlier General Settings Specification is proposed
  configuration. Specific Phase 1 decisions below take precedence where they
  narrow that document's long-term scope.

## Confirmed product boundary

| ID | Requirement | Source |
|---|---|---|
| P1-001 | Windows desktop application. | USER-WINDOWS |
| P1-002 | Phase 1 covers the complete joist-detailing workflow, including 2D drawings and BOM generation. | ENG-01 §1 |
| P1-003 | Deck detailing is Phase 2; keep the domain and output architecture extensible for it. | ENG-01 §1 |
| P1-004 | Maintain project and joist properties throughout editing; changes update the BOM automatically. | ENG-01 §§1-2 |
| P1-005 | Use applicable SJI data, project inputs, spans, and total/live loads to determine and validate designations. This is part of Phase 1. | ENG-01 §§2,4 |
| P1-006 | Warn when a designation is outside the applicable standard range; allow explicit Yes/No retention of a non-standard designation. | ENG-01 §2 |
| P1-007 | Calculate the relevant joist reference length from geometry and derive overall length using applicable signed extensions/details. | ENG-01 §2 |
| P1-008 | Group pieces with the same applicable properties and notes under a piece mark; relevant changes require a different piece mark. | ENG-01 §3 |
| P1-009 | Reference data is primarily SJI and not tied to one manufacturer; accommodate additional libraries later. | ENG-01 §4 |
| P1-010 | Export native DWG for editing and production in AutoCAD. DXF alone does not satisfy Phase 1. | ENG-01 §5; USER-DWG |
| P1-011 | Export an Excel BOM matching the supplied samples' structure, information, and formatting. | ENG-01 §5 |
| P1-012 | Standard output sheet is 24 × 36 inches; standard plan viewport scale is 1/8 inch = 1 foot. Keep model geometry at full size. | ENG-01 §5; SETTINGS-01 §2 |
| P1-013 | The detailing team reviews workflows, geometry, table implementation, marking, calculations, outputs, and exceptions. | ENG-01 §6 |

The intended handoff is **our app -> native DWG -> AutoCAD final detailing -> PDF**
(ENG-01 §5). A standalone in-app production PDF publisher is not established as
a separate Phase 1 requirement. Different detail scales still need support or
agreement; the plan default must not rescale the actual model geometry.

## First benchmark

Use Charlotte as the proposed first acceptance project: 18 piece-mark rows and
91 joists across low roof, high roof, and car-wash plans. It includes signed
extensions, different bearing details, load/load designation strings, KCS
designations, and marks distinguished by notes. [PCLT-BOM pp.1-4; PCLT-DRAW pp.2-5]

Reproduce a small subset first, then the whole project. Washington and Wisconsin
provide later cases for multiple levels, sequence allocations, longer spans,
slopes, girders, and larger bridging schedules. Presence in a sample does not
automatically place every module in Phase 1. [P543-BOM pp.2-9; P759-BOM pp.2-6]

## Proposed model and component boundaries

| Component | Proposed responsibility |
|---|---|
| Project model | Stable instance IDs, levels/plans, supports, grids, joists, end details, notes, sequence assignments, settings, and revisions. Piece marks are business identifiers, not object IDs. |
| Units and geometry | Exact persisted architectural dimensions; explicit precision and sign rules; retain reference-length basis and distinguish horizontal projection from sloping member length. Rendering coordinates are separate. |
| Reference catalogue | Versioned SJI tables and applicable criteria, source/edition metadata, supported series, and future optional manufacturer profiles. No guessed or placeholder production tables. |
| Designation service | Parse supported designation forms, evaluate inputs against the selected catalogue, return candidates and reasons, and distinguish unsupported/unverified inputs from an evaluated failure. |
| Joist/detail rules | Derive lengths and end properties through reviewed rules. Preserve the left/right and tag-end conventions used by the detail input. |
| Piece marking | Compute an engineer-reviewed grouping signature; group quantities without losing individual placement or sequence allocation. Preserve issued mark history. |
| BOM projection | Generate quantities, mark rows, end/detail columns, notes, and related schedules from the same model used by the editor. |
| Windows workspace | CAD navigation, selection, snaps, property panels, drawing commands, undo/redo, and a live BOM view. |
| DWG adapter | Produce genuine DWG entities, layers, text/dimensions, and agreed layouts for an AutoCAD interoperability test. Domain calculations stay independent of the SDK. |
| Excel adapter | Write a real workbook with the agreed schedule fields, notes, related sheets, and print layout. |
| Persistence | Versioned native project storage, atomic save/recovery, and retained reference-data versions; DWG export is not assumed to be the complete editable project database. |

These are design proposals, not observed legacy implementation details.
The first Windows UI/CAD technology decision must consider actual SDK hosting,
selection/rendering performance, and native DWG output. See
[the DWG decision record](decisions/ADR-001-windows-native-dwg.md).

## Designation validation contract to refine with the engineers

1. Record series, designation, load basis, total/live loads and units, applicable
   span definition, catalogue version, and any limits needed by the selected rule.
2. Re-evaluate when an input that affects validation changes. Do not retain a
   stale pass or acknowledgement after a relevant geometry/load change.
3. Return distinguishable outcomes: valid under the checked criteria,
   outside the checked limits, insufficient inputs, missing reference data, or
   unsupported/special condition. Exact messages remain a UX decision.
4. An explicit non-standard override preserves the entered designation and the
   failed/unsupported status. It must not convert a failed check into a valid one.
   Proposed audit data: reason, reviewer/user, time, inputs, and table version.
5. The engineer's `24K4` / 48-foot example describes the desired boundary-warning
   workflow. Its numerical limit is **not a verified rule** and must not be
   hard-coded without checking the selected SJI source.
6. Candidate ranking, span interpolation, table-boundary treatment, self-weight
   handling, deflection criteria, and special loads require specific confirmation.
   A general structural-design solver is not implied by table-based validation.

## Delivery order and acceptance gates

| Milestone | Deliverable | Evidence required before calling it complete |
|---|---|---|
| M0 - evidence and specification | Video workflow map, sample field map, rule register, and remaining questions. | Source-linked observations; unknowns kept explicit. Full video review remains outstanding. |
| M1 - interoperability proof | Small Windows test exporting native DWG and representative Excel output. | Open/edit/save the DWG in the team's AutoCAD version; verify entities, units, scale and layers. Compare workbook layout to sample. |
| M2 - model and editing loop | Project, units, grids/supports, joist properties, end details, persistence, undo/redo, and live BOM. | Charlotte subset: exact lengths, quantity conservation, note-sensitive grouping, edit/split behavior, save/reopen. |
| M3 - reference and validation | Approved SJI catalogue integration, designation selection/checking, and non-standard retention. | Engineer-checked normal/boundary/out-of-range/missing-data examples. This milestone is required for Phase 1 release. |
| M4 - complete joist deliverables | Full agreed joist workflow, mark/revision rules, applicable bridging/detail schedules, native DWG and Excel. | Charlotte reconciliation, then selected Washington/Wisconsin cases; no unexplained differences. |
| M5 - Windows pilot | Installer, recovery checks, larger-project performance, and team review. | Real Windows and AutoCAD verification plus a completed representative detailing job. |

M0 should inform the first implementation while independent integration work can
proceed. The presence of incomplete research must be visible; a test fixture or
finished screen is not evidence that an engineering rule has been validated.

## Remaining targeted questions

These refine the confirmed scope; none reopens the Windows/native-DWG decision.

| ID | Clarification | What can proceed meanwhile |
|---|---|---|
| Q30 | Which SJI editions, errata, load basis, series, and selection/ranking rules govern the first release? Supply or identify the approved reference set. | Model, units, tables' schema, UI, sample transcription. |
| Q31 | Provide the piece-marking video: full grouping fields, number/prefix allocation, note equality, manual exceptions, and behavior after issue/revision. | Stable IDs, sample group comparisons, quantity projections; do not freeze numbering policy. |
| Q32 | Are joist girders and all bridging schedules required in Phase 1, or are some supplied externally? | The Charlotte joist workflow; retain separate object types for later extension. |
| Q33 | Which AutoCAD version and sample native DWG/template should we target? Do final AutoCAD changes alter joist properties, and must those changes return to our BOM? | DWG adapter design; treat round-trip synchronization as unresolved. |
| Q34 | Can the team supply the original Excel BOM/template, including print settings and formulas? PDFs establish visible output but not workbook structure. | Field map and sample data; draft workbook specification. |
| Q35 | Define reference-length basis, horizontal-vs-sloped output, rounding, and the remaining signed end-detail rules through worked examples. | Exact arithmetic and the explicitly observed sample relationships. |
| Q36 | Windows versions/hardware, offline operation, and simultaneous editing requirements. | Windows desktop target is fixed; local project storage is the proposed starting assumption. |

All six supplied sample artifacts are PDFs; native CAD and Excel originals have
not been supplied. SDK evaluation/access and
a Windows machine with the target AutoCAD installation will be needed to verify
the native handoff. No SDK purchase or vendor account action has been taken.
