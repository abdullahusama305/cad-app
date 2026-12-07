# Feature registry

The backlog and the coverage map. One row per thing the software does.

Generated from `research/sessions/*/extraction.yaml` — run
`tools/build_registry.py` rather than editing rows by hand, so the citations stay
trustworthy.

## Discipline

- **`priority` is a forcing function, not a label.** If more than ~20% of rows
  are `must`, you have not made a decision yet. A detailing app that does 30% of
  the incumbent's features but does them without the top five annoyances is a
  product; one that does 80% badly is not.
- **`evidence` never gets silently upgraded.** `inferred` → `observed` requires a
  citation. This is what stops month-three you from trusting month-one you.
- A feature with no `workflow` referencing it is a candidate for deletion.

| ID | Area | Feature | Priority | Cplx | Evidence | Source | Status |
|---|---|---|---|---|---|---|---|
| F-001 | joist-list | Joist editable-list screen | — | — | observed | [V02-intro@3:47] | screen observed; behavior unverified |
| F-002 | grid-layout | Grid axes settings screen | — | — | observed | [G01-grids@4:58] | screen observed; behavior unverified |
| F-003 | selection | Group selection criteria | — | — | observed | [V02-intro@0:33] | dialog observed; full filter behavior unverified |
| F-004 | annotations | Independent dimension-label rotation | — | — | observed | [V02-intro@1:49] | presentation state observed; full edit transaction pending |
| F-005 | grid-layout | Grid offset controls | — | — | observed | [G01-grids@2:00] | controls and selected resulting axes observed; exact naming algorithm pending |
| F-006 | grid-layout | Separate grid bubbles and visibility | — | — | observed | [G03-grids@3:15] | states observed; Hidden versus Invisible behavior unresolved |

## Coverage

Which areas we have recordings for, so gaps are visible rather than assumed.

| Area | Videos | Confidence | Gap |
|---|---|---|---|
| Drawing / canvas editing | `V01-sample` (partial) | low | — |
| Project setup & settings | `V01-sample` (dialog seen, not narrated) | low | need a dedicated walkthrough |
| Grid axes | `G01-grids` (two frames visually reviewed) | low | editing semantics and narration pending `[G01-grids@4:58]` |
| Joist marks & callouts | `V02-intro` (selected frames only) | low | mark assignment and revision behavior unverified `[V02-intro@3:47]` |
| Joist/deck schedules and BOM | `V02-intro` (Editable List visible) | low | list synchronization and final exports unverified `[V02-intro@3:47]` |
| Import (DWG) | `V01-sample` (file dialog seen) | low | — |
| Export / CAD transfer | `V01-sample` (menu seen) | low | — |
| Printing / sheets | — | none | **not recorded** |
| Standards / shape library | — | none | **not recorded** |
