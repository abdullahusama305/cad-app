# V11 native DWG export and remaining work

Updated 2026-10-16. This is our implementation record, not an assertion of legacy
parity or approved structural design. Product scope is the [Phase 1 baseline](11-phase-1-requirements.md).

## Delivered

**File → Export → Native DWG drawing** and **File → Drawings transfer to CAD
software** open the export dialog. Select a plan, the matching reference system,
DWG format, colors and designation-label preference. The preflight shows included
and omitted quantities and any marking or sheet-fit problems. The optional open
checkbox launches the saved file through its Windows file association.

The legacy transfer workflow exposes directory/template selection and transfer
options. `[S2V28-sample2@0:40]` `[S2V28-sample2@2:41]` `[S2V28-sample2@4:01]`
V11's dialog and drawing structure are implementation choices. Customer template
import and exact transfer-dialog parity are not implemented.

| Export content | V11 behavior |
|---|---|
| File | Genuine binary DWG, default AutoCAD 2013 format (AC1027); selectable 2018 format (AC1032). No converter or AutoCAD installation is required to write it. |
| Scope | One plan plus one optional grid reference system per file. Separate plans retain their original coordinates. The selected grid is explicit because the model has no authoritative grid-to-plan association. |
| Units | Full-size model geometry in inches, architectural display. Decimal project data remains unchanged; only the DWG adapter converts to the format's floating-point coordinates. |
| Supports | Beams as reference centerlines with name/section labels; walls as centerlines and actual thickness boundaries; columns as rotated schematic symbols, without invented section dimensions. |
| Joists | Resolved bearing-to-bearing reference lines, piece marks and optional designation text. These are not fabrication outlines or calculated sloped cut lengths. |
| Grids | Axis geometry, bubbles and jog leaders. V11 choice: Hidden exports dashed; Invisible omits the axis and its bubbles. Dimensions referencing suppressed axes remain. Confirm production state semantics under Q37. |
| Dimensions | Editable native linear dimensions with architectural style, measured geometry and moved text. Dimension graphics are included. They are not associated with exported grid lines: moving a grid in AutoCAD requires updating its dimensions there. |
| Layers | Project names, colors and lineweights. Continuous, Hidden, Center and Dashed patterns. Unknown patterns fall back to Continuous with a warning; nonstandard lineweights use the nearest supported weight with a warning. |
| Sheet | Configured size/orientation, simple original border/header and locked viewport at the configured scale. Default: 36×24 inches, 1:96. Media dimensions are stored in millimeters with inch paper coordinates. No customer title block or printer configuration is embedded. |
| Review | Unplaced joists, temporary/stale/conflicting marks and layout clipping block ordinary export. Explicit Draft export permits these, labels the sheet and reports omissions. A drawing with no geometry is refused. |
| Integrity | Write to a sibling temporary file; verify header, units and entity counts by reading it back; replace the destination only after success. Source model/history is not modified. Invalid exports preserve an existing file. |
| Traceability | Core model entities carry source GUID/kind XData under JOIST_DETAILER. This is identification metadata, not a synchronization mechanism. |

Coordinates beyond 100,000,000 inches and zero-length grid dimensions are rejected.
Architectural display precision beyond 1/256 inch produces a warning and is capped;
model coordinates are not rounded. The viewport fit check includes annotations.
Change sheet or scale in Drawing Parameters if the drawing does not fit. A Draft
export keeps complete model geometry even when the paper viewport clips.

The current drawing does not include member dimension strings, grouped mark bars,
bridging, girder design, printed note/end-detail schedules, equipment/openings,
customer blocks, DWG import or AutoCAD-to-BOM synchronization. Existing `.joist.json`
files remain the source of truth. SJI designation validation is still unavailable.

## Files for immediate AutoCAD review

The Windows ZIP contains `Sample-DWG` with these files; they are also in
`outputs/dwg-v11` and the separate `dist/JoistDetailer-DWG-Samples-v11.zip`.

