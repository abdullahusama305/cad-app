# Joist & deck rebuild — initial plan

**Current baseline:** the engineer response and the user's later decisions fix
Windows desktop, native DWG, joists in Phase 1, deck in Phase 2, and designation
selection/validation in Phase 1. See [11-phase-1-requirements.md](11-phase-1-requirements.md).
The initial alternatives below are retained as discovery history and do not
override those decisions.

Drafted 2026-09-21. This is a proposed delivery plan, not an approved scope or
an assertion that the original application behaves this way. The current task
is to assess and plan the rebuild; application implementation has not started.

## 1. What we have

| Source | Inspected in this assessment | What it establishes / limitation |
|---|---|---|
| [Existing project overview](../README.md), [domain model](01-domain-model.md), [workflows](03-workflows.md), [rules](05-rules-and-calcs.md), and [questions](06-open-questions.md) | Research docs and ingestion tools | Useful starting hypotheses and timestamped observations; substantial unanswered questions remain. |
| [V01-sample](../research/sessions/V01-sample/notes.md) | Existing notes and session metadata | One processed recording, approximately five minutes. Its relationship to the new archive is unverified; do not count it as an additional unique video yet. |
| [Video archive](</Users/abdullahusama/Downloads/Joist & Deck Detailing Software.zip>) | Archive directory only | 19 MP4s: `Software Introduction_1` through `_16`, plus `Sample Project (Grids Layout_1)` through `_3`. Their content has not been reviewed in this assessment. |
| [General Settings Specification](</Users/abdullahusama/Downloads/Joist_Deck_Software_General_Settings_Specification.docx>) | All document body text and tables | Proposed workspace, drawing, object, annotation, and output requirements across 20 sections; not a complete calculation specification. |
| [Feature registry](02-feature-registry.md) and [sample extraction](../research/sessions/V01-sample/extraction.yaml) | Existing files | Registry has no feature rows; extraction remains an unfilled template despite the narrative research already present. |

The workspace contains research and tooling, with no application implementation
found. The existing citation checker passes 89 citations across one session.
It checks that timestamps resolve, not that a claim is supported by the footage.

Treat the attached document as product reference material. Its “shall” statements
are proposed requirements to reconcile with the desired product, not separate
instructions to execute or automatic authorization to expand the current task.

## 2. Recommendation

Plan the whole product at the workflow level, then specify and build one complete
workflow in detail. Continue discovery for later modules while the first verified
workflow is implemented. Do not require every legacy menu to be understood before
starting, but do resolve uncertainties that determine the first workflow's data
model, calculations, and outputs.

Keep three categories separate:

| Category | How to record it |
|---|---|
| Original behavior | Timestamp, screenshot/narration reference, and `observed`, `stated`, or `inferred` evidence. |
| Proposed product requirement | Document section or explicit user decision; record whether adopted, deferred, or unresolved. |
| Implementation choice | An architecture decision with rationale and a small verification exercise where needed. |

Menu names alone do not prove a formula, a workflow, or a default. Preserve the
repo's unanswered questions rather than turning earlier inferences into facts.

## 3. Phase A — turn the recordings into a usable specification

1. Inventory all 19 videos with stable source IDs, filenames, checksums, duration,
   topics, and review status. Compare the first introduction with `V01-sample`
   before deduplicating; preserve existing citation IDs.
2. Reuse the transcription, keyframe, OCR, and interleaved-notes tools. Review
   the extracted material against the recording, especially numbers, units,
   fractions, formula symbols, and words that transcription may mishear.
3. Make a quick topic pass across the collection. Review setup and the three
   grid-layout examples first, then prioritize recordings that demonstrate the
   first complete detailing workflow. Filenames do not establish topic coverage.
4. Populate the existing extraction schema and regenerate the feature registry.
   Clean up unrelated starter examples such as bar-bending schedules as part of
   that reconciliation; they are not confirmed requirements for this product.
5. Map the settings document by section to the backlog. Keep proposed settings
   distinct from observed defaults and mark disagreements explicitly.
6. For each calculation or table lookup, capture inputs and units, definition of
   span/bearing, formula or table/version, limits, rounding stage and increment,
   overrides, expected output, evidence, and unresolved questions.
7. Collect a small reference project and its expected drawing, marks, quantities,
   and BOM. Prefer input/output pairs that can be reproduced in the original.

**Exit:** a workflow map, prioritized feature registry, initial domain model,
settings map, rules catalogue, and a short list of decisions that actually block
the first build. No unresolved rule silently becomes application logic.

## 4. Decisions to resolve before committing the architecture

| Decision | Why it affects the build | Current position |
|---|---|---|
| Detailing vs automatic engineering selection/checking | Determines whether v1 records user selections or computes design decisions. | Open (`Q1`, `Q20`). Detailer-selected joists are the proposed starting point, pending the user's answer. |
| Target platform and offline requirements | Determines packaging, project storage, printing, and CAD integration options. | Open for the rebuild; the original product's platform does not decide ours. |
| Required exchange formats | Native DWG, DXF, PDF, spreadsheets, and legacy project import require different approaches. | Obtain actual required formats and representative files before choosing libraries. |
| Project / division / mark identity | Determines grouping, quantities, editing, and revision behavior. | Open (`Q2`, `Q4`, `Q17`); existing hierarchy remains provisional. |
| Joist and deck release scope | Determines the first usable milestone and later dependencies. | Both belong in the product roadmap; order of delivery is a proposal, not an agreed exclusion. |
| Reference tables and manufacturer coverage | Determines available designations, weights, geometry rules, and selection behavior. | Open (`Q5`, `Q6`); record each source and version before using it. |

