# cad-app

Rebuilding **Joist Modeler** — open-web steel joist (bar joist) detailing and
order-processing software, Win32, project files `*.jm2`. We have no source: the
spec is reverse-engineered from narrated screen recordings.

Read `README.md` for the pipeline and `docs/` for the spec. Research continues
alongside a C#/.NET core, workspace layer and WPF Windows grid/properties/BOM prototype.
See docs/13-implementation-backlog.md for verified scope and remaining work.

## Non-negotiables when working in this repo

**Cite everything.** Any claim about how the software behaves carries
`[TAG@m:ss]` pointing at the recording it came from. `tools/check_citations.py`
enforces that citations resolve. An uncited claim in `docs/` is a bug.

**Never promote a guess to an observation.** `extraction.yaml` has
`evidence: observed | stated | inferred`:
- `observed` — visible in a frame
- `stated` — the narrator said it
- `inferred` — our reasoning

Upgrading requires a citation. Keeping these apart is the entire value of the
archive; blurring them makes it worthless and we won't notice for months.

**If the video doesn't answer it, it goes in `docs/06-open-questions.md`.**
Do not fill a gap with a plausible guess. Plausible guesses about rounding rules
and bridging tables are how this project ships wrong numbers. Unknowns are
tracked, not smoothed over.

**Provisional content stays labelled.** Several docs contain hypothesised
skeletons marked *NOT YET EVIDENCED*. Leave those markers until something
replaces them with a citation.

## Domain facts worth not relitigating

- Units are **Imperial**, US market, **SJI** is the governing authority
- Store dimensions as integers or fixed-point, **never floats** — they get summed
  into tonnage that has to reconcile on a purchase order
- Almost every rule is a **table lookup**, not a formula. Tables are versioned
  data with effective dates, and every stored joist records the table version
  that produced it.
- `Order (PO#)` appears to sit above everything: this looks like order-processing
  software that draws, not drawing software. Unconfirmed but load-bearing.

## Ingesting a recording

```bash
.venv/bin/python tools/fetch_model.py   # once; retries past HF stalls
tools/ingest.sh <video.mp4> <TAG>       # TAG like V03-bom-output
```

Then read `notes.md`, fill `extraction.yaml`, promote into `docs/`, and add the
gaps to `06-open-questions.md`. Update `tools/glossary_prompt.txt` whenever the
glossary grows — it directly controls transcription accuracy on domain jargon.

## Style

Match the existing docs: tables over paragraphs, short declarative lines,
confidence stated explicitly. These files get read by two people over months —
optimise for skimming and for being trustworthy, not for completeness.
