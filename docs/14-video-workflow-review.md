# Video workflow review

Review date: 2026-09-21. All 19 recordings have machine transcripts and keyframes.
Eight overview frames per recording were visually inspected, with additional
readable frames for V02, G01 and G03. Machine transcripts were read but have not
been fully checked against the original audio. This is **a topic map and selected
evidence review**, not a complete behavioral specification of every command.

Speech recognition confuses joist/girder/bridging terms and dimensions. Several
quiet/help-screen sections contain repetitive or implausible text. These passages
are not verified requirements/quotes. Numeric observations below come from
readable frames. New-session OCR is still unavailable; empty OCR indexes are not
evidence of absent text.

## Visible topic map

| Recording | Topics and evidence | Qualification |
|---|---|---|
| V01 | File/template/list/CAD-transfer menus. `[V01-intro@2:32]` `[V01-intro@3:54]` | Menus do not establish export correctness. |
| V02 | Group selection, labels, axis bubbles, joist list. `[V02-intro@0:33]` `[V02-intro@1:49]` `[V02-intro@3:47]` | Selected readable frames reviewed. |
| V03 | Bridging schedule, divisions, smart sections. `[V03-intro@0:35]` `[V03-intro@3:56]` `[V03-intro@4:59]` | Screen inventory. |
| V04 | Marking help, deck list help, US joist-property help. `[V04-intro@0:00]` `[V04-intro@3:31]` `[V04-intro@4:29]` | Help pages, not an observed marking transaction. |
| V05 | Dimensions/general-info help, girder list, beam properties. `[V05-intro@0:00]` `[V05-intro@2:17]` `[V05-intro@3:56]` | Help pages. |
| V06 | Girder panel points, wall properties, precision, bridging. `[V06-intro@1:43]` `[V06-intro@3:07]` `[V06-intro@4:02]` `[V06-intro@4:56]` | Help pages. |
| V07 | Bridging, note library, bridging material library. `[V07-intro@0:58]` `[V07-intro@2:11]` `[V07-intro@4:49]` | No approved bridging-selection table established. |
| V08 | CAD-layout transfer and list-export help. `[V08-intro@0:47]` `[V08-intro@1:38]` | Actual export/opening not verified. |
| V09 | Setup, reference systems, axis generation, sections. `[V09-intro@0:00]` `[V09-intro@1:15]` `[V09-intro@2:55]` `[V09-intro@4:08]` | Help pages. |
| V10 | Column/wall/beam creation. `[V10-intro@0:54]` `[V10-intro@2:07]` `[V10-intro@3:10]` | Illustrated help examples. |
| V11 | Beam properties, joist/girder creation, smart sections. `[V11-intro@0:49]` `[V11-intro@2:13]` `[V11-intro@4:02]` | Help pages. |
| V12 | Smart sections/details and offsets. `[V12-intro@0:52]` `[V12-intro@1:27]` `[V12-intro@3:53]` | Quiet sections have poor transcripts. |
| V13 | Global axes, drawing tools, sections, dimensions. `[V13-intro@0:33]` `[V13-intro@1:04]` `[V13-intro@3:51]` `[V13-intro@4:56]` | Help pages. |
| V14 | Construction lines, section export, text/divisions. `[V14-intro@0:00]` `[V14-intro@1:02]` `[V14-intro@4:06]` `[V14-intro@4:48]` | Help pages mixed with reference drawings. |
| V15 | Divisions, general info, assigning notes, cantilevers. `[V15-intro@0:00]` `[V15-intro@3:20]` `[V15-intro@4:01]` `[V15-intro@4:59]` | Help pages mixed with reference drawings. |
| V16 | Preferences, references, general info, transfer. `[V16-intro@1:04]` `[V16-intro@2:26]` `[V16-intro@4:06]` `[V16-intro@4:57]` | Narration mentions snaps; overview frames do not verify all snap behavior. |
| G01 | Actual grid offsets and axis list. `[G01-grids@2:00]` `[G01-grids@2:39]` `[G01-grids@4:58]` | Selected readable frames reviewed. |
| G02 | Grid layout, naming/alignment. `[G02-grids@1:13]` `[G02-grids@4:07]` `[G02-grids@4:58]` | Exact alignment semantics need before/after confirmation. |
| G03 | Axis dimension/settings, bubbles, visibility. `[G03-grids@2:03]` `[G03-grids@3:15]` `[G03-grids@3:57]` | Selected readable frames reviewed. |

## Selected observations and design implications

