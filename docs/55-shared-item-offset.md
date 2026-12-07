# V39 — Shared Item Offset and station-repeat correction

Implementation record, 2026-11-02. This completes the demonstrated parallel beam/joist offset entry path; it does not claim the unexercised radial/arc options.

## Evidence and supported scope

| Source | Observed/stated | Implemented behavior |
|---|---|---|
| Item Offset (Beams) [S2V15-sample2@1:59] | Observed count, distance and Offset to joist(s) checkbox | Compact count/distance/total and beam/joist target controls. The original source stays in place. |
| Beam-to-joist and beam copy [S2V15-sample2@1:56] [S2V15-sample2@2:08] | Stated conversion and same-kind offset | Beam copies retain their recorded properties; beam-to-joist conversion requires explicit bearing supports and joist properties. |
| Repeated joist count/spacing [S2V15-sample2@2:34] [S2V15-sample2@2:50] | Stated and demonstrated repeated placements | Count excludes the source. Copies start one entered spacing away, then repeat at that spacing. |
| Axis-to-construction offset [S2V18-sample2@0:15] | Observed and stated | Existing axis offset/side-pick workflow remains available. Construction-line offsets continue through their existing dialog. |

The [retained source frame and index](../research/reviews/v38/offset/review-index.json) establish the compact beam dialog and exercised target. Exact original default property selection and all disabled/unexercised conversion controls remain unknown.

## Workflow

1. Select a beam, placed joist, axis or construction line and press **O**. Beam/joist right-click menus also expose **Offset…**. A multiple-member selection asks for one reference; existing multi-object Move/copy remains available separately.
2. Enter Number of item(s) and Distance between items. For a beam, choose beam copies or Offset to joist(s). For a joist, the output remains joists.
3. For beam-to-joist conversion, choose start/end bearings and a property prototype, or enter the first joist's designation. A single geometrically matching bearing can be preselected; ambiguous bearings require a choice. New properties use zero extensions and unassigned end details, clearly displayed in the dialog.
4. Press OK and choose the side in the drawing. Dashed preview lines show the proposed direction and repeated positions. Esc or changing tools discards the pending placement. A failed side or out-of-range placement retains the source and permits another side or cancellation.
5. Accepted copies are one undo operation. Source geometry, existing axes and unrelated members stay unchanged. Invalid count/spacing, overlaps, missing bearings or stale project state reject before mutation.

The shared route delegates existing workspace copy/conversion operations. Joist copies retain their bearing support IDs and both signed normal offsets; endpoints must remain on the entered bearing lines. Axis-aligned conversion and translation retain the existing exact-coordinate restrictions. Angled bearing runs use explicit separate support stations instead of an invented perpendicular-support intersection rule.

## Repeat selected joist

The station-mode correction is a rebuild bug fix, not a newly inferred source algorithm. Previously the command copied the old run's first stations while updating an ignored project-coordinate field. It now starts from the selected joist's actual station on each bearing plus that bearing's signed step. Percentage attachments are converted to exact stations. Oppositely directed supports, different start/end steps and both normal offsets remain distinct.

Coordinate mode still starts at the selected joist's coordinate plus the signed spacing. A skew member cannot silently lose its separate end positions through this mode. Starting a fresh run with canvas bearing picks resets the entry mode to the picked project coordinate, avoiding stale station inputs; the dialog still permits choosing station mode explicitly.

## Verification

`ItemOffsetSpecs` covers route dispatch, directed side selection, exact preview coordinates/count, cancellation by discarded preview, delegated beam/joist conversion, unchanged source properties, preserved normal offsets, atomic undo, stale source and overlap/bounds rejection, coordinate repeat, separate station repeat, and percentage-to-station conversion. Windows mouse execution remains a separate acceptance check.

The Windows-only `RunUiReview` harness now captures all three Item Offset dialog states, the side preview, committed copies and a separate-station repeat. It calls the production Begin/Move/Pick handlers and their subscribed commit event to check centerline rejection, cancellation, tool-change cleanup, exact beam/joist coordinates, complete selection and atomic undo. It also checks F2 fallthrough using actual rendered grid-label bounds and captures the current catalog-enabled joist and drawing engineering review dialogs. These new WPF cases are authored but have not been executed on the Mac development host; they do not substitute for physical keyboard/mouse or DPI acceptance on Windows.

Unimplemented original semantics remain explicit: radial/arc offset, original automatic first-joist properties, unsupported object conversions, and complete shared-dialog visual identity. The demonstrated parallel workflow is now accessible through the source-style Offset action rather than only through separate XYZ/run editors.
