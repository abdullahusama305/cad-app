# V40 detailing evidence and implemented scope

This ledger separates recorded controls from explicit rebuild policies. The frame manifest records the actual images visually inspected for this pass. Source transcripts S2V08–S2V25 were read alongside the frames.

| Evidence | Observation | V40 implementation / limit |
|---|---|---|
| [S2V16-sample2@1:25] | Recognized 24LH09 joists show two green bridging points; narrator later changes designations and unknown names lose their points. | Cached live minimum-row reference dots update after support/designation edits and Undo; unknown, special, adjusted-span and greater-than-60-foot cases omit the simplified display. The screen names its table-only scope. |
| [V16-intro@0:28] [V16-intro@0:38] | Bridging Properties includes original spacing, grouping spacing, paint/special paint, material, length, extra percentage, top/bottom erection marks, imposed attachment values, type/mark/depth, Difference in Top and positions. | Property editor saves these missing optional data; original spacing is derived. Existing creation dialog supplies category/material/orientation; existing grips supply positions. Unknown end depth/elevation remains blank. Raw metadata and resolved fields export to DWG XData and a workbook audit sheet. |
| [S2V17-sample2@0:30] [S2V18-sample2@1:01] | Bridging categories and the numbered X attachment choices are shown. | Existing categories and nine recorded X descriptions retained. Imposed attachment type/depth/DIT participates in the existing opt-in piece-identity behavior; paint and label values do not. No new connection capacity calculation. |
| [S2V11-sample2@3:15] | Beam fields include independent end references, studs, gauge/flange width, channel/HSS orientation, attachments and drawn length. | Previously implemented fields remain; this pass does not infer unseen section dimensions. |
| [S2V19-sample2@1:53] [S2V22-sample2@4:08] | Section gallery includes 606a–609 and 604 variants. | Existing semantic gallery references retained; these screenshots are not dimensioned fabrication details and do not establish new capacity formulas. |
| [V16-intro@0:00] | A separate Attach to Left help page describes updating linked beam cantilever offsets, including both-end update. | Flagged to coordinating audit for comparison with existing beam workflows; not evidence for bridging behavior. |

## Explicit implementation policies

