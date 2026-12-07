> Latest: [V42 detailer workflow revision](docs/61-detailer-workflow-revision.md) · [Windows installer](dist/JoistDetailer-Setup-v42.exe) · [Portable ZIP](dist/JoistDetailer-Windows-CAD-v42.zip). Direct Delete/Undo, compact toolbar and Copy Joist, retained pan/zoom rendering, easier selection, background save/recovery, safe duplicate cleanup and PDF-based typography. **1,470 regressions, 95 baseline native DWGs and 49 workbooks pass**, plus a 500-joist mixed workflow with its own independently checked DWG/workbook. [Verification](outputs/v42-verification/final-verification-summary.json). [Windows, AutoCAD and team acceptance remain open](docs/41-phase-1-acceptance.md); exact original-app equivalence is not established.

> The V37/V36 records immediately below are historical release snapshots. Their old remaining-work statements are superseded by the current acceptance checklist.


## V37 — bridging reference layouts (2026-11-02)

[Windows setup](dist/JoistDetailer-Setup-v37.exe) · [Portable ZIP](dist/JoistDetailer-Windows-CAD-v37.zip) · [Test guide](docs/47-bridging-reference-layout.md)

The bridging planner calculates source-backed row counts/spacing from explicit chord properties, creates linked both-chord rows, preserves its inputs, and flags changed runs for regeneration. Native DWG and Excel retain the calculation record. Automatic material capacity and erection arrangements remain separate. Verification: 827 regression checks, 40 independent DWG reads and ten workbooks. Phase 1 still has the functional and acceptance work listed in [the ledger](docs/41-phase-1-acceptance.md).

## V36 — connected detailing workflows (2026-11-02)

[Windows setup](dist/JoistDetailer-Setup-v36.exe) · [Portable ZIP](dist/JoistDetailer-Windows-CAD-v36.zip) · [Test guide](docs/46-connected-detailing-workflows.md)

Numeric-depth bars, explicit design marks, linked bridging in piece identity and joist slopes following beam elevations now connect through previews, undo, persistence, DWG and Excel. The sample study is in the **?** menu. 798 regression checks and independent validation of 38 DWGs/nine workbooks pass. Windows/AutoCAD execution and the remaining engineering/video/sample gates are still open; see [Phase 1 acceptance](docs/41-phase-1-acceptance.md).

# cad-app — Windows joist detailing rebuild

Rebuilding **Joist Modeler** (open-web steel joist detailing, `*.jm2`) from
recorded walkthroughs of the closed-source original.

One software engineer and two civil engineers, with recordings as the source
material. The whole approach is
built around that constraint: **structured extraction with citations**, so the
spec converges instead of drifting, and so month-three you can trust month-one
you.

Current scope: **Windows desktop, Phase 1 joist detailing, SJI-based designation
selection/validation, native DWG handoff to AutoCAD, and Excel BOM.** V42 improves the detailing workflow and performance, following V41 presentation and data-entry revisions. V40 also
implements the observed deck drafting, geometric takeoff and bundle workflows
beyond the original Phase 1 baseline; it does not provide automatic deck design.

Start with the [Phase 1 requirements](docs/11-phase-1-requirements.md),
[sample review and benchmark](docs/12-sample-project-review.md), and
[Windows/native-DWG decision](docs/decisions/ADR-001-windows-native-dwg.md).
The [initial rebuild plan](docs/08-rebuild-plan.md),
[engineer question history](docs/09-engineer-questions.md), and
[video inventory](docs/10-video-inventory.md) retain the discovery context.

The first sample consistency check is available with
`python3 tools/check_sample_benchmark.py` (18 Charlotte marks / 91 joists).
It checks transcription and arithmetic, not structural adequacy.

## Current implementation

**V42** applies the [additional feedback](docs/61-detailer-workflow-revision.md): compact common tools, source-style multiple-joist copying, direct undoable deletion, canvas move, easier picking/cycling, member visibility, command search, quiet background recovery/save, safe duplicate consolidation, retained scene/snap caches and PDF-based label emphasis. A mixed 500-joist end-to-end benchmark passed; automated baseline verification passed 1,470 checks, 95 native DWGs and 49 workbooks. Live Windows and AutoCAD acceptance remain external.