| DWG | Expected checks |
|---|---|
| cad-interaction-demo.dwg | 2 joist lines, 5 supports, 5 exported axes, 3 native grid dimensions; first beam is 600 inches long. One invisible axis is suppressed, while its dimension remains. Synthetic CAD fixture. |
| cad-interaction-demo-2018.dwg | Same CAD fixture in AC1032 / 2018 format for comparison. The other samples use AC1027 / 2013 format. |
| sample2-grid-study.dwg | 10 axes, 8 native chain dimensions totaling 796 inches (66′-4″). Drawing-setup study; not a completed engineered job. |
| marking-workflow-demo.dwg | Synthetic geometry: 18 joists in 8 groups, J1=2, J2=3, TJ3=1, J4=5, J5=2, J6=2, J7=1, J8=2; 2 beams. Marks were generated from the V10 fixture before export. |

The grid-study total comes from the recorded setup, not an invented building:
`[S2V04-sample2@0:42]`.
Charlotte's list sample has no supplied placements; V11 does not fabricate a
Charlotte drawing from its quantities. Use the placed demos for this review.

## AutoCAD acceptance procedure — still pending

1. Open `cad-interaction-demo.dwg` in the target AutoCAD. Record the product/version
   and any open/recovery/proxy/font warnings. Run `AUDIT` with repair disabled
   first and record errors. The file is from a third-party writer; an Autodesk
   provenance notice is distinct from a corrupt-file/recovery error.
2. In Model, use `ZOOM` → Extents. Check `INSUNITS` = 1 (inches), use `DIST` on the
   first beam (600 inches / 50 feet), and inspect layer/entity Properties.
3. Confirm joists/beams are LINE, labels are editable TEXT, grid annotations are
   native DIMENSION objects and bubbles are CIRCLE. Move one text label, edit a
   line endpoint, and stretch a dimension definition point. Regenerate and check
   its value. Do not expect moving a separate grid line to move the dimension.
4. Open Layout1. Inspect the locked viewport custom scale 0.0104166667 (1:96).
   Page Setup: select your printer/PDF device and actual 24×36-inch landscape
   media, plot Layout at 1:1. Confirm paper border, text and lineweights in preview.
   The export deliberately has no machine-specific PC3 device.
5. Save as a new DWG, close and reopen. Recheck geometry, dimensions and layout.
   Repeat with the eight-space grid study and marked 18-piece example. Keep the
   supplied originals for comparison.
6. On Windows run the new EXE, load the CAD demo, export from the menu and repeat
   the checks. Export a second copy in 2018 format if your AutoCAD supports it.
7. Load the marking demo. Export must be blocked until marking; apply marks and
   export successfully. Change one member's note/geometry; export must require
   re-marking or explicit Draft. Check the saved drawing and source BOM agree.

Send the AutoCAD version, AUDIT result, layout preview and edited/reopened drawing
back for review. This is acceptance evidence, not a prerequisite for using V11.
`Review-Windows-UI.cmd` additionally captures ready/blocked DWG dialogs, saves a
marked DWG and checks that export leaves the source project unchanged.

## Dependency and verification

