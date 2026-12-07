# Current Windows review package: V23

Use `dist/JoistDetailer-Windows-CAD-v23.zip` and the [V23 property and acceptance guide](32-reference-properties-and-acceptance.md). Extract the complete folder and launch `JoistDetailer.exe` on x64 Windows. The package includes the .NET runtime. Development and independent export verification run on the Mac; Windows/AutoCAD are needed for target-application acceptance. Earlier notes below are historical.

# Windows development preview

V18 native WPF **drawing, detailing, reference-check and DWG-export review build**, not yet the complete CAD editor or Phase 1 release.
C#/XAML compiles on macOS; Windows execution, visual layout and keyboard behavior
still need a Windows smoke test. Native DWG export is implemented; AutoCAD acceptance remains pending. Excel export is
functional but its final template fidelity is pending an original workbook.

## Run

Use x64 Windows. Extract the entire self-contained preview ZIP, then open
`JoistDetailer.exe`. Keep the `Samples` folder beside it. The packaged preview
includes the .NET 10 Windows Desktop runtime; it is not an installer or signed release.
Current package: `dist/JoistDetailer-Windows-CAD-v23.zip`.
Windows executables do not run directly on macOS. If startup fails on Windows,
check `%LOCALAPPDATA%\JoistDetailer\startup-error.log`.

From the repository on Windows:

```powershell
dotnet run --project src/JoistDetailer.Desktop
```

## V18 canvas detailing exercise

Choose **? → Load V18 canvas detailing demo**. Follow the [V18 guide](27-canvas-detailing.md)
for click placement, member snaps, Alt free points, repeat, grip editing, cancel
and undo. Use Tools → Detail annotations → Place on drawing.

## V17 detail annotations exercise

Choose **? → Load V17 detail annotation demo** and follow the
[V17 guide](26-detail-annotations.md). Test linked/free leaders, detail/sheet
bubbles, point dimensions, joist end diagrams and the 13-sheet workbook. Check
native dimension text before/after AutoCAD REGEN. Schema 7 reads older projects.

## V16 girder detailing exercise

Start with **? → Load V16 girder demo**. Follow the
[V16 guide](25-girder-detailing.md) for girder end/panel records, marking, issued
labels, live diagrams, schedules and the 12-sheet workbook. Schema 6 stores
these details and reads older schemas. Values in the demo are synthetic.

## V15 assembly and bridging exercise

Start with **? → Load V15 assembly demo**. Follow the
[V15 guide](24-assemblies-and-linked-bridging.md) to test rotation/mirroring, end
reversal and repeated linked bridging rows. The demo contains 36 joists and six
linked rows. Schema 5 stores anchors and reads older schemas. The Windows review
harness now includes the V18 placement/grip captures (63–67); execution on Windows remains pending.

## V14 deliverables exercise

Start with **? → Load V14 deliverables demo**. The [V14 guide](23-plans-schedules-packages.md)
covers two plans, independent grids, live schedules, bulk deletion and complete
drawing-package export. These new fields require schema 4; V14 reads older schemas.
The ZIP includes a ready-made Complete-Package folder for AutoCAD/Excel review.

## V13 detailing exercise

Start with **? → Load V13 detailing demo** and follow the [V13 test guide](22-detailing-tools.md).
The package includes native DWG samples and paired Excel/project files. New tools
cover move/copy previews, smart-section conditions/revisions, column links, F2
labels, beam dimensions and manual bridging plane/division. Projects using these
fields save as schema 3; older builds reject them.

## First review exercise

The drawing now fills the main window. Use **? → Load CAD demo** to see grids,
supports and placed joists together; **? → Load Charlotte sample** opens the
observed list data. Charlotte's unrecorded placements are not inferred.

| Work | Menu |
|---|---|
| Axis table, X/Y tabs | Display → Axes, or double-click an axis |
| Reference systems / grid dimensions | Display → Reference systems and dimensions |
| Joist properties table | Edit → Editable Joist List |
| Project header and dates | Preferences → General Information, or Ctrl+I |
| CAD settings | Preferences → Drawing Parameters |
| Notes / end templates | Libraries → Notes / End-detail template table / Smart sections gallery |
| Supports and attachments | Display → Supports and placements |
| BOM / Excel | File → List → Joists / File → Export → Excel joist list |
| Native DWG | File → Export → Native DWG drawing, or File → Drawings transfer to CAD software |
| Automatic marks / re-marking | Tools → Joist piece marker / Update → Re-mark joists |
| Autosave preferences | Preferences → User → General Preferences |

