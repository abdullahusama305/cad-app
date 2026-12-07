# Sample Project 2 — feature review and V8 increment

**Latest audit:** [47-feature inventory and V24 gridline correction](33-sample2-feature-audit.md), 2026-10-27. The re-uploaded ZIP contains the same 31 recordings. The implementation-status column below is retained as the historical V13-era survey.

Reviewed 2026-10-16. Source: the user's **Complete Sample Project no.2** folder,
31 numbered recordings, about **125 minutes**. The
[source manifest](../research/references/sample2-video-manifest.json) records
paths, durations, hashes and review status.

## Evidence boundary

All 31 recordings received an eight-frame overview review (248 frames).
Selected full-resolution frames and machine transcript passages were examined
for the features below. Local machine transcription completed for all 31 clips.
This is a feature survey, not a frame-by-frame acceptance
review of every operation. Machine transcripts contain incorrect numbers and
domain terms; exact dimensions below were read from the picture.

The recordings alternate between **Joist Modeler**, **our earlier Joist Detailer
preview**, and an external PDF viewer. Feedback about our preview is not evidence
that the legacy app has a defect. PDF measurement is not evidence of a built-in
PDF import feature. `[S2V01-sample2@0:28]` `[S2V08-sample2@3:33]`
`[S2V25-sample2@0:42]`

In the table, **observed** means visible in the reviewed frames; **stated** means
the narrator requests or describes the behavior. Delivery/status columns describe
our implementation. They do not assert that all legacy behavior has been copied.

Current status includes [V13 detailing tools](22-detailing-tools.md). The V8 verification section below remains the historical V8 record.

## Feature inventory

