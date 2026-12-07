# V15 — assembly transforms and linked bridging

Implementation record, 2026-10-17. Windows build **0.15.0**.
This increment adds exact plan-editing and explicit detailing workflows. It does
not provide structural selection, capacity checks or a complete engineering release.

## Delivered behavior

| Tool | Behavior | Boundary |
|---|---|---|
| Rotate / mirror framing assembly | Rotate 90°, 180° or 270° counterclockwise; reflect across a vertical/horizontal pivot axis; apply an optional final X/Y translation. Move or copy with a before/apply workflow and one-step undo. | Exact decimal coordinates; no arbitrary-angle or sloped cut-length calculation. |
| Connected assemblies | Expand the selection through bearings, column links and member-linked annotations. Remap copied supports, joists, columns, dimensions, group bars and bridging. Copies receive temporary marks. | The expansion can include a whole connected framing network; review the counts. One plan per operation. Free annotations, schedules and grid geometry stay in place. |
| Grid-link choice | Grid-attached assemblies require the dialog's explicit detach option. Column links within the assembly remain linked with transformed offsets. | This moves the members independently of their original grids. The original assembly remains untouched when copying. |
| Collision / consistency checks | Reject coincident supports/joists, unplaced members, mixed plans, incomplete selections, stale previews and invalid resulting annotations. | Coincident-member detection is not a general clash or interference solver. |
| Reverse joist ends | Swap start/end bearings, left/right recorded values, template references and follow-current policies together. Adjust label anchors and bridging stations so their physical positions stay fixed. | Asymmetric recorded definitions require re-marking. This does not interpret or rewrite a free-text slope description. Archived issues remain fixed. |
| Linked bridging runs | Place repeated horizontal, cross or uplift bridging rows across selected parallel joists. Enter first station, repeat spacing, category, plane, material, division and scheduled quantity per row. | Run stations are measured from the first selected joist's start. Individual anchors account for reversed member directions. Quantity is entered, not calculated from top/bottom categories or material stock. No automatic engineering placement/sizing. |
| Linked row editor | Change individual stations and recorded metadata, preview changes, or detach to a free drafting line at its current position. Copy a row by an exact offset along its joists. | Linked rows must remain straight and transverse. Shortening a joist past a row rejects the entire edit. Perpendicular row copies require copying their assembly. |
| Live output | Canvas and native DWG use a line segment for every adjacent bay. Excel bridging/annotation sheets show current endpoints, linked marks and exact stations. Plan copies remap all anchors. Deletion previews include dependent rows. | Cross/uplift categories remain schematic plan rows, not fabricated diagonal/connection geometry. DWG handoff does not preserve application associativity. |
| Schema 5 | Stores per-joist bridging stations. Reads project schemas 1–4. | Older app versions reject schema 5. Save separate files when comparing releases. |

Each run is limited to 1,000 rows and 10,000 anchors; each assembly operation is
limited to 10,000 members. These are implementation limits, not engineering limits.
Text stays readable during reflection; label offset vectors follow the members.

## Evidence and implementation choices

The recordings show horizontal/uplift/X categories, top/bottom selection,
material/type and division controls `[S2V17-sample2@2:50]`
`[S2V17-sample2@3:33]` `[S2V18-sample2@1:01]`.
The linked-row representation, exact orthogonal transform tools, connected-selection
policy, end reversal and copy/deletion safeguards are our implementation choices.
They are not claims of identical legacy gestures or inferred structural rules.

## Windows test exercise

1. Extract the entire **JoistDetailer-Windows-CAD-v15.zip** on x64 Windows.
   Open `windows-cad-preview-v15/JoistDetailer.exe` with Samples/ThirdParty beside it.
   The runtime is included. The portable executable is unsigned.
2. Choose **? → Load V15 assembly demo**. It contains 36 synthetic joists in an
   original bay and a rotated copy, with six linked bridging rows, connected
   column/support geometry, dimensions, reversed ends and an earlier archived issue.
3. Select one joist. **Tools → Rotate / mirror framing assembly**: choose Mirror
   across vertical axis, pivot X/Y zero and final X translation `300'`. Keep Copy
   and Include connected enabled; allow grid detachment. Preview the affected bay,
   apply, inspect its dimensions and bridging, then Undo. Copies need re-marking
   before ordinary export. The supplied rotated copy already has assigned marks.
4. Select a joist and open **Tools → Reverse joist ends**. Preview and apply. Its
   start/end properties should exchange without moving its bridging points or
   physical end conditions. Inspect pending marks, then Undo.
5. Select parallel joists and open **Tools → Place linked bridging rows**. The
   dialog identifies the first selected joist used as the run reference. Enter
   a material specification and stations that lie inside every selected member.
   Preview before Apply. Top and bottom rows can occupy the same plan position.
6. **Tools → Annotations, member dimensions and group bars**: edit a linked row's
   stations, material/plane/division or explicit quantity; copy it along the joists;
   detach it to a free line. Deleting one of its joists must preview linked-row
   removal or reject an incomplete deletion. Undo restores the whole operation.
7. Open `Sample-DWG/assembly-workflow-demo.dwg` in AutoCAD and the paired workbook.
   Compare original and rotated framing, six linked rows with 17 bay segments each,
   one earlier manual bridging line, quantities and station lists. Run AUDIT,
   edit/save/reopen and plot the drawing in the target AutoCAD version.
8. Run **Review-Windows-UI.cmd** for 50 WPF captures and workflow checks. Review at
   100% and 150% display scaling. This Windows harness has not run on the Mac host.

For a Windows launch failure, check
`%LOCALAPPDATA%\JoistDetailer\startup-error.log`.

## Verification and DWG compatibility fix

The regression suite has **250 checks**. It covers inverse transforms with exact
fractions, source preservation, copied links, collision rejection, rollback,
reversed/mixed-direction anchors, schema migration, dependent deletion and DWG/XLSX
output. A boundary test exports all 128 UTF-16 title-length residues across a
256-byte DWG metadata page while preserving the original title and author.

The independent reader exposed an ACadSharp 3.8.0 section-writing edge case:
`DwgFileHeaderWriterAC18.AddSection` omits an all-zero trailing page but advertises
the original section length. `DwgWriter.writeSummaryInfo` ends with reserved zeros.
Our adapter adds a `JoistDetailerWriter` custom metadata property and, only when
needed, appends dots to that property's value so the final page includes nonzero
content. User title/subject/author/comments and drawing geometry remain intact.
This is separate from the existing header-count normalization.

Release logs and independent workbook/geometry/package checks are recorded under
`outputs/v15-verification/`. Independent DWG reads cover nine main samples, the two
complete-package drawings and 128 metadata-boundary samples. The geometry preview
is rendered from independent reader data; it is not a Windows or AutoCAD screenshot.
`dist/v15-package-verification.json` records archive and EXE hashes.

Windows launch/rendering, target AutoCAD acceptance, large-job performance and
engineer review remain unverified. Independent reader success is not AutoCAD certification.

## Remaining work

Approved production catalogs and worked end/slope/skew/bridging/girder rules;
complete structural shape and connection geometry; arbitrary-angle editing;
automatic bridging selection; final fabrication equality/rounding conventions;
customer DWG/XLSX templates; complete real-job acceptance; Windows/AutoCAD
qualification; installer/signing. Deck remains Phase 2. See the
[backlog](13-implementation-backlog.md) and [open questions](06-open-questions.md).
