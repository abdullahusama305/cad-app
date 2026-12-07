# Glossary

**Do this document first.** Everything else depends on agreeing what words mean.
Two people building joist software with different definitions of "joist mark"
will write two incompatible data models and not discover it for a month.

Rule: if a term appears in a video and is not here, add it — even with a `?`
definition. A term with `?` is a tracked question. A term that isn't written
down is an invisible bug.

## What we are actually cloning

**Joist Modeler** — desktop Windows application, project files `*.jm2`.
Domain, in the narrator's own words: software to **"detail open web steel joist
and metal deck"**, used by *"some of the big companies in US and Canada"*
`[V01-sample@1:07]`.

Not rebar, not general CAD. This is what a **steel joist manufacturer or
detailer** uses to lay joists and deck onto a building plan, work out bridging,
and produce placement plans and bills of material.

Note the sample recording was made deliberately for this purpose — *"the video is
prepared for scoping purpose only"* `[V01-sample@0:17]`. Later videos should
follow `RECORDING-GUIDE.md` to get more out of the same effort.

Evidence it is manufacturer-side order processing rather than a design tool:
title bar path `E:\Clients-02\PO# 405\PO# 405.jm2`, recent-file entry
`CHARLOTTE, NC`. Work is organised per **purchase order**, per **client**.
`[V01-sample@3:14]`

## Terms

| Term | Definition | Unit | Authority | First seen | Conf. |
|---|---|---|---|---|---|
| Joist mark | Identifier for a group of identical joists, tagged on the plan and scheduled once. Sample callouts: `1A1`, `1A2`, `1A3`. | — | ? | `[V01-sample@0:00]` | med |
| Joist callout | Plan annotation. Sample: `1A2 7 @ 22'-2"` → read as *mark `1A2`, quantity 7, span 22'-2"*. **Confirm this reading (`Q4`)** — the alternative is qty @ spacing, but 22'-2" is far too large for joist spacing and matches the adjacent grid dimensions. | ft-in | ? | `[V01-sample@0:00]` | med |
| `.jm2` | Joist Modeler project file. One per PO. Format unknown — get a sample. | — | — | `[V01-sample@3:14]` | high |
| Unit of measure | Project-level setting; sample set to **Imperial**. | — | — | `[V01-sample@2:42]` | high |

## Domain vocabulary to expect

Not yet observed in the sample — listed so the terms are recognised on sight and
so `tools/glossary_prompt.txt` keeps transcription accurate. Confirm each against
a real recording before treating it as this software's vocabulary.

**Product/designation** — K-series (`22K9` = 22 inch depth, K series, section 9),
KCS, LH (longspan), DLH (deep longspan), SLH, joist substitute (KSP/LSP), joist
girder (`48G8N12K` = depth, girder, panel points, kips per panel point).

**Anatomy** — top chord, bottom chord, web member, panel point, bearing seat,
seat depth, bearing plate, bearing length.

**Bridging** — horizontal bridging, diagonal bridging, bridging row, bridging
anchor, bottom chord bracing. Row count is a table lookup on span and chord size.

**Modifiers** — camber, top chord extension (TCX), extended end, ceiling
extension (CE), sloped seat, pitch/gable, header, opening.

**Loading** — uniform load (PLF/KLF), concentrated load, net uplift.

**Deliverables** — joist placement plan, shop drawing, erection drawing, bill of
material (BOM), takeoff, bundle, shipping tag, tonnage.

**Authority** — **SJI** (Steel Joist Institute) Standard Specification and load
tables. This is the rulebook; `docs/05` is where its numbers land.

## Terminology decisions

Where their term and ours differ, record the choice once here rather than
arguing about it across four files later.

| Their term | Our term | Why |
|---|---|---|
