# V41 reference BOM and Notes Library review

Reviewed 2026-11-11. Requirement input: engineer feedback in attachment `5a1e7723-97cc-4871-84c1-451bca4ea1b3/Pasted text.txt`, the Bill of Material and Notes Library sections. The user clarified that **“Sample Project 3” means the supplied Complete Sample Project no.2 ZIP**. That is the confirmed project reference, not a missing input.

## Evidence actually inspected

This pass opened the following full-resolution source images, in addition to reading relevant transcript/help text. It does **not** claim continuous playback of all recordings or inspection of every frame.

| Evidence | Observed facts | Implementation consequence |
|---|---|---|
| [V05-intro@1:45] `frames/f0019_00h01m45s.png`; [V05-intro@1:48] `f0021_00h01m48s.png`; [V05-intro@1:58] `f0022_00h01m58s.png` | General Info and Canadian editable-list help; list preferences and units affect the list. | List export reads the saved General Info list defaults. Canadian help is not treated as the U.S. default layout. |
| [V05-intro@2:03] `frames/f0023_00h02m03s.png`; [V05-intro@2:04] `f0024_00h02m04s.png` | U.S. **Editable List**: General Notes above the grid; visible order Design, Qty, Mark, Designation, Slope, EXTL, C/C, EXTR, Type, FL, CL, Type, FR, CR. The horizontal scroll means these are not all its columns. Footer includes Total, Add Extra Joist and shop-order/revision controls. | Editable-list captions are distinguished from the supplied **printed** BOM. No claim that the two source views are identical or that offscreen values were recovered. |
| Supplied `CHARLOTTE, NC BILL OF MATERIAL.pdf`, page 2; full-size image `research/reviews/v34/charlotte-bom.png` | Printed table: six-row, three-column notes area; four sequence slots; QTY, MARK, TYPE, ELEV./SLOPE, EXTL, C/C OR CLEAR, EXTR, FL/TYPE, CL, FR/TYPE, CR, BDL, BDR, SHL, SHR, BCXL, BCXR, OAL, NOTES; 18 filled plus two blank rows; quantity total next to TOTAL. Plain ruled black table. | Normal Excel export and Windows list printing use this 23-column printed arrangement. FL/TYPE and FR/TYPE remain combined, as visibly printed; they are not relabeled as an invented seat-length calculation. |
| [V07-intro@1:09] `frames/f0020_00h01m09s.png` | Note Library is a compact editable grid with Notes, Description, Note type, Template notes… and Close. | New library dialog has these three columns and actions; no revision/state columns, revision buttons or implementation paragraph. |
| [V07-intro@1:36] `frames/f0021_00h01m36s.png`; [V07-intro@2:11] `frames/f0025_00h02m11s.png` | Six note types. Typical notes have description and type, no user-entered name; they print on the matching list without assignment. More than 16 notes are printed separately. Close updates the list; rows are edited/deleted in place. | Typical joist descriptions print automatically; an internal identifier preserves storage compatibility without appearing in the editor. Overflow uses a plain Notes worksheet. |
| [V07-intro@1:41] and [V07-intro@1:47] narration | Duplicate names/descriptions are rejected. | A library submission validates all rows before any transaction. Existing saved historical records are retained. |
| [V07-intro@1:58] `frames/f0024_00h01m58s.png` | Assigning Notes has Available/Assigned grids, Notes/Description, Add/Remove/Add All/Remove All and OK/Cancel. | Joist Properties replaces raw `CODE | revision` entry with a draft-only dual-list selection dialog. Exact internal revision references survive unchanged unless the user changes the selection. |

The supplied Charlotte BOM PDF was also reopened with pypdf: all four pages have a 1008 × 612-point media box (14 × 8.5-inch legal landscape), matching the clean workbook page setting and FlowDocument paper dimensions. The actual full-size BOM page image was visually rechecked after the table changes.

The source screenshots live under `research/sessions/V05-intro/` and `research/sessions/V07-intro/`; frame paths in the table are relative to the matching session. The Charlotte supplied PDF provides a printed acceptance reference alongside the confirmed Sample 2 recordings; it is not represented as Sample 2 geometry.

## Changes and deliberate compatibility