* Green points use existing SJI 100-2020 minimum-row bands. They are drafting reference points, not approved erection layouts. Chord-radius spacing, uplift, anchorage and connection checks remain separate. No drawing annotation or approval is silently created.
* KCS uses its published equivalent K section, not the KCS suffix. Forty bundled SJI 45th edition ASD KCS table rows provide the mapping; source URL and SHA256 are carried by `BridgingReferences.KcsSource`. The method is independently described in the official [SJI bridging webinar, slide 55](https://steeljoist.org/wp-content/uploads/SJI_Bridging_Webinar_Aug2018_FINAL_081518.pdf). The existing full bridging reference calculation still requires explicit chord radius and its source.
* Length/extra are preserved fabrication inputs; no unobserved stock-cutting, splice or order-quantity algorithm is asserted.
* Unchecked attachment overrides resolve exact published joist depth, linked current erection mark, selected X type, and explicitly linked bearing elevation when available. Manual attachment entries are user facts. A schematic never supplies an unknown dimension.
* Erection/Design/System mark display changes drawing labels, not BOM marks or fabrication identity. Because legacy rebuilt projects never stored sequential joist system numbers, System uses the stable `P-<full internal ID>` convention; it does not claim the original P-numbering algorithm.

## Validation

`VideoDetailingSpecs` exercises live row counts and KCS mapping, unknown/special/span exclusion, support edit/Undo, optional metadata validation and atomicity, manual attachment identity, schema25 roundtrip, mark-mode identity isolation, and native DWG/XLSX retention. The parent coordinates compilation and full regression runs.

## Mixed selection clipboard

The Edit menu visibly exposes generic Cut, Copy and Paste shortcuts. [V02-intro@0:13] The exact original dependency policy is not narrated. These are explicit rebuild policies:

* Copy captures immutable values. Selecting a linked detail includes its member/line references; selected joists include bearings, and supports include their columns/grid/construction references. Unrelated members are not copied. The status reports selected and expanded counts.
* Paste previews plan and exact X/Y displacement. All copied IDs and member names are new; copied joists get temporary marks unless the destination's explicit automatic-mark policy re-marks them. Required references remain independent and linked within the copy. Repeated pastes use new IDs.
* Native note/plain-text single-item click placement remains available. Mixed selections use a preview dialog. Cancel changes nothing. One Undo removes each paste.
* Cross-project transfer imports only referenced note/section library revisions; conflicting same-name/revision meanings reject the paste. Target catalog/settings/issued history are retained. Beam level references become their source resolved absolute elevations; copied template assignments stay fixed. Review acknowledgements and reference-selection stamps are cleared.
* Cut previews the complete dependency closure in both directions. The clipboard must write successfully before removal. Cancel leaves both clipboard and project untouched. This conservative policy may include bearing supports and other dependent joists; the preview reports the expansion explicitly.
* Per-level hidden state follows copied eligible IDs only for the selected source level and chosen destination level. Unrelated levels and IDs never leak into the paste.
* Colliding framing is rejected. Grid/line/text overlaps are allowed as drafting copies; no implicit merge or coordinate deduplication is performed.

`SelectionClipboardSpecs` covers immutable copy semantics, dependency closure, cross-project levels/libraries, conflict rejection, visibility, repeated IDs, polyline vertices, free anchors, stale preview, Cancel-equivalent nonmutation, Cut and Undo/Redo.

## Personalized Offset dimension

The source help shows Top text, Bot text, Distance and Left/Right orientation; distance is between the dimension's two ticks, and the operator selects an element to attach it. [V13-intro@4:50] The full-resolution screenshot was visually inspected at `research/reviews/v40/drafting/frames/V13-intro-0290.png`.

The rebuild keeps these four controls and creates a linked editable native dimension, with top/bottom text as separate labels. The recorded distance remains a positive entered value; text such as `4@12` is preserved literally and is never treated as a multiplication formula. The base is the clicked world station projected onto the source segment. Right is clockwise from that segment's stored start/end direction; this orientation convention is explicit because the help does not establish reversed-member behavior. A label grip changes the station. Source geometry edits update the perpendicular baseline. Clipboard copies remap the reference and translate the station.

## Continuous leader

The help describes repeated point clicks, Esc to stop segment creation and open Text Editor, and Cancel in that editor leaving the leader without annotation. [V13-intro@1:31] The frame `research/sessions/V13-intro/frames/f0025_00h01m31s.png` was visually inspected.

A separate Leader tool now records a full independent path. Picks and the hover preview stay transient until Esc. Fewer than two points cancels the path. Two or more points finish as one Undo operation; cancelling the text dialog preserves the bare path exactly as described. Text uses the existing font, height, rotation, justification, bold/italic/underline and layer controls. Vertex and endpoint grips edit the path; legacy linked leaders retain their existing link behavior. Repeated-point and malformed path edits reject atomically. Clipboard, plan copying, transforms, native DWG and workbook review retain every vertex. The arrowhead uses an explicit drafting size based on the existing detail text height, since the help does not provide an arrowhead dimension.

`LeaderPathSpecs` covers transient picks, one-point cancel, bare-path retention, styles, control points, invalid edits, Undo, copies/mirror, native export and schema roundtrip. Coordinated build results are recorded by the main audit.


## Reusable bridging material library

The source shows Plant Material at left and Material List at right, with editable Mark, Material, Description, Length and Extra columns plus Add/Remove/Add All/Remove All. H2, H3, H4, H6 and H5 use the five recorded angle descriptions, 25 ft stock length and 4% extra. [V07-intro@4:43] [V07-intro@4:49] Both full-resolution frames were visually inspected and recorded in this review's manifest.

The rebuilt two-pane library stores an explicit project list, including an intentionally empty list. Existing projects with no saved list display the five observed defaults. Available plant choices combine those five descriptions with the already bundled published AISC angle designations; this does not claim a complete US/Canada inventory. Custom rows, unique editable marks, stock lengths and percentages are supported. New unobserved rows start with the visible 25 ft/4% values as editable defaults, not a design recommendation. Cancelling discards edits; saving is one undoable change.

Selecting a named material copies its description, mark, section, stock length and extra percentage into the bridging row. Subsequent library edits never rewrite prior row values. Manual material changes clear the prior library identity. No capacity, automatic angle sizing, splice layout, cutting allowance or quantity calculation is inferred. The original creation and property editors both retain chosen values. Conditional workbook review sheets and native DWG bridging metadata preserve selection provenance.

`BridgingMaterialLibrarySpecs` covers recorded defaults, buffered edits, explicit empty lists, invalid duplicate marks/lengths/percentages, atomic Undo/Redo, fixed prior row values, cross-project copy retaining destination libraries, schema roundtrip and native export.

## Deck labels in the clipboard

The source generic clipboard menu does not establish cross-project deck schedule semantics. [V02-intro@0:13] The rebuild explicitly freezes copied deck labels to their displayed product, length, quantity, bundle number and mark; it clears the live schedule link and does not import or duplicate deck schedule quantities. Copy status and paste preview state this policy. Native project plan-copy remains a different operation and retains project-wide bundle links. Tests cover mixed selection and single-item click paste, fixed text, no destination quantities, and Undo.


## Circular beams and walls

The Arched Beam help describes selecting two existing arc/circle attachment points while holding Ctrl, arc center/reference/X/Y/radius/start/end angle properties, Convert to Line, and Convert to Arc using an entered Point on Arc. [V15-intro@2:43] The full-resolution frame `research/sessions/V15-intro/frames/f0049_00h02m43s.png` was inspected. The adjacent arched-wall workflow uses the same plan geometry with entered thickness. [V15-intro@2:50]

A support now stores a directed circular plan segment. Percentage positions and exact stations follow arc length; offsets are perpendicular to the local tangent. Straight joists resolve between the actual bearing points, and end skew uses the bearing tangent. Existing entered beam levels interpolate by arc fraction. This is an explicit geometric convention, not an arch strength or fabrication analysis. Stud positions, drawn percentage, midpoint labels and point anchors also follow the arc. Walls draw concentric outlines using entered thickness. Viewport extents, picking, box selection and snapping use the curve; native export stores editable ARC entities and raw circular geometry.

Conversion through three points retains the two endpoints. Column/grid links stay attached and incompatible linked movements reject atomically; no silent chord or changed circle is substituted. Exact stations can become invalid when converting back to a shorter chord, in which case the complete edit rejects. Straight-line dimension tools reject curved supports until their line references are removed. Move/Copy, connected assembly mirrors/rotations, plan copy and mixed clipboard retain the circular center and signed sweep. Separate bearing-station runs support curved bearings; the straight coordinate-run and straight parallel-offset tools reject them explicitly.

`CurvedSupportSpecs` covers conversion, arc/station/tangent geometry, linked joist length/skew, levels, studs, labels, widths, endpoint-link rejection, Undo, copy/mirror, wall thickness, JSON schema and native ARC/XData/workbook retention. The corresponding original UI gestures and properties are integrated by the coordinating desktop audit.

## Beam-to-beam continuation and cantilever group updates

Observed: changing B2's left attachment from C1 to B1, then entering a positive X displacement makes B1 follow the moved endpoint [V15-intro@4:33]. The group update dialog offers left/right and lengths; its help says positive values shorten beams and negative values are not allowed [V15-intro@4:59; V16-intro@0:02].

Implemented drafting policy: straight beams must initially share an endpoint and extend in opposite collinear directions. The selected beam is the controller; its adjoining beam follows that endpoint. Positive cantilever lengths shorten the controller inward from the original grid/column/free datum, while the adjoining beam extends. Group updates replace absolute lengths rather than accumulating offsets. Datum references follow subsequent column/grid moves; graph recalculation updates attached joists in the same transaction. Cycles, two controllers for one endpoint, consuming the entire span, direct edits to a driven endpoint, off-axis edits, curved beams and separated/noncollinear first attachments reject atomically. These boundaries are explicit software assumptions where the video does not show a general graph algorithm. Detaching retains current geometry. Copy closes/remaps the connected graph; delete requires an explicit connected-group preview; one Undo restores the operation. No beam capacity or connection strength is inferred. [V15-intro@4:33; V15-intro@4:59; implementation: `BeamContinuations`, `ProjectWorkspace.BeamContinuations`, `BeamContinuationSpecs`]

## Column and independent wall elevations

Observed: Column Properties exposes bottom/top level and offset, with the upper X/Y disabled for a vertical column; help says levels cannot be modified once elements attach to a column [V09-intro@4:38]. Straight Concrete Wall Properties has independent left/right top offsets and level selectors, plus a common wall-bottom elevation [V06-intro@3:07].

Implemented: nullable absolute or linked-level-plus-offset column top/bottom; optional independent wall top ends with a common bottom; explicit zero remains distinct from unknown. The column retains one XY point. Direct elevation-assignment edits are locked when framing is attached, both in UI and transaction validation; changing the referenced project's level datum still resolves the saved assignments. Top-below-bottom, missing level and conflicting absolute/reference inputs reject atomically. Plan copy remaps references to the copied level; clipboard transfer freezes resolved elevations to avoid inventing foreign level datums. Native DWG XData and conditional workbook sheets retain inputs and resolved values, including the wall's right top. These are recorded drafting elevations, not column/wall sizing or structural design. [V09-intro@4:38; V06-intro@3:07; implementation: `ColumnDetail`, `WallDetail`, `SupportLevelEdits`, `SupportElevationSpecs`]

The Sample 2 column dialog visibly includes a section field with an adjacent browse button. [S2V08-sample2@0:42] Column and Beam Properties now share an inline published-steel picker, initially filtered to the current draft section. Selection preserves the exact catalog spelling and changes only the draft text. Cancelling either the picker or the enclosing editor does not assign a project section. The normal final-OK reference verification and explicit unverified-entry confirmation remain in place. The picker shows bundled AISC source records and dimensions; it does not size the member or infer the original proprietary library's completeness. `MainWindow.UiReview.SteelSections` adds Windows-only event/cancellation checks and captures; compilation does not claim those Windows events have run.

## Joist and girder drawn length

Observed: joist/girder creation offers Drawn Length 100%; help defines it as the percentage of the member's length displayed on the drawing [V11-intro@2:18].

Implemented drafting policy: a nullable per-instance drawn percentage, where blank is 100%, trims the visible line symmetrically about its midpoint. Greater-than-zero through 100%, with up to three decimal places, follows the existing beam field's validation. Joist Properties, repeated-joist creation, girder support creation/properties and girder detailing expose the setting. A repeated run inherits the template's percentage unless explicitly overridden. The viewport, line selection and native DWG use the shortened line; girder panel glyphs outside it are suppressed. Physical bearings, snap references, actual lengths, quantities, engineering checks and fabrication fingerprints remain unchanged; section labels and physical detail diagrams retain their actual anchors. Symmetric trimming and glyph suppression are explicit consistency choices because the video does not specify anchoring or clipping rules. JSON, clipboard/plan copy, Undo, native metadata and a conditional workbook audit sheet retain the value. [V11-intro@2:18; implementation: `MemberDrawing`, `DrawnLengthSpecs`]
