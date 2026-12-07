# cad-app — Joist Detailer

A Windows rebuild of **Joist Modeler**: open-web steel joist (bar joist) detailing
and order-processing software, project files `*.jm2`. We have no source for the
original. The specification is reverse-engineered from narrated screen
recordings, and every claim about how the original behaves cites the recording
it came from.

One software engineer and two civil engineers, with recordings as the source
material. The whole approach is built around that constraint: **structured
extraction with citations**, so the spec converges instead of drifting, and so
month-three you can trust month-one you.

> [!NOTE]
> Independent work, not affiliated with or endorsed by the maker of Joist
> Modeler. Product names belong to their owners. See [Data handling](#data-handling)
> for what this repository does and does not contain.

## Status

| | |
|---|---|
| Current release | **V42** (0.42.0), verified 2026-11-11 · [download](https://github.com/abdullahusama305/cad-app/releases/tag/v0.42.0) · [what changed](docs/61-detailer-workflow-revision.md) |
| Phase 1 software baseline | Implemented · [acceptance checklist](docs/41-phase-1-acceptance.md) |
| Automated verification | **Passing:** 1,470 regression checks, 95 native DWGs, 49 workbooks, plus a separately checked 500-joist mixed model · [report](outputs/v42-verification/final-verification-summary.json) |
| Windows UI and AutoCAD execution | **Not run.** Needs Windows and AutoCAD. |
| Detailing-team production acceptance | **Outstanding** |
| Equivalence with the original | **Not established** |

This is a development build. It is not production-approved, and the SJI
screening does not establish structural adequacy. Release history:
[CHANGELOG.md](CHANGELOG.md).

## What the rebuild covers

| Area | Implemented |
|---|---|
| Drawing model | Projects and plans, grids and construction lines, beams, walls, columns, joists and girders on linked supports |
| Detailing | Slope, skew, seats, connections, a 66-choice smart-section gallery, bridging, dimensions, notes, automatic piece marking |
| Designation selection and validation | Pinned SJI 2020 K/KCS/LH/DLH ASD uniform-load screening, with range warnings and recorded exceptions; published AISC section properties |
| Outputs | Native editable DWG (AutoCAD 2013 and 2018 formats), sample-style Excel BOM, 24×36 sheets at 1/8″ = 1′-0″ |
| Deck (from V40) | Bundle and accessory schedules, deck zones, geometric sheet takeoff, drafting symbols. No automatic deck design. |
| Editing and files | Undo/redo, atomic save, background autosave recovery, JSON project files (`*.joist.json`) |

Requirement-level evidence and the remaining acceptance work for each row are in
the [Phase 1 acceptance checklist](docs/41-phase-1-acceptance.md).

## Start here

| You are | Read |
|---|---|
| Reviewing the build | [Download V42](https://github.com/abdullahusama305/cad-app/releases/tag/v0.42.0) → [Phase 1 acceptance](docs/41-phase-1-acceptance.md) → [V42 record](docs/61-detailer-workflow-revision.md) → sample projects (**? → Sample studies** in the app) |
| Working on the spec | [Glossary](docs/00-glossary.md) → [open questions](docs/06-open-questions.md) → [recording guide](docs/RECORDING-GUIDE.md) |
| Working on the code | [Repository layout](#repository-layout) → [Build and test](#build-and-test) → [implementation backlog](docs/13-implementation-backlog.md) |

## Repository layout

| Path | Contents |
|---|---|
| `src/JoistDetailer.Core` | Domain model, geometry, rules and bundled reference data (SJI, AISC). No UI or CAD dependency. |
| `src/JoistDetailer.Workspace` | Editing layer over Core: drafts, commands, batch changes, clipboard, persistence. No UI dependency. |
| `src/JoistDetailer.Export` | Native DWG and Excel output |
| `src/JoistDetailer.Desktop` | WPF Windows application, `JoistDetailer.exe` |
| `src/JoistDetailer.Setup` | Per-user Windows installer |
| `tests/JoistDetailer.Specs` | Regression suite, a console runner |
| `third-party/acadsharp-patched` | ACadSharp 3.8.0 with a pinned native ATTRIB fix · [notes](third-party/README.md) |
| `tools/` | Recording ingest, citation and registry checks, sample and export verifiers, release packaging |
| `docs/` | The specification, plus one implementation record per release |
| `research/sessions/` | One folder per recording: transcript, OCR text, notes, `extraction.yaml` |
| `research/references/`, `research/reviews/` | Engineer correspondence, manifests, extracted reference data, review notes |
| `samples/` | Demo and customer-replay projects (`*.joist.json`), opened from the app's **?** menu |
| `outputs/*-verification/` | Verification reports and logs, V12 onward |
| `dist/*.json` | Package and installer verification records. The packages themselves are not in git. |

## Build and test

### Prerequisites

| To | You need |
|---|---|
| Build Core, Workspace and Export and run the regression suite | .NET SDK 10.0.100 or later (`global.json`). No NuGet packages. Checked on macOS. |
| Run the desktop app or build the installer | x64 Windows with the .NET 10 SDK |
| Ingest recordings | macOS on Apple Silicon, `ffmpeg`, Python 3 · see [Research pipeline](#research-pipeline) |

`tools/dotnet.sh` uses a repo-local SDK in `.tools/dotnet/` when one exists
(it is not in git), otherwise `dotnet` from `PATH`.

### Checks

```bash
bash tools/check_core.sh
```

Builds `tests/JoistDetailer.Specs` and runs the regression suite. Core,
Workspace and Export do not depend on WPF, so the model is checked on a Mac.

```bash
python3 tools/check_citations.py
```

Every `[TAG@m:ss]` citation in `docs/` resolves to a real session and timestamp.

```bash
python3 tools/check_sample_benchmark.py
```

The Charlotte sample reconciles: 18 marks, 91 joists. This checks
transcription and arithmetic, not structural adequacy.

Other `tools/check_*.py` scripts verify individual export and sample sets.

### Run on Windows

```powershell
dotnet run --project src/JoistDetailer.Desktop
```

If startup fails, read `%LOCALAPPDATA%\JoistDetailer\startup-error.log`.

### Release packages

Download V42 from the
[v0.42.0 release](https://github.com/abdullahusama305/cad-app/releases/tag/v0.42.0):
the installer and the portable ZIP, with their SHA-256 hashes.

Installers and portable ZIPs are built locally into `dist/`, which is not in
git. They are self-contained x64 builds that include the .NET runtime.
`tools/package_windows_v42.py` assembles and checks the V42 installer and
portable ZIP. It expects the release build, Windows publish and verification
logs to exist first. The resulting hashes are recorded in
[`dist/v42-delivery-verification.json`](dist/v42-delivery-verification.json).

## Research pipeline

### Setup

```bash
brew install ffmpeg
```

```bash
python3 -m venv .venv && .venv/bin/pip install -r tools/requirements.txt
```

```bash
.venv/bin/python tools/fetch_model.py
```

`fetch_model.py` downloads the Whisper weights (3.08 GB) into `models/`, once.

macOS only as written: OCR uses the system Vision framework and transcription
uses MLX on Apple Silicon. Both have cross-platform swaps if needed.

**On `fetch_model.py`.** Letting mlx-whisper pull the model itself is
unreliable on a poor connection: the transfer stalls at 0% CPU without erroring,
and `snapshot_download` does **not** resume. Each retry writes a new temp blob
and starts from zero, so retrying makes it strictly worse. This script uses
curl's HTTP range resume instead, into `models/`, which `transcribe.py` then
prefers automatically. Safe to re-run; it picks up where it stopped.

If the link is too poor even for that, pass a smaller model:
`--repo mlx-community/whisper-large-v3-turbo --weights-file weights.safetensors`
(about 1.6 GB). Accuracy on domain jargon drops, and that jargon is what the
spec is made of, so prefer `large-v3` plus a well-maintained
`tools/glossary_prompt.txt` where you can.

### Ingest a recording

```bash
tools/ingest.sh ~/Downloads/whatever.mp4 V03-bom-output
```

Five minutes of 1080p produces:

```
research/sessions/V03-bom-output/
  notes.md          <- READ THIS. narration interleaved with keyframes + OCR
  extraction.yaml   <- FILL THIS. schema, not prose
  ui-strings.tsv    <- grep this instead of re-watching
  transcript.srt    <- timestamped narration
  frames/           <- deduplicated keyframes (gitignored)
  ocr.jsonl         <- every text item on screen, with positions
```

Then:

1. Read `notes.md` and fill `extraction.yaml`.
2. Promote what it establishes into `docs/`.
3. Put everything the recording did not answer into
   [docs/06-open-questions.md](docs/06-open-questions.md).
4. Update `tools/glossary_prompt.txt` when the glossary grows. It directly
   controls transcription accuracy on domain jargon.
5. Run `python3 tools/check_citations.py`, and `python3 tools/build_registry.py`
   to regenerate the feature registry from the extractions.

### Batch tools

Resume a local rough transcription pass (MLX needs working local GPU access):

```bash
.venv/bin/python tools/transcribe_manifest.py --model "$PWD/models/whisper-large-v3-turbo"
```

The batch skips existing transcripts and records provenance. It never promotes
machine text into reviewed requirements automatically.

For a numbered recording folder, `tools/survey_video_folder.py` creates a
manifest and eight overview frames and contact-sheet thumbnails per clip. This
coarse survey is a topic index; use detailed extraction for behavioral
acceptance. Resume the Sample 2 batch with
`--manifest research/references/sample2-video-manifest.json`.

### Archive status

| Item | State |
|---|---|
| Recordings | The original 19 plus 31 Sample 2 recordings have overview frames and local machine transcripts. The Sample 2 manifest records transcription and review status. |
| Review depth | Overview frames and selected details reviewed. This is not a completed behavioral analysis. |
| OCR | New-session Vision OCR failed or stalled in this environment. Empty indexes must not be treated as evidence. The earlier 5-minute sample's OCR remains separate. |
| Transcripts | Large-v3 segment-only transcription took about 11 minutes for V02. The Turbo pass is much faster but has jargon errors and hallucinated repetitions in quiet sections. Verify important claims against the recordings. |

## Working rules

| Rule | In practice |
|---|---|
| Cite everything | A claim about how the original behaves carries `[TAG@m:ss]`. `tools/check_citations.py` enforces that citations resolve. An uncited claim in `docs/` is a bug. |
| Keep evidence levels apart | `extraction.yaml` marks each fact `observed` (visible in a frame), `stated` (the narrator said it) or `inferred` (our reasoning). Upgrading one needs a citation. |
| Unknowns are tracked, not smoothed over | If a recording does not answer it, it goes in [open questions](docs/06-open-questions.md). No plausible guesses about rounding rules or bridging tables. |
| Provisional content stays labelled | *NOT YET EVIDENCED* markers stay until a citation replaces them. |

## Domain constraints

| Constraint | Confidence |
|---|---|
| Imperial units, US market, SJI as the governing authority | Settled |
| Dimensions stored as integers or fixed-point, never floats: they are summed into tonnage that has to reconcile on a purchase order | Settled |
| Almost every rule is a table lookup, not a formula. Tables are versioned data with effective dates; every stored joist records the table version that produced it. | Settled |
| `Order (PO#)` sits above everything: order-processing software that draws, not drawing software | Unconfirmed, load-bearing |

## Why it's built this way

**Don't dump frames at a fixed interval.** A 5-minute 30 fps recording is 9,000
frames; 41 of them matter. Scene detection is also wrong here: a dropdown
opening is a tiny pixel delta but a big semantic one, while scrolling a plan is
the reverse. So `extract_frames.py` counts *changed pixels* on a downscaled
frame and waits for the screen to **settle**, which lands almost exclusively on
menu and dialog opens. 9,000 → 41 in three seconds.

**OCR every frame.** This is the step people skip and regret. 41 frames of the
sample gave 2,283 text items: the entire visible UI as `grep`-able text. It is
how `docs/04-ui-inventory.md` got built without re-watching anything, and it is
what revealed the app's name and file format in the first place.

**Prime the transcriber with a domain glossary.** `tools/glossary_prompt.txt`
feeds Whisper the jargon before it starts. Without it, "bridging", "joist
girder", "KCS" and "top chord extension" come back as noise, and those words are
what the spec is made of. Keep the file updated as the glossary grows; it is the
cheapest accuracy win available.

**Interleave, don't concatenate.** The transcript alone is full of "click here"
and "this panel"; the frames alone have no explanation. `notes.md` merges them
on the timeline so every spoken claim sits next to the picture that proves it.

**Extract into a fixed schema, never prose.** Twenty videos of prose give twenty
unrelated essays that quietly contradict each other. Twenty filled schemas merge
into a spec. Every row carries `src: "V03@4:12"`, and `evidence:` stays honest
about `observed` vs `stated` vs `inferred`.

## Docs

In the order to build them:

| Doc | Role |
|---|---|
| [00-glossary](docs/00-glossary.md) | **First.** Everything depends on agreeing what words mean. |
| [01-domain-model](docs/01-domain-model.md) | The actual product; the UI is a skin over it |
| [02-feature-registry](docs/02-feature-registry.md) | Backlog and coverage map, generated from extractions |
| [03-workflows](docs/03-workflows.md) | The jobs users get paid to finish: the acceptance tests |
| [04-ui-inventory](docs/04-ui-inventory.md) | Screens, fields, menus, from OCR |
| [05-rules-and-calcs](docs/05-rules-and-calcs.md) | **The moat:** tables, formulas, rounding, SJI |
| [06-open-questions](docs/06-open-questions.md) | The convergence loop; batch these weekly |
| [07-non-goals](docs/07-non-goals.md) | Written early on purpose |
| [decisions/](docs/decisions/) | ADRs for the decisions that matter, starting with [Windows desktop and native DWG](docs/decisions/ADR-001-windows-native-dwg.md) |
| [RECORDING-GUIDE](docs/RECORDING-GUIDE.md) | Send to whoever records, before the next recording |

Phase 1 and build tracking:

| Doc | Role |
|---|---|
| [11-phase-1-requirements](docs/11-phase-1-requirements.md) | The agreed Phase 1 baseline |
| [12-sample-project-review](docs/12-sample-project-review.md) | Sample review and first benchmark |
| [13-implementation-backlog](docs/13-implementation-backlog.md) | Verified scope and remaining work |
| [41-phase-1-acceptance](docs/41-phase-1-acceptance.md) | What is implemented, with evidence, and what acceptance remains |
| [08](docs/08-rebuild-plan.md), [09](docs/09-engineer-questions.md), [10](docs/10-video-inventory.md) | Discovery context: initial plan, engineer questions, video inventory |
| 14–61 | One record per release, indexed in [CHANGELOG.md](CHANGELOG.md) |

## Not in this repository

| Excluded | Why | To get it |
|---|---|---|
| `research/videos/`, frames, audio, and images in `research/reviews/` | Vendor UI and client data; also large | Local archive only |
| `models/` | Whisper weights, about 3 GB | `.venv/bin/python tools/fetch_model.py` |
| `.venv/`, `.tools/` | Local Python environment and .NET SDK | [Setup](#setup), [Prerequisites](#prerequisites) |
| `dist/` packages | Large: the V42 ZIP is 134 MB, its installer 172 MB | V42: the [v0.42.0 release](https://github.com/abdullahusama305/cad-app/releases/tag/v0.42.0). Earlier versions: local `dist/` only. |
| `outputs/dwg-*/` | Bulk DWG and workbook export sets for each release | Regenerated by a verification run |
| `tmp/` | Scratch renders and intermediates | Not needed |

Docs that cite a recording, a frame or a local package point at files that
exist only on the machine holding the archive.

## Data handling

Raw recordings and their frames stay local: they show the vendor's UI and
client data, and they are large. The research text taken from them
(transcripts, OCR, notes, extractions) is committed, because it is the
evidence the spec cites.

This repository is public. New recordings, frames, client drawings and anything
else not cleared for publication stay out of git; check `git status` before
committing research material.

Reimplementing observed functionality is ordinary competitive work, but keep it
clean: describe *what* the software does, never ship their artwork, icons, help
text or table data verbatim, and don't paste their output into our source. The
citation discipline here doubles as the record that we specified from
observation.

## Third-party code

DWG output uses [ACadSharp](https://github.com/DomCR/ACadSharp) 3.8.0, built
from pinned source in `third-party/acadsharp-patched` with a minimal native
ATTRIB correction. ACadSharp and its embedded CSUtilities code are MIT licensed;
both notices are in [`third-party/`](third-party/). The rest of this repository
has no license file.