| Feature | Recording evidence | Our status / next work |
|---|---|---|
| Compact axis-only table, opened from a grid | **Observed/stated:** X/Y tables separate Name, Spacing, Running, Start, End, Length, bubble side and display state; double-click behavior is requested for our preview. `[S2V01-sample2@1:59]` `[S2V03-sample2@0:36]` | **V8:** dedicated editable X/Y table; running coordinates and extents edit atomically. Spacing/Length recalculate on Apply. Keep-spacing propagation is deferred. |
| Grid size and text follow zoom | **Observed/stated:** comparison of bubble/text size in the two apps. `[S2V01-sample2@0:28]` | **V8:** model-scaled bubbles by default; screen-fixed display remains selectable. Exact legacy size has not been recovered. |
| Stretch drawn grid ends | **Stated/observed:** Ctrl+Shift drag changes the drawn extent, reducing clutter. `[S2V01-sample2@1:07]` `[S2V06-sample2@2:08]` | **V8:** drag one end, with snap, preview, Esc cancellation and one-step undo. The measured axis coordinate remains fixed. |
| Offset from a right-click menu; non-integer names | **Observed/stated:** offset workflow and names such as 1.9 and 2.9; letter axes also appear. `[S2V01-sample2@3:17]` `[S2V02-sample2@0:21]` `[S2V04-sample2@1:24]` | **V8:** right-click offset; literal name for one axis, A–Z runs, and existing numeric runs. No inferred alphabet-skipping or AA rollover. |
| Move bubbles independently with leader jogs | **Observed/stated:** close bubbles are separated using Edit Axis Bubbles and Ctrl+Shift drag. The example assigns F4 in user preferences. `[S2V02-sample2@0:33]` `[S2V02-sample2@0:50]` `[S2V02-sample2@1:52]` | **V8:** F4 editing mode, jogged leaders, per-end persistent offsets, reset and undo. F4 is our fixed shortcut; configurable key mapping is deferred. |
| Dimension selected grid ranges and overall spans | **Observed/stated:** choose first/last axes, dimension intervening spaces, then add an overall span; the narrator specifically rejects always dimensioning every axis. `[S2V04-sample2@0:30]` `[S2V14-sample2@0:45]` `[S2V14-sample2@1:13]` | **V8:** first/last two-click chain, one transaction, stable axis references. Existing two-axis dimension gives the overall span. The recorded drag gesture is not implemented. |
| Align dimensions and grid ends; move labels | **Observed/stated:** selection/alignment and last-selected reference; label-position mode. `[S2V03-sample2@2:12]` `[S2V04-sample2@0:46]` `[S2V02-sample2@3:40]` | Existing dimension-label dragging; V8 rotates vertical dimension text. V9 adds box selection; V12 adds explicit-reference grid end/dimension alignment and numeric joist-label offsets. V13 adds F2 member-label dragging. |
| Place columns repeatedly at grid crossings | **Observed/stated:** click intersections, automatic C1/C2 names, continue placement. `[S2V06-sample2@3:33]` `[S2V08-sample2@3:04]` `[S2V08-sample2@4:21]` | **V8:** repeated click placement, exact intersection snap, unused C-number, duplicate-position guard, undo/reopen; Esc ends the tool. |
| Column section, rotation, mark/section display | **Observed/stated:** HSS properties, AISC autocomplete request, rotation and Elements to Display. `[S2V08-sample2@0:54]` `[S2V08-sample2@1:49]` `[S2V08-sample2@2:35]` | Existing individual section/rotation recording. V12 imports reviewed descriptive shapes and assigns sections. V13 adds mark/section/width display and rotated anchored labels; approved data and structural shape geometry remain. |
| Select many and update shared fields | **Observed/stated:** selected columns receive sections/rotation; later joists receive sections or notes together. `[S2V09-sample2@1:22]` `[S2V10-sample2@0:42]` `[S2V22-sample2@0:00]` `[S2V29-sample2@1:33]` | **V9:** Ctrl-click/box/table multi-selection and checked-field support/joist bulk updates, preserving unchecked fields and unselected instances; explicit note/template batch assignment. |
| Repeated beam drawing and automatic beam names | **Stated/observed:** draw from support to support, keep tool active until Esc, assign B1/B2, choose sections. `[S2V10-sample2@1:03]` `[S2V11-sample2@3:26]` `[S2V11-sample2@3:53]` | **V9:** repeated two-click beams, unused B-names, exact endpoint snaps and retained section/division defaults. V12 adds imported descriptive section selection; V13 adds explicit column-to-beam endpoint links. |
| Beam attachments and flange-width labels | **Observed:** left/right attachment options and flange-width fields; per-label Show Beam Width control. `[S2V11-sample2@0:42]` `[S2V11-sample2@4:16]` `[S2V13-sample2@0:18]` | General support/joist attachments exist. These beam/end/display semantics are not complete. |
| Free text, rotation, copy/paste and high/low annotations | **Observed/stated:** text editor, label duplication and high/low text. Narrator distinguishes drafting text from model properties. `[S2V12-sample2@2:50]` `[S2V12-sample2@3:05]` `[S2V24-sample2@0:00]` | V12 adds notes, text rotation and copy with exact offsets, separate from structural data. |
| Repeated joist placement from offsets | **Observed/stated:** offset a beam to a specified number of joists and spacing. `[S2V15-sample2@1:56]` `[S2V15-sample2@2:50]` | **V9:** exact count/spacing runs between parallel bearing supports and repetition from a placed joist. V13 adds beam-to-joist runs from explicit bearings/properties and exact move/copy offsets. Angled geometry remains. |
| Member/equidistant dimensions and designation bars | **Observed/stated:** repeated-member dimensions and a group label combining designation and quantity. `[S2V15-sample2@0:54]` `[S2V17-sample2@0:42]` | V12 adds linked exact joist dimension chains and group bars. V13 adds linked support dimension chains. |
| SJI designation checks and bridging-point hints | **Observed/stated:** designation entry, bridging-point dots, and explicit retention of a nonstandard designation without those dots. `[S2V16-sample2@0:42]` `[S2V16-sample2@1:25]` `[S2V16-sample2@2:16]` | V12 adds imported exact-span uniform TL/LL checks, candidates and nonstandard retention. Approved tables and full design/bridging rules remain required. |
| Horizontal, uplift and X bridging | **Observed:** category, top/bottom, material/type and division controls; repeated settings and type picker. `[S2V17-sample2@2:50]` `[S2V17-sample2@3:33]` `[S2V18-sample2@1:01]` | V12 adds manual category/material/quantity, schematic plan lines and schedules. V13 adds manual plane/division fields. Structural sizing, placement and top/bottom rules remain unconfirmed. |
| Smart section condition gallery and end templates | **Observed:** condition pictures, beam/column conditions, extension/clearance/bearing/hole/BCX fields and left/right assignment. `[S2V19-sample2@1:25]` `[S2V19-sample2@3:33]` `[S2V21-sample2@1:24]` | Existing revisioned manual end templates and assignments. V13 adds condition filtering and an original schematic gallery; approved derived values remain. |
| Support-dependent section choices | **Observed/stated:** beam-end and column-end pickers offer compatible conditions. `[S2V22-sample2@2:49]` `[S2V23-sample2@1:00]` | V13 implements user-defined support-kind applicability; current templates are not an engineering condition solver. |
| Section changes propagate into lengths and the editable list | **Observed/stated:** assignment updates extension/OAL/list; editing a shared section is described as changing assigned members. `[S2V21-sample2@1:31]` `[S2V22-sample2@1:32]` `[S2V23-sample2@2:12]` `[S2V24-sample2@0:53]` | Individual assignment updates BOM; **V9** adds explicit bulk reassignment to a current template. V13 adds opt-in follow-current propagation and revision impact previews. Fixed assignments and issued snapshots remain unchanged; exact legacy propagation policy remains Q41. |
| Different high/low roof and negative-extension conditions | **Observed/stated:** distinct templates and column-face examples. `[S2V23-sample2@1:14]` `[S2V24-sample2@3:16]` `[S2V25-sample2@2:50]` | Exact signed dimensions already supported. Example-specific seat/clearance/BCX values are not promoted into universal rules. |
| Equipment outlines, reference offsets and detail callouts | **Observed:** plan rectangles with tags/weights and reference-point placement; external PDF is used as a source. `[S2V27-sample2@2:08]` `[S2V27-sample2@2:50]` `[S2V27-sample2@3:33]` | V12 implements rectangle/tag/weight annotations. Q42 establishes annotation-only behavior; no automatic load distribution is inferred. |
| Project information and DWG transfer setup | **Observed:** General Information, directory/template DWG selection and transfer options. `[S2V28-sample2@0:40]` `[S2V28-sample2@2:41]` `[S2V28-sample2@4:01]` | Metadata exists. V11 writes native DWG with editable entities/layers and a scaled layout. Customer template and target AutoCAD reopen acceptance remain. See [V11](20-native-dwg-export.md). |
| Typed notes and multiple-member assignment | **Observed:** note-code library and update dialog. `[S2V29-sample2@0:18]` `[S2V29-sample2@1:33]` | **V9:** revisioned notes with explicit canvas/table bulk assignment, code removal or clear-all. |
| Automatic piece marking and editable list review | **Observed:** marking dialog, prefix/start/order controls, resulting J-marks, list review and another marking pass. `[S2V30-sample2@1:25]` `[S2V30-sample2@3:33]` `[S2V31-sample2@1:08]` `[S2V31-sample2@2:16]` | V10 implements exact modeled-property grouping, prefix/start/corner controls, scopes, preview and one-step marking undo. V12 adds conservative issue snapshots/reserved labels; exhaustive equality and final issue policy remain open; see the [V10 record](19-automatic-piece-marking.md). |
| Mark side, tie-joist labels and grouped piece-mark bars | **Observed/stated:** left/right mark side, TJ labels, a continuous-number option for TJ, and combined labels for equal joists. `[S2V30-sample2@0:39]` `[S2V30-sample2@2:08]` `[S2V30-sample2@2:37]` `[S2V30-sample2@3:56]` | V10 supports explicit manual tie classification and continuous/separate TJ numbers. V12 adds linked group bars and numeric label offsets. V13 adds start/mid/end anchors, rotation and F2 dragging. Automatic tie classification and exact legacy gesture parity remain pending. |
| Re-mark after a slope or note change | **Observed/stated:** a slope edit is tried then undone; different notes are assigned to previously equal joists, followed by Replace Existing Marks. `[S2V31-sample2@0:22]` `[S2V31-sample2@0:29]` `[S2V31-sample2@1:17]` `[S2V31-sample2@2:12]` `[S2V31-sample2@2:39]` | V10 accepts the temporary conflict, shows separate draft BOM rows, flags re-marking and blocks export until resolved. The 18-piece synthetic fixture reproduces the note split. V12 adds conservative issue archives and reserved marks as an implementation choice. |