V40's expanded drafting, curved support, clipboard, deck, library and file workflows remain available. Open **? (Help) → Sample studies** for examples. [Video workflow inventory and limits](docs/59-video-feature-completion.md). The release records below describe earlier increments.

**V35** adds calculated beam stud layouts, linked endpoint levels, centered drawn
length, published gauge and HSS/channel display widths. The compact beam dialog
follows the reviewed video groups; moving free beams now updates attached joist
lengths correctly. [Test guide](docs/45-beam-layout-levels.md).
Installer: `dist/JoistDetailer-Setup-v35.exe`; portable package:
`dist/JoistDetailer-Windows-CAD-v35.zip`. **767 checks pass; 36 DWGs and eight
workbooks independently checked.** Remaining engineering/video/customer and
Windows/AutoCAD acceptance work is tracked in the Phase 1 checklist.

**V34** adds explicit section formulas/rounding, revision-aware propagation,
entered beam gauge/studs/orientation/levels, a sample-style Excel print sheet,
all Charlotte BOM end fields and note definitions, and a Windows setup EXE.
Start with `dist/JoistDetailer-Setup-v34.exe`; portable fallback:
`dist/JoistDetailer-Windows-CAD-v34.zip` (JoistDetailer.exe at the ZIP root).
**744 checks pass; 34 DWGs and seven workbooks independently checked.**
[Guide and test exercise](docs/44-phase-1-delivery.md).
[Requirement-level Phase 1 status](docs/41-phase-1-acceptance.md) replaces earlier
percentage estimates. Phase 1 still has engineering/source semantics, sample-job
and Windows/AutoCAD/team acceptance work; it is not production-approved.

Earlier release records below are historical snapshots.

**V33** expands the gallery to **66 choices**, adds entered Edge/Offset and girder
TH/Type/Side/TH2 fields, per-end and batch girder section assignment, fixed/following
revisions, re-marking detection, native labels and workbook traceability.
See the [V33 test guide](docs/43-edge-girder-sections.md).
Package: `dist/JoistDetailer-Windows-CAD-v33.zip`; **JoistDetailer.exe is at the
ZIP root**. Extract the whole folder before launching. **700 checks pass; 32 DWGs
and five workbooks are independently checked.** Source formula/rounding rules,
remaining engineering/attachment work, customer reconciliation and actual
Windows/AutoCAD acceptance remain open. Phase 1 is not complete.

**V32** expands the gallery to 26 condition choices, adds explicit wall/special
reference choices, section duplication/picture revisions, editable joist supports
and stations, compatibility checks and global beam endpoint coordinates.
See the [V32 test guide](docs/42-conditions-reattachment.md).
Package: `dist/JoistDetailer-Windows-CAD-v32.zip`. **639 checks pass; 30 DWGs and
4 workbooks are independently checked.** Phase 1 remains approximately 70–75%
implemented; the [acceptance checklist](docs/41-phase-1-acceptance.md) records the
remaining engineering, gallery/output and Windows/AutoCAD work.

**V31** adds a picture-based Smart Sections Library, separate K/LH inputs, filtered
left/right joist picture selectors, explicit column-face conversion, revision
updates, end labels in DWG, two workbook traceability sheets and combined beam
attachment properties. See the [V31 test guide](docs/40-smart-sections-attachments.md).
Package: `dist/JoistDetailer-Windows-CAD-v31.zip`. **600 checks pass; 28 DWGs and 3 workbooks are independently checked.**
**Phase 1 is not complete:** approximately 70–75% is implemented. The
[acceptance checklist](docs/41-phase-1-acceptance.md) identifies remaining
engineering/catalog work, customer output comparisons and actual Windows/AutoCAD tests.


