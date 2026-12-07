# Questions for the two civil engineers

Prepared 2026-09-21. The user is the software engineer; two civil engineers are
collaborating on the project. This is a proposed discovery agenda, not a claim
about the original application or an agreed assignment of responsibilities.

We can review videos, extract requirements, and organize the backlog now.
The questions below establish what to build and how to verify it. Short answers,
existing examples, and references to an existing video are enough; a new formal
specification is not required.

## First answers — send these together

1. **What is the first real job the new app must complete?**
   Describe the starting information and the final deliverables. Identify the
   three most important tasks. Does the first usable version need joists, deck,
   or both? Include the most repetitive or frustrating step in the current tool.

2. **Which decisions does the engineer make, and which should the app calculate?**
   In particular, does the user supply the joist designation, or must the app
   select/check it from span and loads? Distinguish this from calculating lengths,
   counts, bridging quantities, deck quantities, and weights. “It just records
   what we enter” is a valid answer for any field.

3. **Can you provide one small, completed example we can use as the benchmark?**
   Ideally provide its input plan, important entered values, final drawing/PDF,
   joist/deck schedule or BOM, and any exported CAD/spreadsheet files. Include
   a saved project if available. Use a shareable or anonymized example and say
   which outputs you have checked. Later, add one revision to the same example
   and show what must change and what must retain its identity/mark.

4. **What product data and rule sources should this version use?**
   Identify target country/market, manufacturers, joist series/deck products,
   applicable standard/table editions, and company-specific rules. Point to the
   reference material you actually use. For a result whose origin is unknown,
   say so; we will track it as unresolved rather than invent a rule.

5. **Which files must go in and come out?**
   Identify required input and output formats and the programs that consume
   them. In particular, is editable DWG mandatory, is DXF acceptable, are PDF
   and spreadsheet/BOM exports required, and must existing project files import?
   Representative files are more useful than a list of extensions alone.

6. **Who will confirm the examples and resolve disagreements?**
   Name a reviewer for workflows and a reviewer for rules/numerical outputs;
   these roles can overlap. Confirm whether the goal is to reproduce existing
   results or deliberately correct known problems. If the engineers disagree,
   record the decision and reason before that rule is treated as accepted.

## Platform question for the software engineer and users

Where must the first version run: Windows desktop, browser, or both? Does it
need to work without internet? Does a real workflow require multiple people to
edit the same project at the same time? These answers affect packaging and
storage; research can continue while they are open.

## Detailed rule questions — ask after inspecting the relevant video

Avoid sending every unresolved technical question at once. Bring the engineers
the exact timestamp, our interpretation, and a concrete input/output example.

| Topic | What to confirm with an example |
|---|---|
| Span, bearing, and length | Which points define each length; allowances, offsets, slopes, and extensions; units. |
| Spacing and counts | First/last member locations, end offsets, non-divisible bay widths, and overrides. |
| Numeric precision | Stored/input precision, rounding increment/direction/ties, and whether rounding happens per item or after aggregation. |
| Bridging, camber, seats, and weights | User-entered vs derived values; the actual rule/table and version; exceptions. |
| Deck | Direction, coverage, overlap, cut lengths, openings, waste allowance, and quantity units. |
| Marks and divisions | What a division means, mark uniqueness, grouping/splitting, and behavior on revision. |
| Settings document | Which proposed defaults are required, configurable, or examples; resolve ambiguous annotation sizes and layer naming. |
| Errors and overrides | Which entries must be rejected, which deserve a warning, and who may override a calculated result. |

## Reusable example record

Use this small record for each confirmed behavior; a screenshot or marked-up
calculation may supply most of it.

```text
Example ID / workflow:
Video timestamp or supplied reference:
Inputs (with units):
Expected result (with units):
Rule / table / edition / company convention:
Rounding and tolerances:
One boundary case or invalid input:
What changes after an edit:
Legacy behavior to reproduce, or intentional correction:
Reviewed by / date:
Unresolved points:
```

## Proposed working rhythm

The software engineer implements the model, editor, persistence, and output
pipeline. The engineers review the workflow descriptions and example results.
For each milestone, convert accepted examples into repeatable tests and retain
the source and reviewer alongside the expected outputs. A transcript, OCR
result, or plausible formula is evidence to review, not an accepted numerical
baseline by itself.

## Response received - 2026-09-21

The user supplied [the engineer response](../research/references/engineer-phase-1-response.md)
and six sample PDFs, then confirmed Windows desktop and native DWG output.

| Original question | Current answer |
|---|---|
| First real job | Complete joist detailing in Phase 1; deck in Phase 2. |
| What to calculate | SJI-based designation selection/validation, geometric lengths, automatic marks and BOM updates; allow acknowledged non-standard designations. |
| Completed example | Three drawing/BOM PDF pairs received; Charlotte is the proposed first benchmark. |
| Reference sources | SJI, manufacturer-independent; exact editions and selection details still needed. |
| File formats | Native DWG for AutoCAD finishing and Excel BOM; native examples/template and AutoCAD version remain to obtain. |
| Review owner | The joist detailing team; individual review assignments remain their choice. |
| Platform | Windows desktop confirmed. Offline and deployment details remain open. |

Use the narrower follow-ups in [the current baseline](11-phase-1-requirements.md)
and [06-open-questions.md](06-open-questions.md), rather than resending the original
six questions. An unanswered detail is not a decision to omit a feature.