- `ExcelListExporter` now defaults to the plain reference presentation. It includes only the selected lists and necessary overflow notes. Project identity banners, engineering narratives, description/audit tabs, and an added project footer are omitted from this normal deliverable.
- `ExcelBomExporter` retains the explicit complete audit workbook, including note revisions, exact geometry, reference checks, and other detailed audit tables. Previously generated studies using that API keep their established tab order. This separation removes unsolicited information from the reference list without deleting project data.
- `ReferenceJoistList` shares printed heading/value/ordering/notes rules with the Windows `JoistLists` print path. The print path now uses one table, not unrelated split nine-/seven-column tables. Its FlowDocument explicitly uses Arial.
- The BOM summary tab uses the printed property headings/order. Its screen is a summary of marks; sequence batching is performed in the export/print path. It is **not claimed to reproduce every editable-list footer control** seen in the source video.
- Clean BOM/print designation text normalizes legacy case for display. Stored values and explicit audit data remain unchanged.
- Assigned notes resolve the exact saved revision; typical notes use current descriptions. Unknown end values remain `----`; entered zero and signed dimensions retain their meanings. Unresolved note text is not fabricated. The application still retains its engineering/marking checks before export.
- For a single division, the source-style sequence body slots remain `----`; combined multi-division exports retain actual sequence quantities. TOTAL has its own left-aligned cell span plus the empty ruled remainder. Normal lists have a minimum of 20 entry rows, with exact numeric quantities and cached SUM totals. Additional sequence groups use continuation tables. Notes wrap with content-sensitive heights. Arbitrarily long user-entered notes or large multi-page lists still require native Excel/Windows print acceptance.
- Source Arial appearance is an implementation choice following the engineer's consistency instruction; a raster video cannot identify the original font file.
- Note Library edits are a single undoable transaction. Old revisions are retained for prior issue snapshots; current joist/girder assignments follow changed text/name. Incompatible assigned-note type changes and deleting assigned definitions are rejected atomically. Unassigned removed rows become historical rather than erasing issue provenance.
- The obsolete Notes revision tab is hidden; Libraries → Notes Library opens the compact dialog. Template notes uses the rebuild's supported project-template JSON format. It does not claim to decode proprietary source template files.
- Joist Properties note selection is draft-only: Cancel leaves the joist unchanged. The library remains accessible from the main Libraries menu; the picker does not pretend to provide the source application's integrated library editing button inside the same modal window.

## Verification

`ReferenceBomAndNotesSpecs` contains 16 focused regression scenarios: clean default table and column order; selected quantities; signed/unknown/zero lengths; typical note behavior; 17-note overflow; six-sequence continuation; full audit retention; edited assignment propagation/history; reopen; no-op; duplicate rejection; assigned deletion/type atomicity; unnamed typical notes; historical removal; rename behavior (several scenarios combine related assertions).

The new `feedback-bom` sample writer emits four independent review artifacts:

1. `reference-joist-list.xlsx`: two marks, four pieces across three divisions, assigned and typical notes.
2. `selected-division.xlsx`: only division B, two pieces.
3. `separate-notes.xlsx`: seventeen typical notes and the corresponding plain Notes worksheet.
4. `charlotte-reference-list.xlsx`: all 18 supplied observed BOM rows and 91 pieces; this is a schedule fixture, not a claim of full project geometry replay.

`tools/check_reference_bom_feedback.py` independently reads raw OpenXML, checks fonts/styles/header order/footer/notes/quantities, and compares all Charlotte quantities, designations, lengths, end-detail values and note codes against `research/benchmarks/charlotte-observed.json`. The copied V41 Artifact Tool renderer has five additional preview ranges covering every changed reference workbook sheet. These checks must be run against the final generated fixtures; results and source hashes belong in `outputs/v41-verification/`.

At source freeze, one test expectation was corrected from `Notes` to the existing audit tab's actual name `Note Library`; the full audit exporter was unchanged. Parent-coordinated final build, regression, rendering and visual review results supersede this preparation note. Native Windows WPF layout/DPI and printer/Excel pagination are not executable on the current macOS host and remain explicit acceptance checks.


### Final generated workbook review

The coordinated run passed **1,413 regressions with zero failures**. The four final reference workbooks passed the raw-OpenXML checker, including all 18 Charlotte rows / 91 quantities and exact source end values/note codes. Four Artifact Tool workers passed quantity input-change/recalculate/restore checks and verified original workbook hashes unchanged. All five resulting views were opened and visually inspected: complete reference table, selected division, overflow table, separate Notes page and the Charlotte table. No clipping or unreadable headings/values were seen in these reviewed ranges. `outputs/v41-verification/engineer-feedback-visual-review.json` binds the actual workbook and preview hashes to this review.

One renderer limitation is explicit: the Charlotte sequence is stored as inline-string `01`, independently verified in the workbook XML, but Artifact Tool renders that header as `1`. The source workbook data was not rewritten. The Charlotte fixture also prints its stored assigned descriptions rather than inventing the original PDF’s unmodeled project-specific deflection-note policy. Native Excel pagination, Windows FlowDocument rendering and live printer output remain unrun.