**V30** adds the compact Bridging Creation dialog, dashed horizontal and dotted
uplift rows, X symbols, the recorded nine-type picker, remembered settings,
optional joist links and editable row/tag grips. Native DWG and the bridging
workbook schedule retain the new drawing data. See the [V30 guide and remaining-work estimate](docs/39-bridging-creation.md).
Package: `dist/JoistDetailer-Windows-CAD-v30.zip`. **571 checks pass; 26 DWGs and 2 workbooks are independently checked.**
Phase 1 is approximately **70–75% implemented**, with engineering/fabrication rules,
remaining video parity, customer output and Windows/AutoCAD acceptance still open.

**V29** adds the compact Text Editor, rotated HIGH/LOW drawing labels,
Ctrl+C/Ctrl+V placement previews, contiguous quantity/designation bars with filled
arrows, and an explicit Sample 2 color preset. Text/bar geometry exports as native
editable DWG objects. See the [V29 guide](docs/38-text-designation-bars.md).
Package: `dist/JoistDetailer-Windows-CAD-v29.zip`. **553 checks pass; 24 DWGs are independently verified.** Results are recorded
in the guide and package manifest; Windows UI/DPI and AutoCAD acceptance remain open.

**V28** adds additional TB drawing pages, native DWG overlays and references-only
transfer, grouped/above dimension labels, plan-size display, page numbering,
office-address/date/status transfer and a more responsive CAD dialog. Matches the
reviewed control labels/order; unshown semantics are documented rebuild choices.
[V28 guide and test steps](docs/37-additional-pages-cad-options.md).
Package: `dist/JoistDetailer-Windows-CAD-v28.zip`. **508 tests pass**; 12 new and
10 previous drawing examples pass independent verification. Windows UI/DPI and
AutoCAD acceptance remain unverified.

**V27** adds one joist/girder marker with kind switches, division/level scope,
shared mark reservations and one-step undo. CAD transfer now imports named static
DWG title blocks with native attributes, per-sheet overrides, saved profiles and
atomic batch output. Dialog controls follow the reviewed marking/transfer frames.
[V27 guide and test steps](docs/36-combined-marking-template-transfer.md).
Package: `dist/JoistDetailer-Windows-CAD-v27.zip`. **485 tests pass**; six template
DWGs, four prior drafting DWGs and a combined BOM pass independent checks. The
CAD library has a pinned source correction for native attribute compatibility.
Windows UI/DPI and actual AutoCAD acceptance remain unverified.

**V26** adds last-selected-reference alignment, two-dimensional dimension-label
movement, standalone Line/Rectangle/Ellipse/Reference point tools, and construction
line offsets. Includes snapping, transient previews, repeat placement, grip editing,
copy/delete and undo. [V26 guide and test steps](docs/35-alignment-drafting-tools.md).
Package: `dist/JoistDetailer-Windows-CAD-v26.zip`. **467 tests pass**, plus independent
checks of four DWGs and two workbooks. Windows UI/DPI and AutoCAD acceptance remain
unverified. Other partial/missing video features remain in the inventory.

**V25** adds editable grid spacing/length, Keep Spacing / Keep Running modes,
reference-based axis additions and Ctrl+D duplication, persistent function-key
assignments, and custom dimension text in the canvas, saved projects, native DWG
and Excel. The [V25 guide](docs/34-grid-dimension-interactions.md) includes test
steps and remaining limits. Package: `dist/JoistDetailer-Windows-CAD-v25.zip`.
446 regression checks, four independent DWG checks and two workbook checks pass.
Windows input/rendering/DPI and AutoCAD acceptance remain pending.

**V24** matches the video's long/short gridline pattern in the viewport and native
DWG, with solid bubble jogs and undoable application to older projects. The
[updated 47-feature inventory](docs/33-sample2-feature-audit.md) lists implemented,
partial and missing workflows. The newly attached ZIP matches all 31 earlier
Sample Project 2 videos. Package: `dist/JoistDetailer-Windows-CAD-v24.zip`.
429 regression checks and four focused independent DWG checks pass. Windows
visual and AutoCAD acceptance remain pending; other inventoried features are
planned for subsequent phases.