| Observed screen evidence | Implication for our app (design inference) |
|---|---|
| Ten top-level menus, two compact icon rows, a black drawing canvas, yellow dimensions, magenta joists, white labels and a bottom status strip. `[V01-intro@0:12]` | V7 replaces the tab-first workspace with a full canvas and floating editors. Original vector icons are used; pixel equivalence is not established. |
| Preferences opens General Information with Ctrl+I; the form groups project parties/dates above joist and transfer settings. `[V01-intro@2:39]` `[V01-intro@2:42]` | Correct the earlier OCR menu attribution and persist project metadata independently from geometry. |
| Item Offset (Axes) has prefix/auto-mark/suffix, ascending/descending controls and disabled alternative offsets; the workflow proceeds to choosing a drawing side after OK. `[G01-grids@2:00]` `[G01-grids@2:07]` `[G01-grids@2:15]` | Keep name ordering independent from physical offset direction; commit only after side selection. |
| Axes appears as a floating table with X Axes/Y Axes tabs. `[G01-grids@4:58]` | Separate the table from the primary drawing surface and filter axis families. |
| USA joist-properties help arranges general fields above left/right end groups, a central schematic and bottom positions/notes. `[V04-intro@4:29]` | Implement that layout for modeled fields; do not infer the undefined F field or structural formulas. |
| Group Selection includes category/reference-system/level/division and separate member-type criteria. `[V02-intro@0:33]` | Use domain queries for selection; color alone cannot identify a category. |
| A dimension label is vertical while its dimension line remains horizontal. `[V02-intro@1:49]` | Store label presentation separately from measured geometry. |
| Joist list displays quantities, marks, designations, slope and reference/end dimensions. `[V02-intro@3:47]` | Current properties/BOM prototype covers a subset; full bidirectional legacy editing remains unverified. |
| Offset dialog has count/distance and auto-mark controls; A1/A2/A3 appear after offsets. `[G01-grids@2:00]` `[G01-grids@2:39]` | Support exact offset distance and explicit naming. Intermediate typed values are not necessarily submitted values. |
| A7/A8 each have spacing 25′-7¼″; running coordinates are 107′-5½″ and 133′-¾″. `[G01-grids@4:58]` | This is one cumulative-spacing example, not proof of all keep-spacing/keep-running rules. |
| A1–A2 dimension reads 31′-0″. `[G03-grids@2:03]` | Independent numeric acceptance example for axis geometry and dimensions. |
| Axis table separates Name, Spacing, Running, Start, End, Length, Side and State. A1 is set to No bubble and Invisible; other rows remain visible. `[G03-grids@3:15]` | Separate location, drawn extents, bubbles and visibility. Hidden vs Invisible semantics remain unresolved. |
| Column creation starts from a clicked point and exposes division, section and rotation fields. `[V10-intro@0:40]` `[V10-intro@0:54]` | Keep placement geometry separate from editable support properties. |
| The beam example is created between columns, while the wall tools include a free line and a thickness property. `[V10-intro@1:24]` `[V10-intro@2:07]` `[V10-intro@2:45]` | Model supports as typed geometry rather than a single generic point. |
| Beam and joist creation help refers to attachment elements. `[V10-intro@3:21]` `[V11-intro@2:07]` | Persist attachment identity and position so support edits can propagate to members. Exact end and skew rules remain open. |
| The note library shows note name, description and note type; note names must be unique. `[V07-intro@1:09]` `[V07-intro@2:11]` | Store typed project definitions separately from member assignments and reject duplicate current names. |
| Note assignment uses separate available and assigned lists with add/remove and add-all/remove-all actions. `[V07-intro@1:58]` | Preserve per-member assignments; bulk assignment behavior can build on the same transaction boundary. |
| User preferences expose autosave activation, confirmation and a minute interval; the narration gives three minutes as an example. `[V07-intro@3:15]` `[V07-intro@3:21]` | Keep autosave timing as a user preference and keep recovery writes separate from authoritative project saves. |
| The USA smart-section library shows named reusable sections and recorded joist values for extension, seat depth, clearance, slot/hole and bottom-chord extension. The narration describes selecting a condition and assigning it to a joist end. `[V12-intro@0:07]` `[V12-intro@1:30]` `[V12-intro@2:02]` `[V12-intro@2:13]` | Keep revisioned end values separate from the joist, then store the exact assigned revision on the left or right end. This evidence does not establish structural calculations or automatic selection rules. |
| Assigning a section is described as filling the end fields, and extension values are displayed from the assigned section. `[V06-intro@1:02]` `[V06-intro@1:23]` | Copy the recorded template values when assigned, while preserving the revision reference for audit and BOM equality. |

## Workflow direction

**Grid setup** is the clearest actual editing example: named reference axes,
offsets/repeated axes, naming, running coordinates, drawn extents/bubbles and
dimensions. `[G01-grids@2:00]` `[G01-grids@4:58]` `[G03-grids@2:03]`
`[G03-grids@3:15]`

**Joist editing/list output** needs a worked edit -> mark -> quantity -> drawing
example. The current prototype is our implementation proposal, not a claim of
complete legacy equivalence. `[V02-intro@3:47]`

**Output preparation** should retain separate allocation and output adapters.
Visible division and transfer screens do not establish DWG fidelity or XLSX
formatting. `[V03-intro@3:56]` `[V08-intro@0:47]` `[V08-intro@1:38]`

## Open after this pass

- Mark equality, numbering order, split/merge and issued revisions: visible
  marking help is not a worked example. Q31. `[V04-intro@0:00]`
- Approved SJI tables, selection/boundary rules and expected answers: required
  by ENG-01, not established by this overview or noisy speech recognition. Q30.
- Attached-member effects when axes/supports move; Keep Spacing vs Keep Running:
  controls are visible, controlled edit effects unverified. `[G01-grids@4:58]`
- Relationships among plan, level, reference system, division and shipping
  sequence: do not collapse them based on casual narration. `[V02-intro@0:33]`
  `[V03-intro@3:56]`
- Full section/end formulas, slope/projection, target AutoCAD version and a real
  export/reopen test. Q33/Q35. `[V04-intro@4:29]` `[V08-intro@0:47]`

Engineering/integration questions remain Q30–Q36; grid behavior and hierarchy
questions are recorded as Q37/Q38 in the open-question register. This pass does not reopen Windows,
native DWG, or the decision to keep deck in Phase 2.