Run **Review-Windows-UI.cmd** from beside the EXE to capture actual WPF windows
and run the included layout/selection/offset checks. The command opens a new
results folder containing PNGs and `review-results.json`. A zero exit code means
the harness checks passed; it does not establish visual equality with the
videos. Compare captures with the [frame record](16-ui-frame-parity.md).

The main window should have ten menus, two compact toolbar rows and a black
canvas. Lists should open as floating windows and reopen after being closed.
Check 100% and 150% Windows display scaling; dialogs should remain readable and
their OK/Cancel actions reachable. This Windows exercise is still pending.

## V12 workflow exercise

Use **? → Load V12 workflow demo** and follow the [V12 test steps](21-completion-workflows.md).
The sample includes grid attachments, member dimensions, a group bar, equipment,
an opening, manual bridging and a revision cloud. Tools opens drawing issues,
annotations, grid links, alignment and label offsets; Libraries imports reference
data. Joist Properties has a Loads and reference checks tab.

## V11 native DWG exercise

See the [DWG export/AutoCAD checklist](20-native-dwg-export.md). Open the supplied
`Sample-DWG` drawings directly in AutoCAD, or load the CAD demo and export from
File. Default format is 2013; choose 2018 when appropriate. The model is in inches
and the default layout is 24×36 at 1:96. Preflight blocks pending marks, omitted
unplaced joists and sheet clipping unless Draft is explicitly enabled.

## V10 marking exercise

