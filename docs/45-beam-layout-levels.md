# V35 — Beam layouts, linked levels and drawn length

2026-11-02. Builds on V34. This release implements more of the recorded beam editor and keeps the model, drawing and workbook consistent. It does not complete the remaining engineering/video parity and Windows/AutoCAD acceptance work.

## Source and interpretation

The source beam dialog groups General, U orientation/HSS inversion, Shear stud(s), Attaches, paired Positions/Level selectors and Drawn Length above OK/Cancel. The Calculate control and 100% field are visible, but their algorithms are not demonstrated in the reviewed sequence. [S2V11-sample2@3:15]

After entering W14x22, the source shows gauge **2 3/4 inches** and flange width **5 inches**, matching the bundled cited AISC dimension record used here. [S2V11-sample2@3:49]

The new dialog follows those groups, with side-by-side general/orientation and left/right position fields. Rebuild additions include an explicit absolute/linked-level choice, calculated-layout explanation and validation messages. It is a compiled WPF layout; actual Windows rendering/pixel parity is unverified. The two reviewed source frames and hashes are in `research/reviews/v35`.

| Feature | Implemented behavior | Evidence boundary |
|---|---|---|
| Calculate studs | Fixed plan spacing, entered start/end clearances, preview of quantity/first/last stations; geometry edits recalculate the pattern. | Geometric rebuild policy. The source does not show its shear calculation or distribution algorithm. |
| Drawing symbols | Circle/cross at each visible calculated station, identical stations in native DWG; full count and station list in Excel. | Rebuild symbol. Symbol/tag text is retained as metadata; the original symbol gallery is not recovered. |
| Level links | Each beam endpoint can use an absolute elevation or a named drawing plan's elevation plus offset. Changes follow the level by stable ID; rename is safe. | Interpreted meaning of the visible Level fields. No automatic joist-slope or 3D structural model is implied. |
| Drawn Length | Greater than 0% through 100%, up to three decimal places, centered on the full segment. Centerline, width lines, symbols and single-click hit target use visible geometry. | Centering is an explicit rebuild choice. Attachment coordinates, stud count and joist lengths retain the full reference geometry. |
| Gauge | Blank override uses published `Gage` for the exact verified source record. Unknown remains unknown. | W14x22 matches the video and bundled AISC table. No guessed gauges. |
| Orientation width | HSS inversion uses published outside height; channel Top/Bottom uses published detailing depth. Explicit width overrides take precedence. | Project display rule; Near/Far still record a side without a recovered asymmetric channel symbol. |

## Geometric rules

For plan length `L`, start clearance `a`, far clearance `b` and positive spacing `s`, usable length is `L − a − b`. The first stud is at `a`; each next stud is exactly `s` farther, while its station is at most `L − b`. Quantity is `floor((L − a − b) / s) + 1`. Clearances must be nonnegative and their sum cannot exceed L. One stud is valid when usable length is zero. The bounded implementation rejects more than 10,000 stations per beam. No material, shear capacity, code spacing or end-clearance default is invented.

Architectural distances are stored exactly. Axis-aligned stations are exact; diagonal coordinates use the existing documented joist geometry precision. Display clipping does not change the full station list. Manual quantity/spacing still work, but they do not fabricate positions; switching back to manual keeps the last displayed quantity and spacing.

Level references persist as plan ID plus offset. A referenced level needs an elevation. Deleting it or clearing its elevation is blocked until the referencing ends are detached. Copying a plan remaps references to its own level to the copied plan, while references to other levels stay shared. Changing the selector preserves a known absolute elevation by adjusting the offset. Unknown absolute elevations become zero offset only when the user explicitly chooses a defined level.

New layout, level-link and drawn-length data require project schema 21. Older schemas remain readable and only promote when needed. V34-only fields still serialize as schema 20 when starting from a legacy schema. Invalid combined manual/calculated values reject atomically.

## Test in Windows

1. Install `JoistDetailer-Setup-v35.exe`, then **? → Load beam spacing and levels study**.
2. Open B1. Its full plan length is **10 feet**, spacing **12 inches**, clearances **6 inches** each, and total count **10**. The 80% drawn line runs from X = **12 to 108 inches**. Eight symbols are visible, but all ten studs remain in the schedule.
3. Choose **Calculate…**, edit spacing and clearances, and inspect the preview. **Use layout** changes only the local beam draft; **OK** applies the entire edit. Cancel either dialog to discard it. Try invalid spacing/clearances and 0% drawn length to check errors.
4. B1's left end follows Beam study at **12 feet**. Its right end follows High level at **15 feet**, with a **−6-inch offset**, so the resolved right elevation is **14 feet 6 inches**. Change High level's elevation to 16 feet; the right end becomes 15 feet 6 inches. Undo restores it. This changes beam elevation records, not attached joist slope inputs.
5. B2 is HSS10x6x5/8. Invert dimensions displays **10 inches** across the plan; clearing it displays **6 inches**. Both use the cited source dimensions. A width override supersedes the toggle.
6. Export Draft DWG and Excel. Inspect Beam Details, Beam Layout and Beam Stud Layout. Save/reopen the project; repeat with Undo/Redo and a copied plan.

The release also fixes the paired beam-properties path so that moving a free beam recalculates attached joist reference lengths, even when the project contains no grid/column links. The original preview could retain stale lengths in this case; the regression now checks a 30-foot span changing to 32 feet and undoing in one operation.

## Verification and remaining work

767 regression checks pass, including 23 beam workflow checks. 36 native DWGs pass independent LibreDWG decoding; eight workbooks pass independent checks. The V35 check decodes the shortened native lines and full-reference XData, eight visible stud positions, linked elevations, HSS width edges and unchanged joist spans. It reconciles all ten workbook stations and the three-joist print total. The new workbook sheets were rendered for inspection.

The Windows review harness includes captures through 149 plus calculated-quantity and invalid-percentage checks. It has not executed on this Mac. Installer payload extraction/reinstallation and file hashes are checked here; Windows launch, shortcuts, uninstall and AutoCAD open/edit/plot/save/reopen remain unverified.

Next implementation gaps include remaining design-mark/numeric-depth/bridging display behavior, unestablished source condition/fabrication algorithms, automatic engineering sizing and complete customer-project reproduction. Near/Far asymmetric rendering, the original stud-symbol catalog and automatic joist slope from beam elevations remain open. See the requirement-level [Phase 1 checklist](41-phase-1-acceptance.md).