The isolated export adapter uses pinned **ACadSharp 3.8.0**, MIT license:
[package](https://www.nuget.org/packages/ACadSharp/3.8.0),
[source tag](https://github.com/DomCR/ACadSharp/tree/v3.8.0).
The license ships in `ThirdParty`. No external SDK service, project upload,
conversion executable, commercial trial or machine-wide installation is required.

165 regression checks pass, including 14 DWG cases covering both formats,
geometry/layers/units, metadata, dimensions and edit/save/read-back, grid origin
and suppressed axes, Unicode, exact fractions, selected-plan isolation,
mark/placement safeguards, atomic failure behavior, paper scale/fit/settings and
a 600-member drawing spanning multiple file sections.
The Release solution compiles and the self-contained Windows x64 package publishes.
Windows UI execution and target AutoCAD open/edit/save/reopen remain unverified
on this macOS host. Library read-back is not Autodesk acceptance.

## Independent reader findings and compatibility fix

All four bundled DWGs were separately decoded by GNU LibreDWG 0.14, built locally
from its [official source](https://www.gnu.org/software/libredwg/). It returns
`SUCCESS 0x0` for each. `tools/check_dwg_samples.py` asserts model entity counts,
joist counts, dimension measurements, layer references, inch units, physical
paper size and locked viewport scale. Python independently verifies header CRCs
and repeated-header consistency. Results and complete diagnostics are retained
under `outputs/dwg-v11/validation`; the package includes `independent-checks.json`.
LibreDWG is a verification tool only, not an application dependency or shipped binary.

The reader initially detected an off-by-one section count in the pinned writer.
`DwgHeaderCompatibility` now checks both original header copies and their CRC,
validates the no-gap section structure, corrects that count and recomputes both
CRCs before read-back. It only operates on files just generated by our adapter;
unexpected formats/structures fail before the destination is replaced. The format
layout and mask derive from the MIT-licensed upstream
[DwgFileHeaderWriterAC18](https://github.com/DomCR/ACadSharp/blob/v3.8.0/src/ACadSharp/IO/DWG/DwgStreamWriters/DwgFileHeaderWriterAC18.cs)
and DwgCheckSumCalculator. Re-evaluate this compatibility helper when updating
the pinned package. The corrected section-count diagnostic is absent.

The independent reader still logs its unstable MATERIAL/MLEADERSTYLE/TABLESTYLE
class support, unimplemented table-style fields, and a SummaryInfo address
comparison for multi-page metadata. These are preserved in the report; this is
not a zero-warning or AutoCAD-certified result. A separate known SDK limitation
writes layout LIMMAX equal to LIMMIN. Paper media, extents, entity coordinates
and viewport scale were independently checked; V11 uses Plot Layout instead of
Plot Limits. If drafting limits matter in AutoCAD, set Layout1 LIMITS explicitly
to 0,0 and the sheet width,height. Customer template and actual AutoCAD review
remain necessary before production output is accepted.

## How much remains

**Planning estimate: roughly 55–60% of Phase 1 implementation is present;
40–45% remains.** This is a weighted engineering estimate, not a measured percentage
of production readiness or an approved construction release. Approximate weights
and implemented shares are recorded so the estimate can be revised honestly:

| Workstream | Share of Phase 1 effort | Approximate implemented share |
|---|---:|---:|
| Workspace, project model, persistence/recovery | 15% | 90% |
| Drawing interaction, grids, supports and placement | 20% | 75% |
| Engineering selection and end/detail rules | 25% | 20% (data foundations; SJI checks absent) |
| Marking and revisioned libraries | 10% | 75% |
| DWG and Excel deliverables | 15% | 70% (pilot exports; template/AutoCAD acceptance pending) |
| Windows qualification, packaging and full-job acceptance | 15% | 35% |

The weighted estimate is approximately 57%. Deck is Phase 2 and excluded;
including the complete joist-and-deck product would lower the completion estimate.
The agreed deck scope is not developed enough for an honest combined percentage.

Next work, in order:

1. Run this DWG/Windows pilot with the engineers; fix actual AutoCAD findings and
   integrate the customer's DWG title block and original Excel template (Q33/Q34).
2. Integrate approved SJI/AISC versions and load/span selection, plus normal,
   boundary and invalid worked cases. Complete approved end/slope/reference-length
   conventions; do not infer design rules from labels (Q30/Q35/Q40).
3. Complete agreed bridging/girder scope, remaining dimension/mark annotation
   tools, grid/member attachments, and issued-mark split/merge history
   (Q31/Q32/Q37/Q43). Equipment annotation tools also remain.
4. Rebuild one whole supplied job and reconcile every drawing/BOM quantity with
   the engineers, then test edge-case jobs, performance, recovery and supported
   Windows versions. Finish installer/signing and release qualification (Q36).

No additional permission is needed to continue software work. Engineer-approved
reference data, worked end cases and original DWG/XLSX templates are still needed
to finish the dependent engineering and output milestones.