**V23** adds 14,389 published AISC dimensions/areas/weights across 1,904 source
records, automatic source-backed drawing widths, preserved HSS material contexts,
and separate override/source columns in Excel. It extends the Windows DPI/zoom
capture harness and includes an AutoCAD audit/save/reopen helper.
[Implementation and acceptance report](docs/32-reference-properties-and-acceptance.md).
Current Windows package: `dist/JoistDetailer-Windows-CAD-v23.zip`.
425 regression checks and independent native DWG/Excel/source-property checks pass.
All 51 transcripts and 950 sampled video frames were reviewed. Continuous
audiovisual review, exhaustive workflow parity, Windows/AutoCAD execution and
engineering/manufacturer sign-off remain pending.


The C#/.NET 10 + WPF Windows prototype supports exact reference systems and grid
offsets, interactive CAD pan/zoom/selection/filtering/snaps, persisted grid
dimensions with movable labels, beams/walls/columns, support-attached joist placement,
joist properties, a live BOM, explicit piece marks, plan/sequence quantities, real
`.xlsx` export, revisioned project notes, project CAD settings/templates, configurable
autosave recovery, revisioned end-detail templates with explicit left/right assignment,
undo/redo and JSON save/reopen. V7 adds a video-referenced classic menu/two-toolbar
shell, unified drawing canvas, floating editor windows, compact joist/end forms,
offset direction chosen on the drawing, ascending/descending axis names, and
persisted project information/dates. **V8** adds an editable axis-only table,
Ctrl+Shift extent dragging, F4 bubble jogs, zoom-scaled bubbles, right-click offsets,
letter/literal grid names, dimension chains and repeated click-to-place columns.
The Charlotte sample has 18 marks and 91 joists; the new Sample 2 grid study
reproduces the recorded eight-space chain totaling 66′-4″. Open samples from **?**.
**V9** adds canvas/table multi-selection, checked-field bulk updates, repeated
beam drawing, exact joist runs between bearing supports, and repetition from an
existing joist. Runs and batches update the BOM and undo atomically; new run
members receive explicit temporary identifiers before the piece-marker pass.
**V10** adds automatic J/TJ grouping and numbering, previewed re-marking after
property changes, selected-only scopes and pending-mark/export checks.
Use **? → Load marking workflow demo** for an 18-piece synthetic test.
**V11** adds native DWG export with editable geometry, dimensions, layers and a
scaled sheet, plus preflight checks and ready-made AutoCAD test drawings. See the
[DWG export and remaining-work record](docs/20-native-dwg-export.md).
**V12** adds imported reference tables and TL/LL checks, issued drawing archives,
grid-linked supports, manual girders/bridging, equipment/opening annotations,
member dimension chains/group bars, revision clouds, rotated/copied text, grid
alignment and nine-sheet Excel output. See the [V12 guide](docs/21-completion-workflows.md).
**V13** adds move/copy/offset previews, beam-to-joist runs, smart-section conditions
and opt-in revision propagation, column links, F2 label dragging/display controls,
beam dimensions and bridging plane/division. See the [V13 test guide](docs/22-detailing-tools.md).
**V14** adds plan/sheet management, independent plan copying, dependency-aware
deletion, live note/end/joist schedules and complete DWG/Excel/source packages.
The [V14 guide](docs/23-plans-schedules-packages.md) includes the two-plan test exercise.
**V15** adds exact assembly rotation/mirroring, end reversal and repeated linked
bridging rows with editable stations and live DWG/Excel output. See the
[V15 test guide](docs/24-assemblies-and-linked-bridging.md).
**V16** adds girder end/panel records, revisioned notes, automatic girder marking,
issued-mark preservation, live schedules/reference diagrams and two additional
Excel sheets. See the [V16 girder test guide](docs/25-girder-detailing.md).
**V17** adds linked leader notes, detail/sheet bubbles, exact point dimensions,
recorded joist end diagrams and the Detail References workbook sheet. It also
fixes generated DWG dimension text sizing. See the [V17 test guide and remaining-work estimate](docs/26-detail-annotations.md).
**V18** adds canvas detail placement, exact member snaps, live previews, repeated
placement, selection/context actions and label/reference-point grips. See the
[V18 Windows exercise](docs/27-canvas-detailing.md).
**V19** adds bundled SJI 2020 K/LH ASD reference screening, explicit span/self-weight/deflection inputs, batch candidate previews and standard seat-depth application. See the [V19 guide](docs/28-reference-backed-detailing.md).
**360 core/workspace/export checks pass**;
the Windows C#/XAML compiles, but Windows execution/visual review is still pending.