Use **? → Load marking workflow demo** and follow the [V10 exercise](19-automatic-piece-marking.md#reproducible-windows-exercise).
Expect 18 pieces in eight groups initially; assigning different notes to the two
J1 pieces and re-marking produces nine groups. Orange marks with `*` and list
status mean marking is pending. Excel rejects pending marks.

310 regression checks pass. The compiled Windows harness includes marking
preview, changed-note conflict, re-marking, quantities, undo and DWG export dialogs/output. Windows execution
remains pending. Use V13 for the new detailing tools. These fields require schema 3; older
versions reject them instead of losing fields. V13 also reads schemas 1 and 2.

## V9 bulk editing and repeated placement exercise

See the [V9 behavior and limits](18-bulk-editing-and-repeated-placement.md).
Start with **? → Load CAD demo** for these checks:

1. Ctrl+click C1 and C2, or select both rows in **Display → Supports and
   placements**. Both columns should remain highlighted. Open **Update → Selected
   elements…** or press Ctrl+E. Verify the two names in the selection table.
2. Check **Column rotation**, enter `90`, then Apply. Both columns change; beams
   and joists do not. The two columns remain selected. One Undo restores their
   previous rotations; Redo reapplies both. Unchecked fields must remain unchanged.
3. Drag a box from empty canvas space. Left-to-right selects members completely
   inside; right-to-left includes crossing members. Ctrl+drag adds to the current
   selection. Ctrl+click toggles one member. Esc cancels an unfinished selection.
   Switching plan/list filter clears selection. Check Ctrl/Shift row selection too.
4. Choose **Tools → Draw repeated beams…**. Enter section `W14X22`, division `1`.
   Click two different points, then another start/end pair. Expect unused B3/B4
   names in the unchanged demo. The tool stays active; a dashed preview follows
   the second endpoint. One Undo removes one completed beam. Esc before the second
   click leaves no partial beam. Duplicate endpoints in either direction reject.
5. Return to a fresh CAD demo. Choose **Tools → Joist run by support names…**.
   Select B1 and B2, new properties, designation `24K10`, first coordinate `50"`,
   spacing `50"` (4′-2″), count `2`, Positive, temporary prefix `P`. Preview must
   show positions X=50″ and X=100″, with 20′-0″ reference length. Apply: expect P1/P2,
   four total joists and both new members selected. One Undo removes both.
6. Repeat the run using the joist toolbar: click B1 then B2; enter the same values.
   Count `3` should reject because the third position coincides with existing JD1
   at X=150″. Count `2` is valid. A first coordinate or final position beyond B1/B2
   must reject the entire run, leaving both the drawing and undo history intact.
7. Select JD1 alone and choose **Tools → Repeat selected joist…**. With the default
   saved 50″ spacing, the proposed first coordinate is X=200″. Set count `2`:
   X=200″/250″ should copy JD1's designation, left template and notes, with distinct
   temporary marks. The source JD1 remains unchanged. Review the copied properties.
8. Select P1/P2 and open Update Elements. Assign a current left end template and a
   compatible note. Their properties and BOM should update together; one Undo
   restores both. A manual extension edit clears only that end's template
   reference. Selecting both a template and manual extension for one end rejects.
9. Load Charlotte. Select one instance of shared mark J1 and change its designation.
   V10 retains J1 as a conflicting draft mark and flags re-marking. Undo restores it.
   Explicit temporary marks remain available; they also need marking before export.
10. Save/reopen. Run positions, selected property changes, template/note revisions
    and quantities must persist. In a run joist's placement editor, exact distance
    fields must retain the stations. Use V10 to edit these files; older builds do
    not understand the added exact-distance field.

Run **Review-Windows-UI.cmd** for screenshots and the compiled selection/mode/undo
harness. Check both 100% and 150% display scaling. The actual pointer/keyboard and
visual review remains pending on Windows.

## V8 Sample 2 drawing setup exercise

The [feature catalog](17-sample-2-features.md) records the source observations and
the scope of that increment. These controls remain available in V10:

1. Use **? → Load Sample 2 grid study**. Expect nine vertical axes, a horizontal
   datum G and eight yellow dimension spaces. The total is **66′-4″**; axis 2 is
   at **10′-0″**, **8″** beyond 1.9. This is a partial study, not the complete job.
2. Double-click a grid. The compact **Axes** window should contain X/Y tabs and
   Name, Spacing, Running, Start, End, Length, Side and State columns. Edit Running
   for axis 2 to `10'-1"`, Apply: spacing becomes 9″ and the adjacent dimensions
   update. Other axes remain fixed. Close and Undo to restore 10′-0″. Spacing and
   Length refresh on Apply; unapplied edits are discarded when closing.
3. In Select mode, hold **Ctrl+Shift** and drag an axis end. Only that drawn end
   should stretch; running coordinate/dimension values must remain unchanged.
   Undo. Start another drag and press Esc before releasing: nothing is committed.
4. Press **F4**, then Ctrl+Shift+drag a crowded bubble sideways. A leader should
   connect it to the original axis. The measured coordinates must not change.
   Repeat on another end without re-entering the mode; F4 or Esc finishes.
   Undo/Redo, save/reopen and verify the bubble positions survive. Right-click
   an axis → **Reset bubble positions** restores its two offsets.
5. Wheel zoom and inspect the bubble/text scaling. **Display → Scale grid bubbles
   with zoom** switches to/from fixed screen size. This is a view preference for
   the current window; the default on launch is scaled.
6. Right-click horizontal G → **Offset…**. Set Auto Mark `H`, count 2 and any
   positive spacing, then click above G: H and I should appear. Undo once to remove
   the run. A single offset may use a literal label; multi-letter runs beyond Z
   are deliberately rejected. Name order and geometric side are independent.
7. Choose **Tools → Dimension chain**. Click vertical 1 and 5 at a different
   height from the existing dimensions. Expect eight new dimensions measuring
   all spaces between them. One Undo removes the whole chain. The existing
   single **Dimension** tool between 1 and 5 should measure 66′-4″ overall.
8. Choose **Tools → Place columns on drawing** (or the column toolbar command).
   Click G/1.9, then G/2: expect C1 at X=9′-4″, Y=0 and C2 at X=10′-0″, Y=0.
   Placement stays active until Esc. Clicking an occupied column point must be
   rejected without an extra column/history record. Double-click a column after
   leaving the tool to edit its section; the initial section is unassigned.
9. Save to a new project, close and reopen. Table edits, extents, bubble offsets,
   dimensions and columns should be intact. Old V7 project JSON should also open.

V9 adds repeated beams/joist runs, member multi-selection and bulk updates.
V10 adds drafting piece marking; V11 adds native DWG export. Member dimensions,
bridging and issued-mark revisions remain unfinished. AutoCAD review is pending.

## Existing property/BOM exercise

1. **Load Charlotte sample:** expect 91 joists, 18 marks, three plans. Fields are
   selected observations; end details/CAD placement are incomplete. Sample note
   revisions explicitly indicate pending review.
2. Filter `low_roof`: expect 37 physical rows. BOM remains labelled **All plans**
   and includes the entire project.
3. Edit one J1, change left extension `4 1/2"` to `5"`, keep J1: V10 accepts
   the draft edit, shows two conflicting J1 rows and refuses Excel export.
4. Edit the changed piece again and enter unused manual mark `TEST-J1`: expect
   19 marks / 91 joists and horizontal OAL `24'-10 1/4"` for the changed piece.
5. Undo the manual rename and extension edit separately; recover 18 marks / 91.
   Redo both; delete the changed member, then Undo: quantities return exactly.
6. Save to a new `.joist.json`, close/reopen; verify notes, optional end fields,
   signed dimensions and quantities. Sample loading creates an unsaved copy.
7. Check display scaling, tab navigation, dialog scrolling, bad dimensions,
   cancel, unsaved-change prompts and I/O errors on actual Windows. Record failures
   before calling the preview verified.

## Grid review exercise

1. Create a new project. The `Global` system already has perpendicular starter
   axes A1 and 1 at zero. Open Display → Axes and select the X Axes tab.
2. Edit X axis `A1`: Running `0"`, start `-22'-6 15/16"`, end
   `143'-3 7/16"`, bubbles Both, state Visible.
   Apply and close the axis table before working on the canvas.
3. Select A1 and choose Offset (or O from the canvas). Enter `31'`, count 1,
   Auto Mark `A2`, empty additional prefix/suffix, Ascending. Press OK, then
   click to the right of A1. A2 must show running and spacing `31'-0"`.
4. Continue from the last created axis with `15'-7 1/2"` (A3), `10'` (A4),
   `15'-7 1/2"` (A5), `9'-7 1/4"` (A6), then offset A6 by `25'-7 1/4"`,
   count 2, Auto Mark A7, clicking right after each OK. A7 running must be `107'-5 1/2"`; A8 must be
   `133'-0 3/4"`. These values correspond to selected readable G01/G03 examples.
5. Change A1 to No bubbles / Invisible. Confirm the table and preview keep these
   as distinct fields, then Undo/Redo and save/reopen. The preview uses an explicit
   development convention for states; V11 export-state choices are documented separately in the DWG record.
6. Try creating another `A1`: the edit must be rejected without changing the
   project or adding an undo record. Try a negative offset and verify its signed
   coordinate. Delete an axis and Undo.
7. Repeat an offset, but press Esc after OK: no axes should be created. Try
   descending names while clicking right: name order changes independently of
   coordinate direction. Use numeric-only Auto Mark `2` on Y axis 1. Below-zero
   generated numbers and duplicates should be rejected without partial creation.

Axis coordinate/extents are exact project dimensions. X axes have fixed X and
extend along Y; Y axes have fixed Y and extend along X. Changing a reference
system origin changes displayed running coordinates, while stored axis project
coordinates remain fixed. Grid-to-member attachment/movement is not implemented yet.

## CAD interaction review exercise

1. Choose **? → Load CAD demo**. Expect one reference system, six axes and three yellow
   dimensions. A1–A2 reads `31'-0"`; A2–A3 reads `15'-7 1/2"`; 1–2 reads `20'-0"`.
2. Place the pointer over a grid crossing. The green snap marker and status line
   must identify the intersection and exact X/Y coordinates. Move near a lone
   axis and confirm the axis snap replaces it.
3. Wheel in/out around the pointer. Pan with middle-mouse drag or Space+left drag,
   then choose **Zoom extents**. Change Show between All, XAxes, YAxes and
   VisibleOnly; the canvas changes while the project data remains intact.
4. Click an axis in the canvas and confirm the matching table row selects. Select
   a row and confirm the canvas highlight follows. Repeat with a dimension.
5. Choose **Dimension**, click A1, then A2. The new dimension must read `31'-0"`.
   Drag its label; release to commit a label shift using the saved project snap
   increment. Undo and Redo must move the label as one edit.
6. Edit A2 from `31'` to `32'`. Its attached A1–A2 dimension must become `32'-0"`.
   Undo must return both the axis and measurement. Deleting A2 warns that attached
   dimensions will also be deleted; one Undo restores both.
7. Save, close and reopen. Axes, dimensions, dimension-line coordinates and label
   shifts must be retained. Pan/zoom are view state and reset to extents.

## Supports, placement and Excel review exercise

1. Choose **? → Load CAD demo**, then open **Display → Supports and placements**. Select `plan_1`.
   Expect five supports and two placed joists. The preview must show beams, columns,
   the concrete wall and the two joists; table and preview selections must follow.
2. Edit beam `B2`, changing both Y coordinates from `20'` to `25'`. Both attached
   joist reference lengths must change from `20'-0"` to `25'-0"`, and the BOM must
   update in the same accepted edit. Undo must restore all three values.
3. Add/edit/delete an unattached support, then Undo/Redo. Deleting a support used
   by a joist must be rejected without changing the project.
4. Select either demo joist and choose **Place/edit selected…**. Change its two
   station percentages together and confirm the derived reference length remains
   exact. A skew placement is currently rejected because its approved length and
   rounding rule are still open.
5. Load the Charlotte sample and choose **Export Excel BOM…**. Open the saved
   `.xlsx` in Excel: expect 18 mark rows with numeric quantities totaling 91,
   **Note Library** and **End Detail Library** worksheets, frozen headers, filters
   and landscape print setup.
   The workbook itself identifies its layout as provisional pending the customer's
   original template.

## Settings, notes and recovery review exercise

1. Open **Preferences → Drawing Parameters**. Change the background and `JOISTS` layer colors,
   choose a different exact scale denominator, turn object snap off and change
   dimension precision. Apply, verify the two viewports update, then Undo/Redo and
   save/reopen. Use Display → Restore video colors when finished.
2. Choose **File → Save as Template…**, create a new project with **New from
   template…**, and confirm the new project is empty but retains its CAD settings.
3. Load the CAD demo and open **Notes library**. `N1` is assignable and `T1` is a
   typical list note that cannot be assigned to an individual joist. Create a new
   revision of `N1`; JD1 must retain revision `r1` until explicitly reassigned.
4. Create a new joist with its own mark, assign a current JoistOnly note, then
   export Excel. The BOM code and the current/historical definitions on the Note
   Library worksheet must agree. An assignment that would make one mark contain
   different properties must be rejected until the user supplies a different mark.
5. Open **Libraries → Smart Sections**. The `DEMO-BEAM` r1 values must be assigned to JD1 left,
   while its right end remains manual. Create r2 and confirm JD1 retains r1.
   Assign r2 to a new joist with its own mark, then clear its reference: the copied
   values remain and the status becomes None. Export Excel and verify current and
   historical revisions appear on **End Detail Library**.
6. Open **Preferences → User → General Preferences**, enable recovery with a one-minute test interval,
   edit the project and wait for a checkpoint. Terminate the app without saving,
   reopen it and accept the recovery prompt. The recovered project must be marked
   unsaved. A successful project save must remove the recovery.
7. Use Ctrl+I to edit the project name, parties and dates. Save/reopen and verify
   all fields, then check Undo/Redo. Grade/paint/loading basis are recorded inputs,
   not engineering calculations.
8. Verify Ctrl+N/O/S/I/Z/Y and double-middle-click zoom extents on actual Windows.

Designations remain unverified. Horizontal OAL adds reference length and signed
top extensions; sloped cut length/structural adequacy are not calculated. Explicit
marks are temporary pending the final automatic grouping/numbering rules.

## Developer checks

On this Mac, `tools/dotnet.sh` uses the local SDK/cache in `.tools`. A single-process
build avoids background build-server stalls observed in this sandbox:

```bash
bash tools/check_core.sh
bash tools/dotnet.sh build JoistDetailer.slnx --disable-build-servers -m:1 /p:UseSharedCompilation=false
```

The specs runner exits nonzero on failure. It currently runs 165
checks and uses the same Core, Export and Workspace assemblies as WPF. It does
not launch WPF or AutoCAD on macOS. Native DWG read-back is covered.

Rebuild the Windows preview with SDK and package access:

```powershell
dotnet publish src/JoistDetailer.Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/windows-cad-preview-v11
Copy-Item tools/review_windows.cmd dist/windows-cad-preview-v11/Review-Windows-UI.cmd
```

Regenerate the bundled sample after visually reviewing any benchmark changes:

```bash
bash tools/check_core.sh --write-sample samples/charlotte-observed.joist.json
```
