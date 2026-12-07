# Workflows

The jobs a detailer gets paid to finish, end to end. These are the acceptance
tests, the demo script, and the only honest way to judge whether a feature set is
usable. A feature not reachable from a workflow here is probably not needed in v1.

## Template

### W-001 — <name>
- **Actor:** estimator / detailer / engineer / checker
- **Frequency:** per-order | per-plan | per-bay | rare
- **Goal:**
- **Precondition:** what must already exist
- **Steps:** each citing the video and the features used
- **Result:** the artifact the user walks away with
- **Failure modes:** what the video showed going wrong
- **How we'd know we got it right:**

## Hypothesised spine — confirm or kill

The sample shows a mid-workflow state, not a start-to-finish run. This is
convention plus inference from the menus, not observation.

```
W-001  Receive order      new .jm2 from template, client + PO + dates
W-002  Bring in the plan   Import DWG of the architect/engineer drawing
W-003  Lay out joists      place runs on the bay grid; spacing → quantity
W-004  Apply loading       uniform / concentrated / uplift
W-005  Resolve designations  user picks, or solver picks from SJI tables  <-- the core
W-006  Resolve bridging    table lookup on span + chord
W-007  Mark and annotate   assign marks, place callouts (1A2 7 @ 22'-2")
W-008  Produce BOM         File > List — the commercial deliverable
W-009  Produce placement plan  print / CAD software transfer
W-010  Revise              change comes in; what renumbers, what reprints
```

**W-010 is the one everybody under-scopes.** Revisions are most of the real work
in detailing, they are where the incumbent most likely hurts, and they are the
hardest thing to retrofit into a data model. Record a revision walkthrough early.

## The one to nail first

Find the workflow done **twenty times a day** and make it excellent. Here it is
almost certainly W-003 + W-007 — place a joist run and have the callout and the
BOM update correctly. Everything else can be mediocre in v1; this cannot.

Ask your buddy: *"walk me through the most repetitive thing you do in this
software"* — then time him doing it. That number is the benchmark to beat.
