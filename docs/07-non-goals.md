# Non-goals and scope boundaries

**2026-09-21 scope update:** [the current baseline](11-phase-1-requirements.md)
supersedes conflicting candidates below. Deck is Phase 2; Windows desktop,
native DWG export, Excel BOM, automatic piece marks, and SJI-based designation
selection/validation are required in Phase 1. Joist-girder and bridging scope
still need clarification. The earlier candidate list is research history, not
an approved exclusion list.

Written early, deliberately. A clone project with no non-goals becomes an
infinite project: the incumbent has had years of accretion (nine top-level menus,
a *File repair* tool) and you will feel obliged to match all of it. You cannot,
and you don't need to.

Revisit at each milestone. Move things out of here deliberately, never by drift.

## Not in v1

| Not doing | Why | Revisit when |
|---|---|---|
| *(fill in as the feature registry grows)* | | |

## Candidates, from the sample recording

Provisional — confirm against the feature registry before committing.

- **A CAD engine.** Do not write a geometry kernel or a DWG editor. Either host
  inside one (AutoCAD/BricsCAD) or read/write DWG/DXF via a library. The
  decision most likely to sink the project if made casually — see `Q3`.
- **Matching the menu tree.** Nine top-level menus of accreted options is what
  we're competing against, not a target.
- **Every SJI series at once.** Pick the one or two the target customer actually
  orders (`Q5`) and do them properly. Each series is its own load tables,
  bridging rules and seat conventions.
- **Deck *and* joists in v1.** The `Option` menu carries Deck, Girders, Bridging
  and Concrete Wall, and the sample's drawings are `BASEMENT DECK PLAN` and
  `DECK SECTIONS` — deck may be as large a subsystem as joists `[V01-sample@2:39]`.
  Two people cannot do both well. Pick one and say so (`Q19`).
- **The DESGO / BIM integration surface.** `Transfer to DESGO`, `Export Data to
  BIM Software`, `Import Data from BIM Software` — each is a format contract with
  a third party. Defer all of them until one customer needs one (`Q18`).
- **Metric.** Sample is Imperial, market is US. Ignore metric until someone pays
  for it (`Q9`) — supporting both roughly doubles the rules engine.
- **Multi-user / concurrent editing.** Their `Administration` menu suggests it
  (`Q13`); confirm a workflow actually needs it before building any of it.
- **Reading their `.jm2` format.** Worth a look for *migration* — an import path
  is a real switching-cost reducer. Round-trip fidelity, no.
- **Being an engineering authority.** If `Q1` says the incumbent selects joists,
  think carefully before shipping a solver as authoritative. Sizing structural
  members carries liability that a two-person team should enter deliberately, not
  by accident. A tool that *checks* or *suggests* and leaves the engineer
  responsible is a materially different product from one that *decides* — and is
  a legitimate v1.

## Things worth being deliberately better at

The reason to build this rather than buy a licence. Fill from `B1`.

Early candidates, purely from the sample's shape — all unverified:

| Their apparent weakness | Our approach | Evidence |
|---|---|---|
| Project files corrupt often enough to ship a repair tool | Durable storage, autosave, real version history. Cheap for us, visibly valuable. | `File repair…` exists `[V01-sample@1:50]` |
| Reference data is loose files updated in place (`Bridging Types / Hole / Material File Update`) with no evident versioning | Versioned tables with effective dates; every item records the table version that produced it, so old orders reproduce exactly | `[V01-sample@3:28]` |
| Dated Win32 UX | — do **not** mistake "looks old" for "works badly". Detailers are fast in tools they know, and a prettier app that is slower to drive will lose. Measure against `B2` before claiming this one. | `[V01-sample@3:28]` |

**Retracted:** an earlier draft listed the top-level `Update` menu as evidence of
a manual recalculate step. OCR of the menu shows it is library maintenance
instead `[V01-sample@3:28]`. Left here as a reminder that inferences from menu
*names* are worth exactly nothing until the menu is opened.
