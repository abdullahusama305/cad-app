# V36 — connected detailing workflows

Updated 2026-11-02. This release implements four previously open drafting workflows. These are implementation choices within the user's authorization to use explicit assumptions, not recovered manufacturer algorithms or engineering sign-off.

## Evidence and implemented policy

| Area | Evidence | V36 behavior |
|---|---|---|
| Depth or Designation | The toolbar and contiguous quantity/designation bars are visible. [S2V17-sample2@0:42] [S2V17-sample2@1:10] | The property editor now offers designation, numeric depth or piece marks. Numeric mode uses published nominal depths, or the explicitly entered girder depth. Adjacent equal depths share a bar. Unknown depths display `DEPTH ?` separately; no digit-prefix inference. Numeric grouping is an explicit rebuild policy. |
| Design marks | The checkbox appears in the combined piecemarker, unchecked. Its mapping is not demonstrated. [S2V30-sample2@1:45] | Enter design labels through **Design marks…**, then select **Use design marks**. Every targeted member needs a label. Conflicting pieces cannot share a label, and joists/girders share a namespace. Retained scope and issued reservations apply. Unchanged issued pieces retain their labels. Preview/cancel does not change the drawing; Apply is one undo step. |
| Bridging and marking | Nine X types are visible; the narrator says the type helps in piece marking. [S2V18-sample2@1:01] [S2V18-sample2@1:12] | In **Drawing and links**, link the row to joists and select **Include linked attachments in piece marking**. Station, local side, adjacent bay, category, plane, type, material and quantity distinguish pieces. Tags, text height and symbol size do not. This conservative equality rule does not select hardware, welds, bolts or capacities. Legacy rows remain drawing-only until explicitly enabled. |
| Beam level propagation | Paired beam level fields are visible; their downstream joist behavior is not demonstrated. [S2V11-sample2@3:49] | Select joists → **Tools → Joist bearing elevations**. Enter both vertical offsets from each beam datum to the intended bearing datum, preview, then apply. The beam datum is linearly interpolated at each bearing station. Rise is right elevation minus left elevation. No beam depth or seat thickness is implicitly added. |

The original H/V bridging geometry, automatic bridging sizing/row placement, near/far beam symbols, special-load design, full condition formula semantics and fabrication rules remain unverified or outside these implemented policies. This release does not make those gaps disappear.

## Connected edits and persistence

- Changing a beam endpoint elevation, its referenced plan elevation, a bearing station or the joist end order updates the linked rise. Existing seat sizes are retained. Reversal swaps the two vertical offsets.
- Detach keeps the last numeric rise. Clearing placement also detaches; a checked manual slope update in the bulk editor detaches the affected links.
- A missing required elevation rejects the edit atomically. A descriptive slope such as `curved` must be resolved before linking. Endpoint interpolation is geometric; unsupported support categories are rejected rather than assigned a guessed datum.
- Joist Properties preserves the link and displays its calculated rise as read-only. Use the bearing-elevation dialog to change or detach it.
- Bridging changes invalidate automatic marks and issued-property checks. Old issued snapshots preserve their original identity; a changed piece cannot silently reuse its issued label.
- New optional fields promote saved projects to schema 22. Files without these fields preserve earlier schema and marking behavior. Copies retain explicit choices; plan copying remaps its own beam-level reference as before.

## Outputs and testing

The **? → Load connected detailing study** project contains three 24K10 joists, two beams, one linked X bridging row and a depth bar. It is synthetic and is not a structurally approved project.

| Expected result | Value |
|---|---|
| Assigned design marks | DJ1, DJ2, DJ3 |
| Left bearing elevations | 144, 159, 174 inches |
| Right bearing elevations | 144 inches each |
| Calculated rises | 0, −15, −30 inches |
| Numeric depth bar | `(3) 24"` |
| Bridging attachment counts | 1, 2, 1 |
| Joist print quantity | 3 |

Native DWG keeps editable geometry/text and includes `JD_JOIST_WORKFLOWS` metadata with design label, offsets, resolved elevations, rise, attachment count and identity fingerprints. The print BOM uses a recorded slope note when present, otherwise the known numeric slope in inches per foot. Unknown slopes remain blank-marked. Full attachment rows are in the **Bridging Attachments** worksheet. **Joist Bearing Levels** and **Design Marks** preserve the corresponding fields. The compact DWG metadata does not grow with every attachment row.

The Windows review harness includes captures 150–155 for this study and verifies cancellation leaves the project unchanged. It is compiled here but must execute on Windows to establish UI behavior. Independent DWG reads establish file structure; they do not establish AutoCAD plot or edit acceptance.

See [Phase 1 acceptance](41-phase-1-acceptance.md) for the remaining functional and external validation gates.