Clip 27 explicitly calls equipment outlines **drafting/line work**, then describes
the points where a designer will consider concentrated loads. Annotation-only
behavior is the evidenced baseline; no automatic distribution calculation is
established. `[S2V27-sample2@0:10]` `[S2V27-sample2@2:30]`
`[S2V27-sample2@4:48]`

## V8: drawing setup increment

Implemented the axis table, scaled/jogged bubbles, extent dragging, context-menu
offsets, letter/literal naming, grid dimension chains and repeat column placement.
Their purpose is to let the team lay out a sample drawing with the
interactions requested in the recordings before adding the next model operations.

The new **? → Load Sample 2 grid study** fixture contains the visible X-axis
chain from `[S2V04-sample2@0:42]`:

| Axis | Spacing from previous | Running from axis 1 |
|---|---|---|
| 1 | — | 0′-0″ |
| 1.9 | 9′-4″ | 9′-4″ |
| 2 | 8″ | 10′-0″ |
| 2.9 | 16′-0″ | 26′-0″ |
| 3 | 2′-1″ | 28′-1″ |
| 3.6 | 12′-8″ | 40′-9″ |
| 3.9 | 9′-11″ | 50′-8″ |
| 4 | 2″ | 50′-10″ |
| 5 | 15′-6″ | 66′-4″ |

