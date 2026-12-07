Joist Detailer V30 (0.30.0) — Windows x64 development build

EXTRACT THE ENTIRE ZIP, then run JoistDetailer.exe on Windows.
Keep every DLL, Samples and ThirdParty folder beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

NEW: Bridging Creation, dashed horizontal rows, dotted uplift rows, X symbols,
recorded nine-type picker, remembered creation settings, linked rows and grips.

1. Open ? > Load bridging drawing study.
2. Double-click a horizontal, uplift or X row. The compact dialog follows the
   recorded General, Type, Material and Orientation groups. For X, use the
   Type ... button. Type codes are descriptive; no connection design is inferred.
3. Tools > Bridging: pick or drag between two endpoints. Choose a material and
   category, then OK. The tool repeats with retained settings; Esc ends it.
   Cancelling leaves the project unchanged. Each accepted row has one undo step.
4. Expand Drawing and links for tag, quantity, text height, X half-height,
   Show tag and Link intervening joists. Materials, quantities and positions
   are entered explicitly. Automatic structural row/material sizing is absent.
5. Drag a selected free row's endpoints or midpoint. A linked row's midpoint
   moves its stations along the joists. The tag grip moves only its text;
   zoom in if grips overlap. Linked stations... edits or detaches anchors.
6. For linked creation, both endpoints must lie exactly on parallel joists,
   and the row must be horizontal or vertical. Free angled rows also work.
7. Save/reopen, undo/redo and export DWG/XLSX. Open Sample-DWG/bridging in AutoCAD
   and check patterns, X geometry, label rotation, layer visibility and plotting.
   Bridging Schedule records type, material, quantity, plane, links and stations.

H category and V-orientation are visible but disabled; their detailed behavior
is not established. Codes 001-009 do not change joist marks or structural sizing.
Legacy unstyled bridging stays unchanged until explicitly edited/converted.
New drawing styles save as schema 16; transfer profiles stay format 2.

V29 text editing/copy-paste/designation bars, V28 pages/xrefs and earlier tools
are retained. Gridlines retain the shared video-style long/short dash pattern.
Sample-DWG contains 26 independently checked DWGs. Preserve its References
subfolders beside host drawings. All study projects are synthetic examples.

Guide and remaining-work estimate: docs/39-bridging-creation.md.
Feature inventory: docs/33-sample2-feature-audit.md.
Reviewed frames: research/reviews/v30/review-index.json.
571 regression checks pass; 26 DWGs and 2 workbooks have independent checks.
See Verification and package-manifest.json. The ACadSharp native ATTRIB patch
and MIT notices are retained. LibreDWG is used locally for checks, not shipped.

Windows UI/input/clipboard/DPI and actual AutoCAD acceptance have NOT run on
this Mac. Review-Windows-UI.cmd prepares captures through 118; manual target
testing is still needed. Review-AutoCAD.ps1 audits copies of the drawings.
This is an unsigned development build. About 70-75% of Phase 1 is implemented;
engineering/fabrication rules, remaining visual/workflow gaps, customer output
and release acceptance dominate the rest. Deck Phase 2 is additional.