This remains a development build. Project adoption of the published SJI reference, AISC integration, complete
manufacturer attachment/end/slope/skew/bridging/girder rules, some detailing interactions and
full sample-job acceptance remain. SJI K/LH ASD screening and imported exact-span TL/LL checks cover only their stated
uniform-service-load criteria; they do not establish structural adequacy. Native DWG export is implemented; target
AutoCAD open/edit/save/reopen acceptance remains pending. Excel output is structurally
valid and reconciled, with nine base sheets and optional plan/girder/detail/reference sheets (10 in the V19 reference demo; 13 in the detail demos), but its final workbook layout
awaits an original customer template.
See the [implementation backlog](docs/13-implementation-backlog.md),
[video workflow review](docs/14-video-workflow-review.md), and
[Windows preview instructions](docs/15-windows-preview.md).
The [frame comparison record](docs/16-ui-frame-parity.md) identifies what was
reviewed, implemented, and still differs. V7 includes `Review-Windows-UI.cmd` to
capture actual WPF windows on Windows; those captures have not yet been produced
or compared with the recordings. This is not a claim of exact visual parity.

The [Sample 2 feature inventory](docs/17-sample-2-features.md) lists the newly
reviewed features, evidence and delivery order. Current package:
`dist/JoistDetailer-Windows-CAD-v20.zip` (extract fully on x64 Windows).
See the [V9 workflow and verification record](docs/18-bulk-editing-and-repeated-placement.md)
for supported fields and exact attachment behavior; the
[V10 marking record](docs/19-automatic-piece-marking.md) covers grouping, re-marking,
verification and remaining engineering-policy gaps.

```bash
bash tools/check_core.sh
```

On Windows with .NET 10 SDK: `dotnet run --project src/JoistDetailer.Desktop`.
The distributed self-contained x64 preview includes its runtime. Core and
Workspace are independent of WPF/CAD so the model can be checked on this Mac.

## Ingest a video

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

Then promote what's in `extraction.yaml` into `docs/`, and put everything the
video didn't answer into `docs/06-open-questions.md`.

```bash
tools/check_citations.py     # every [TAG@m:ss] in docs/ resolves
tools/build_registry.py      # regenerate the feature table from extractions
```

**Current archive status:** the original 19 videos plus the new 31 Sample 2 videos
have overview frames and local machine transcripts. The Sample 2 manifest records
its transcription/review status. Overview frames and selected
details have been reviewed. This is not a completed
behavioral analysis. New-session Vision OCR failed/stalled in this environment;
empty indexes must not be treated as evidence. The earlier 5-minute sample's OCR
remains separate. Large-v3 segment-only transcription took about 11 minutes for
V02; the local Turbo pass is much faster but has jargon errors and hallucinated
repetitions in quiet sections. Verify important claims against the recordings.

## Why it's built this way

**Don't dump frames at a fixed interval.** A 5-minute 30fps recording is 9,000
frames; 41 of them matter. Scene detection is also wrong here — a dropdown
opening is a tiny pixel delta but a big semantic one, while scrolling a plan is
the reverse. So `extract_frames.py` counts *changed pixels* on a downscaled
frame and waits for the screen to **settle**, which lands almost exclusively on
menu and dialog opens. 9,000 → 41 in three seconds.

