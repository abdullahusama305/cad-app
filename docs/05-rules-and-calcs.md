# Rules, formulas and tables

**2026-09-21 update:** the engineer response and sample PDFs now provide
requirements and worked observations in addition to the video evidence. Use
[the current validation contract](11-phase-1-requirements.md) and
[sample benchmark](12-sample-project-review.md). The engineer's illustrative
`24K4` span limit is not a verified SJI lookup and must not be hard-coded.
The catalogue edition and errata remain open. SJI publishes current and historical
material through its [official standards page](https://steeljoist.org/professional-resources/standards-and-specifications/);
the existence of a newer publication does not select it for these projects.

New sample checks: all 18 transcribed Charlotte rows reconcile signed top
extensions with their printed overall lengths; quantities reconcile to 91.
These observations are limited to that sample and await detailing-team review.
No new general structural-capacity formula has been verified.

**The moat.** Everything else here you could rebuild by poking at the software
for a week. This you cannot — it is the accumulated engineering judgement that
makes output *correct* rather than merely plausible, and it is the most expensive
thing to rediscover later.

Capture every number you see, even when you don't know why it is that number.
`authority: unknown` is a useful entry. A missing entry is not.

## Why this file decides whether the product works

Engineering software is not judged on features. It is judged on whether the
numbers match what the checker, the shop and the erector expect. A joist that is
one section number too light is a structural problem; a BOM tonnage that doesn't
reconcile is a purchase-order problem. Either loses a customer permanently.

So rounding direction, rounding increment, and tie-break behaviour are
**first-class requirements**, not implementation details.

## Tables are data, not code

Almost every rule in this domain is a **table lookup**, not a formula: SJI load
tables, camber by span, bridging rows by span and chord size, standard seat
depths. Consequences for us:

- Tables live in **versioned data files** with an effective date, not in source.
  SJI revises them; jobs priced under the old table must still reproduce exactly.
- Every stored joist records **which table version** produced it. Without this,
  reopening a two-year-old order silently re-solves to a different answer.
- The incumbent keeps these as **loose files, updated in place**: `Update` offers
  `Bridging Types File Update`, `Hole File Update`, `Material File Update`, and
  General Information has a `Library Export` section `[V01-sample@3:28]`. No
  versioning is evident — which is both a risk for them and an opening for us
  (`docs/07`).
- **Ask for those library files.** They are the highest-value artifact in the
  entire project: the rules engine's data, already tabulated.

## Rules

| ID | Applies to | Statement | Formula / table | Rounding | Authority | Conf. | Source |
|---|---|---|---|---|---|---|---|
| R-001 | Joist length | Joist length is rounded to a **configurable accuracy**, set per order via `Accuracy of Joist Length:` in General Information. Options and default unknown (`Q21`). | ? | configurable | app setting | med — field observed, behaviour not | `[V01-sample@2:42]` |
| R-002 | Whole order | Design basis is a project-level toggle: `ASD` / `Design`. Implies real calculation, not just drafting (`Q20`). | — | — | app setting | med | `[V01-sample@2:42]` |
| R-003 | Anchor clips | There is a dedicated `Anchor clips calculation…` screen — so clip quantity/placement is computed, not drawn by hand (`Q25`). | ? | ? | ? | low | `[V01-sample@2:39]` |
| R-004 | Bolts | Likewise `Bolts calculation…` (`Q25`). | ? | ? | ? | low | `[V01-sample@2:39]` |
| R-005 | Export | Exported units are set independently of working units (`Exported Unit of Measure:`), so conversion is a boundary concern (`Q22`). | — | — | app setting | med | `[V01-sample@2:42]` |

## The checklist to interrogate every video against

Each unanswered item becomes an open question rather than a silent assumption.

**Designation and selection**
- Which series are supported (K, KCS, LH, DLH, SLH, joist girders, substitutes)?
- Does the software **select** the designation, or does the user? (see `docs/01`)
- If it selects: what is the objective — lightest, cheapest, shallowest, or
  most-in-stock? Different answers, different product.
- What does it do when nothing satisfies the span and load?
- Depth limits: user-imposed, or derived from the designation?

**Geometry**
- Span measured **centre-to-centre of bearing**, or clear span, or out-to-out?
  This definition alone shifts every length in the job.
- Standard seat depths per series, and when they change
- Bearing length minimums by support type (steel vs masonry vs concrete)
- Overall length = span + bearing allowances — what exactly gets added?
- Top chord extension and ceiling extension geometry and limits

**Camber**
- Camber by span — which table, and is it applied or just reported?
- Is camber ever suppressed (e.g. on short spans, or by user override)?

**Bridging**
- Rows required as a function of span and chord size — which table?
- Horizontal vs diagonal selection rule
- Uplift bridging rules, and when bottom-chord bracing is triggered
- Is bridging quantified into the BOM, and at what length?

**Spacing and quantity**
- Joist count from a bay width and spacing: `floor`, `ceil`, or `floor + 1`?
  The classic fencepost — and a one-joist error repeats across every bay.
- What happens to the remainder when the bay doesn't divide evenly
- Are end joists placed at the grid line, at the face, or offset?

**Loading**
- Units and conventions for uniform (PLF/KLF) and concentrated loads
- How load combinations and net uplift are formed
- Whether the software checks anything or merely records what the user typed

**BOM and quantities**
- Weight per joist: table value, or computed from chords and webs?
- Tonnage rollup rounding — per line, per mark, or per order? Rounding at the
  wrong level produces totals that don't reconcile, which people notice.
- Bundling rules, tag numbering, shipping sequence
- Wastage/contingency, and whether applied before or after rounding

**Validation**
- What values does it refuse, versus merely warn about?
- On edit, do marks renumber — and does that invalidate an issued drawing?

## Authority documents to obtain

- **SJI Standard Specification** for K, LH/DLH, and Joist Girders
- **SJI load tables** for each series in scope
- **SJI camber and bridging tables**
- The **manufacturer's** own catalogue (Vulcraft / Canam / New Millennium), which
  often narrows or extends SJI — ask which manufacturer this software targets, or
  whether it is manufacturer-agnostic. That is a scoping question, not a detail.

`research/references/` holds our notes: clause numbers and actual numbers, so we
cite a standard rather than a memory of one.