Running values are exact sums of the observed spaces. This is a **partial grid
study**, not the full engineered sample. Its grid extents, horizontal datum G,
dimension-line location and our default 24-inch model-space bubble diameter are
presentation choices. No unobserved columns, joists, loads or section rules are
invented in this fixture.

Verification: **111 core/workspace/export checks passed** and Release C#/XAML
compilation succeeded with zero warnings/errors on macOS. Tests include exact
chain values, one-step undo, invalid-operation rollback, letter/literal naming,
origin-relative table edits, bubble offsets, duplicate column positions and
backward-compatible JSON. The Windows capture harness now includes the axes
table, bubble movement and repeated-column mode. **Actual WPF execution and visual
comparison on Windows are pending.** See the [V8 exercise](15-windows-preview.md#v8-sample-2-drawing-setup-exercise).

## Next delivery order

1. V9 delivers multi-select/bulk update and repeated beams. Next: display/label
   controls and descriptive steel-section catalog integration after approved data is supplied.
2. V9 delivers repeated joist runs and explicit end-template/note bulk assignment.
   Next: general offset/conversion, member dimensions and designation bars.
3. V10 delivers drafting marking/re-marking and a reproducible before/after fixture.
   Next: Windows review, exhaustive engineering equality and issued-revision cases.
4. Bridging and support-specific end behavior, with approved SJI/reference data
   and normal/boundary/invalid worked examples.
5. V11 delivers native DWG pilot export and sample drawings. Next: target AutoCAD
   open/edit/save/reopen acceptance, customer DWG/Excel template fidelity and a
   complete sample-job acceptance run.

The remaining inputs are recorded in [open questions](06-open-questions.md).
They do not block the independent drafting work delivered in V8.

## Recording topic index

| Clips | Main review topics |
|---|---|
| 01–03 | Preview feedback, axis controls, bubble zoom/jogs, running versus spacing |
| 04–06 | Dimension chains, axis naming/extents, column placement |
| 07–09 | Column locations, properties, display choices, bulk section assignment |
| 10–13 | Repeated beams, attachments, high/low text and beam-width labels |
| 14–16 | Grid/member dimensions, repeated joists, designation/bridging feedback |
| 17–18 | Group designation bars and horizontal/uplift/X bridging |
| 19–23 | Smart sections, left/right assignment, beam/column conditions, BOM effects |
| 24–26 | High/low roof end details, signed extensions and bulk assignments |
| 27 | Equipment outlines, reference offsets and callouts |
| 28–29 | General information, CAD transfer, notes |
| 30–31 | Initial piece marking, list/property review and another marking pass |

This index summarizes the cited inventory above; full source paths and overview
timestamps remain in the manifest. More detailed review is required before
implementing the deferred engineering and revision behaviors.