**OCR every frame.** This is the step people skip and regret. 41 frames of the
sample gave 2,283 text items — the entire visible UI as `grep`-able text. It is
how `docs/04-ui-inventory.md` got built without re-watching anything, and it is
what revealed the app's name and file format in the first place.

**Prime the transcriber with a domain glossary.** `tools/glossary_prompt.txt`
feeds Whisper the jargon before it starts. Without it, "bridging", "joist
girder", "KCS", "top chord extension" come back as noise — and those words are
what the spec is made of. Keep the file updated as the glossary grows; it is the
cheapest accuracy win available.

**Interleave, don't concatenate.** The transcript alone is full of "click here"
and "this panel"; the frames alone have no explanation. `notes.md` merges them on
the timeline so every spoken claim sits next to the picture that proves it.

**Extract into a fixed schema, never prose.** Twenty videos of prose gives twenty
unrelated essays that quietly contradict each other. Twenty filled schemas merge
into a spec. Every row carries `src: "V03@4:12"`, and `evidence:` stays honest
about `observed` vs `stated` vs `inferred`.

## Docs, in the order to build them

| | | |
|---|---|---|
| `00-glossary.md` | **first** — everything depends on agreeing what words mean |
| `01-domain-model.md` | the actual product; the UI is a skin over it |
| `02-feature-registry.md` | backlog + coverage map, generated from extractions |
| `03-workflows.md` | the jobs users get paid to finish = acceptance tests |
| `04-ui-inventory.md` | screens, fields, menus — from OCR |
| `05-rules-and-calcs.md` | **the moat**: tables, formulas, rounding, SJI |
| `06-open-questions.md` | the convergence loop; batch these weekly |
| `07-non-goals.md` | written early on purpose |
| `decisions/` | ADRs for the five or six decisions that matter |
| `RECORDING-GUIDE.md` | **send to your buddy before he records anything else** |

## Setup

```bash
brew install ffmpeg
python3 -m venv .venv && .venv/bin/pip install -r tools/requirements.txt
.venv/bin/python tools/fetch_model.py          # ~3GB, once
```

macOS only as written: OCR uses the system Vision framework, transcription uses
MLX on Apple Silicon. Both have cross-platform swaps if needed.

**On `fetch_model.py`** (3.08GB, once). Letting mlx-whisper pull the model
itself is unreliable on a poor connection: the transfer stalls at 0% CPU without
erroring, and `snapshot_download` does **not** resume — each retry writes a new
temp blob and starts from zero, so retrying makes it strictly worse. This uses
curl's HTTP range resume instead, into `models/`, which `transcribe.py` then
prefers automatically. Safe to re-run; it picks up where it stopped.

If the link is too poor even for that, pass a smaller model:
`--repo mlx-community/whisper-large-v3-turbo --weights-file weights.safetensors`
(~1.6GB). Accuracy on domain
jargon drops, and that jargon is what the spec is made of — so prefer
`large-v3` plus a well-maintained `tools/glossary_prompt.txt` where you can.

Resume a local rough transcription pass (MLX needs working local GPU access):

```bash
.venv/bin/python tools/transcribe_manifest.py --model "$PWD/models/whisper-large-v3-turbo"
```

The batch skips existing transcripts and records provenance; it never promotes
machine text into reviewed requirements automatically.

For a numbered recording folder, `tools/survey_video_folder.py` creates a manifest
and eight overview frames/contact-sheet thumbnails per clip. This coarse survey
is a topic index; use detailed extraction for behavioral acceptance. The new batch
can be resumed with `--manifest research/references/sample2-video-manifest.json`.

## A note on what's in here

The recordings contain the vendor's UI and our contact's real client data — the
sample has a client path, a PO number and a city in the title bar. Videos and
frames are gitignored; keep any remote private.

Reimplementing observed functionality is ordinary competitive work, but keep it
clean: describe *what* the software does, never ship their artwork, icons, help
text or table data verbatim, and don't paste their output into our source. The
citation discipline here doubles as the record that we specified from
observation.
