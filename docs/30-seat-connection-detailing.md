# V21 — Seat and connection detailing

Build 0.21.0, 2026-10-23. This is a Windows review build. These are new implementation choices and published-reference calculations, not claims that unobserved legacy behavior has been reproduced.

## Added workflow

- Record rectangular seat/plate length, width, optional thickness and actual bearing length at individual joist and girder ends. Unknown dimensions stay blank.
- Enter rectangular bolt patterns, round holes, longitudinal slots or transverse slots, bolt diameter/grade and shop/field installation. Local X runs from the outer seat end into the member; Y runs across the width from the chosen near side. The origin is independent at each physical end.
- Enter centered longitudinal fillet welds on the near, far or both sides, including leg, length per side, electrode and shop/field installation. The diagram marks the entered weld lines; it does not generate a certified AWS weld symbol.
- Store connection records in revisioned end templates. Following ends receive later revisions; bulk manual connection replacement detaches only the selected ends from templates.
- Apply or clear connection records on multiple selected joists and detailed girders with a preview and one undo. Other end properties are retained.
- Add linked local seat plans with native DWG arcs, slot sides, center marks and true measured dimensions. Geometry is actual size in inches; zoom to inspect small seats. Text stays upright. Seat-specific dimension styles keep text proportional to the local detail.
- Re-mark after changing connection properties. Separate records split piece identity. Reversal carries the connection and diagram to the same physical end. Mirror reflects Y across seat width and swaps near/far welds; rotation retains local geometry. Asymmetric mirrored template assignments detach rather than claiming to match the original template.
- Export Seat Connections, Bolt Holes, Seat Welds, Connection Quantities and Seat Depth References worksheets when relevant records exist. Template records are identified separately and excluded from hardware totals. Quantities count each recorded member end, including repeated identical pieces.

Geometry validation rejects holes touching/outside the rectangular outline, overlapping/touching patterns, holes narrower than the bolt, invalid counts, and nonpositive/oversize weld lengths. This is geometric validation; it does not enforce structural edge distances or bolt/weld capacities. Nuts, washers, weld volume, steel grade, seat capacity and support fit are not inferred. The older SH property remains separate because its exact engineering meaning is not established for every legacy condition.

## Published seat-depth references

Open Libraries → Engineering reference catalog, install the included SJI 2020 catalog if needed, select joists, then **Preview published seat-depth conditions**. Explicit numeric rise is required, including zero for a confirmed level member. The app previews every changed end and supports either preserving or replacing existing depths.

The published references are pinned to 2020, not represented as the currently governing project edition. Source pages were checked visually against the original PDFs.

1. [SJI 100-2020, Table 5.4-3, printed p.48](https://steeljoist.org/wp-content/uploads/2021/05/StandardSpecs_K_LH_DLH-Series_0820.pdf): special reaction position RP, measured from wall face or leading supported edge to the specified reaction location. K depth expression is `0.6 × (RP + 2.5)` inches. LH section numbers 02–17 use `0.6 × (RP + 4)`; LH 18–25 add 2.5 inches. Implementation retains the standard minimum of 2.5, 5 or 7.5 inches when that is greater than the expression. This maximum-with-standard rule is an explicit implementation assumption. The high end of a sloped member is excluded by the source. Known skew is also excluded as an implementation boundary. This implementation covers catalog K/LH designations, not automatic DLH or girder seat design.
2. [SJI COSP-2020, Table 2.2-2 note 2, printed p.177](https://steeljoist.org/wp-content/uploads/2021/05/COSP_K_LH_DLH-Series_Final_0820.pdf): standard nonextended K ends with 4-inch bearing condition. For `r = absolute rise / horizontal reference`, the high depth is `0.5 + 2.5 × sqrt(1 + r²) + 4 × r`, rounded upward to the next half inch. The low end is 2.5 inches. Implemented range is 3/8 through 6 inches per foot. The user must confirm the standard end condition; recorded extensions must be zero and known skew must be zero. No interpolation bridges the unsupported 1/4–3/8 range, and combined RP, extension or skew conditions require a supplied detail.

These depths describe limited published manufacturing conditions. Actual requirements may differ. They do not resolve connection strength, bearing length, top-chord extension clearance, seat thickness, chord/web fabrication or a manufacturer's special geometry.

Each applied depth stores its rule, RP, source and input fingerprint. A relevant change retains the depth but labels the reference **STALE** in geometry preview, linked detail and workbook. Manual depth replacement clears the provenance. Reapply the appropriate preview after reviewing changed inputs. Audit metadata alone does not create a different piece mark.

## Windows exercise

1. Extract the whole `dist/JoistDetailer-Windows-CAD-v21.zip`. Double-click `windows-cad-preview-v21/JoistDetailer.exe` on x64 Windows. Keep Samples and ThirdParty beside it. If launch fails, inspect `%LOCALAPPDATA%\JoistDetailer\startup-error.log`.
2. Choose **? → Load V21 seat and connection demo**. It contains four synthetic joists, one detailed girder, eight connection ends and four local diagrams. Dimensions, grades and electrodes are test data, not a connection recommendation.
3. Edit a joist's start/end with **Seat / connection**. Change a slot's orientation and inspect its diagram. Check geometry, accept, re-mark, save and reopen.
4. Select several joists or a detailed girder; use **Tools → Seat / connection details**. Preview a start/end replacement. Undo/redo and confirm the original end depth/extension remains.
5. Use **Tools → Seat connection diagram** to pick a member and start/end with entered details. A linked diagram must be removed before clearing its source connection.
6. Open the published depth preview for a level K joist with RP 5 inches: the reference result is 4.5 inches. For the synthetic 20-inch rise over 480 inches, standard nonextended K depths are 2.5 at the start and 3.5 at the end. Change rise and check the stale notice before reapplying.
7. Reverse or mirror an assembly, inspect the chosen end, hole pattern and weld side, then re-mark. Export DWG and Excel.
8. Open `Sample-DWG/connection-workflow-demo.dwg` in your AutoCAD version. Zoom to the local diagrams, measure 8 × 6-inch seat outlines, inspect round/slot arcs and dimension text, AUDIT, edit, save and reopen. Compare the 19-sheet workbook, especially 32 bolts and 32 inches of entered weld.
9. Run `Review-Windows-UI.cmd` to capture the existing suite plus V21 stages 77–80. Exercise keyboard focus, scrolling and 100%/150% display scaling manually.

## Verification and boundaries

390 regression checks pass, including slot/bounds validation, template revision following, bulk atomicity, undo, marks, reversal/mirror, schema round trips, all 13 published K slope chart entries, reference exclusions and DWG/XLSX output. Independent LibreDWG/openpyxl checks and decoded geometry renders are included with the package. Those renders are not WPF screenshots or AutoCAD acceptance evidence.

Schema 10 stores connections and depth provenance; V21 reads schemas 1–10. Older versions cannot read schema 10, so keep separate project copies.

Remaining engineering scope includes seat-angle/folded/skewed plate manufacture, combined slope/skew/RP/extension rules, weld/bolt strength and code edge distances, connection-to-support compatibility, complete chord/web design, and engineer/manufacturer validation of a full real project. Customer DWG/XLSX template fidelity, Windows/AutoCAD acceptance, performance qualification and signed installer work remain. Deck is still the separately scoped Phase 2.