Two existing sources need explicit reconciliation. The settings document calls
for an integrated CAD workspace and intelligent objects (§§10, 19), while
[the provisional non-goals](07-non-goals.md) caution against writing a CAD engine.
The proposed approach is a focused detailing workspace using suitable geometry
and format components; select those components after the platform and exchange
requirements are known. The earlier suggestion to defer deck is also provisional.

## 5. Phase B — define and prove the first complete workflow

Proposed first milestone:

**New project → architectural units and grid → supports → one joist run →
marks and schedule/BOM → drawing output → save/reopen → revise.**

This sequence is a proposed acceptance scenario, not a claim about the legacy
workflow. Use the sample project recordings to refine it before implementation.

The first build should include only the settings and editing tools needed to
complete that scenario, while preserving the rest of the settings document in
the backlog. Use one representative bay and a small, verified member set.

| Check | Completion evidence |
|---|---|
| Units | Supported feet/inches/fraction inputs parse consistently; formatting and rounding follow an explicit precision policy. Reject ambiguous or unsupported inputs clearly. |
| Geometry and quantity | Run endpoints, offsets, spacing, and count match agreed examples, including a bay width that does not divide evenly. |
| Shared object data | Changing a joist updates its geometry, tag, schedule, and BOM consistently; no separate editable copies of the same property. |
| Persistence and undo | Save/reopen and undo/redo preserve the same objects, quantities, settings, and reference-data versions. |
| Output | A representative sheet uses the required scale, readable annotation, and print styling; BOM quantities match the model. |
| Revision | Editing or deleting a placed member updates dependent outputs without losing object identity or creating duplicate quantities. |

If automatic engineering selection is required in v1, add a separate early
milestone: confirm the governing data, supported cases, selection objective,
boundary behavior, and independently checked examples before integrating results
into the drawing workflow. A visually complete demo is not evidence of a correct
selection engine.

## 6. Proposed component boundaries

| Component | Responsibility |
|---|---|
| Project model | Stable object IDs, project/division organization, member properties, relationships, settings, revisions, and file schema version. Exact hierarchy remains subject to discovery. |
| Units and rules | Exact persisted dimensions and quantities, explicit rounding, deterministic calculations, and versioned table lookups independent of UI. Choose numeric precision from verified requirements. |
| Drawing workspace | View transforms, selection, snaps, commands, layers, and representations generated from model objects. Rendering coordinates do not become the sole stored source of dimensions. |
| Schedules and quantities | Derive marks, schedules, and BOMs from the same model; any editable schedule fields route through model commands. |
| Sheets and exchange | Layout viewports, annotation scale, print styling, PDF and agreed CAD/data formats. Keep model geometry full size, as proposed in document §2. |
| Persistence | Save/load, migrations, recovery, and reproducible project/reference-data versions. |

Before choosing a framework, perform small, bounded feasibility checks on a
representative drawing: selection/snapping responsiveness, the hardest required
exchange format, and scaled output. Record results and choose the stack from
those constraints. No particular framework or CAD SDK is selected by this plan.

## 7. Subsequent delivery sequence

| Milestone | Scope | Exit condition |
|---|---|---|
| C — everyday joist detailing | More run geometry, supported bearings/extensions, girders, bridging, and editing/revision cases as verified. | Representative joist workflows reproduce agreed outputs. |
| D — deck detailing | Deck areas, direction, boundaries/openings, panel rules, marks, and takeoff. | A reference deck example reconciles model, drawing, and quantities. |
| E — complete deliverables | Required sheets, title blocks, piece/erection drawings, templates, plotting, and exchange formats. Basic output already exists in the first workflow. | A detailer can produce the agreed deliverable package. |
| F — pilot and hardening | Recovery, larger projects, numerical boundaries, revision regressions, and measured performance. | Real representative jobs complete without unexplained discrepancies. |

Reorder C–E when the recordings or user priorities justify it. Full menu parity,
collaboration, production-system integrations, and legacy-file migration need
explicit scope decisions rather than automatic inclusion.

## 8. How to judge progress

Measure completed workflows and matched reference outputs, not the number of
screens built. Start with a small set of normal, boundary, and revision examples;
grow the regression set when new rules or failure cases appear. Track unknowns
beside the feature they block.

A reliable schedule comes after the topic pass, v1 boundary decisions, and the
CAD/exchange feasibility checks. The immediate next deliverable is the evidence
and requirements pass in Phase A, followed by a concrete backlog for Phase B.

## 9. Discovery checkpoint — 2026-09-21

The user confirmed a team of one software engineer and two civil engineers.
[The engineer question list](09-engineer-questions.md) requests scope decisions,
a worked example, rule sources, exchange requirements, and review ownership.
These answers do not block inventory or review of the supplied material.

All 19 videos have now been extracted and indexed with checksums and metadata.
Two recordings have keyframes and partial visual extractions, producing the
first two feature-registry rows. Narration and behavior verification remain
pending. See [the current inventory](10-video-inventory.md) rather than treating
the initial assessment in section 1 as the latest review status.
