# V33 — edge conditions and girder section assignments

2026-11-01. Version 0.33.0, project schema 19. The Windows package is
`dist/JoistDetailer-Windows-CAD-v33.zip`; extract the whole archive and run
`JoistDetailer.exe` in its top-level folder.

## Delivered behavior

The picture selector now contains **66 choices**. This increment adds 16 joist
choices (608, 608a, 609, 609a/b/c, 610, 611, 611a, 612, 613, 614, 614a,
615, 615a, 616) and 24 girder choices (700, 700a/b, 701, 702, 702a/b/c,
703, 703a, 704, 704a, 705, 705a, 706, 706a, 707, 707a/b, 708a, 709a,
710, 710a and SP Girder). The compact two-column picker and separate joist and
girder parameter panels follow the reviewed library layout. The sketches are
redrawn references, not fabrication drawings or verified pixel matches.

Joist profiles expose **Edge** and signed **Offset**. Girder profiles expose
EXT, TH, Type, Side, TH2, BD, Min. Clear, SH, BCX, Edge and Offset. Blank
optional fields remain unknown. TH/TH2 are entered lengths; Type and Side retain
the user's text. No unobserved meaning such as a chord size or calculated height
is assigned to TH. The source's separate formula and rounding controls remain
inactive because their algorithms are not established. The narrated hole Type
exclusion remains in effect. [S2V19-sample2@1:25] [S2V21-sample2@0:30]

Detailed girders can receive named sections at either end from **Tools → Girder
detailing and marks… → Add / edit selected girder details…**, or in a batch using **Assign named girder sections…**.
The library also has an **Assign girders…** action. Enter the bearing kind and,
for a face reference, the centerline-to-face distance along the member. Linked
columns require a column-compatible picture. Free/grid endpoints use the recorded
bearing kind; this does not create a new beam/wall attachment. The existing
support move behavior does not infer a replacement face distance.

Following assignments take later library revisions. Fixed assignments retain
their recorded revision. Revision previews include affected joists and girders;
incompatible revisions reject atomically. Changed dimensions/section identities
flag automatic marks for re-marking; the follow policy alone does not split a
piece. Issued snapshots retain their own values and libraries. Deleting an
assigned section is blocked. Manual changes to an end detach its section
assignment. Mirroring an asymmetric seat connection detaches any retained
unresolved reference on the changed end while retaining unaffected references.
Live smart profiles do not contain fabricated connections; their unchanged values
keep their assignments through rotation and mirroring. Seat/connection and Edge/more dialogs invalidate stale previews.

The native DWG includes girder end-section names as editable TEXT. Reference
diagrams include the recorded parameter values. Excel retains raw profile inputs,
resolved girder assignments and a Section Parameters sheet. Edge/Offset/TH values
are recorded metadata and piece identity: they do **not** silently change overall
length, create plates/webs or establish a connection capacity. Overall length uses
the existing reference span and resolved EXT values.

## Evidence and deliberate interpretations

Twenty additional frames were extracted around the fast gallery scroll. Their
hashes, source hash and review mode are in the
[V33 review index](../research/reviews/v33/review-index.json).

| Evidence | Observation | Rebuild choice / limit |
|---|---|---|
| [S2V19-sample2@1:53], 113.10–113.19 s | 608–613 edge/column tiles, 614/614a bottom bearing and 615 wall offset | Edge/Offset are entered values; no hidden face or length formula inferred. |
| [S2V19-sample2@1:53], 113.20–113.45 s | 615a/616, wall/pocket 700-series and side-plate pictures | Girder classification and exact support restrictions are implementation interpretations. Face basis must be selected explicitly. |
| [S2V19-sample2@1:53], 113.50–113.70 s | 703a–707b column/paired/edge pictures | Schematic variants are available; no paired member is created automatically. |
| [S2V19-sample2@1:54], 113.90–114.90 s | 708a/709a/710/710a and SP Girder / SP Joist text tiles | Special girder bearing and dimension basis are explicit choices. |
| [S2V19-sample2@1:25] | Girder TH/Type/Side/TH2 controls | Literal entered fields; no manufacturer design calculation claimed. |

The retained 113.x frames are fractional-second evidence under the 1:53 citation.
The existing 607 conversion is extended only through explicit basis selection:
centerline uses the entered EXT; face gap uses `−(distance + input)`; penetration
uses `input − distance`. For the face bases, SH and BCX add the entered distance
when present. Those choices are documented arithmetic, not proof that every
legacy picture uses the same formula. K/LH values remain separate for joists;
girder profiles have one set of end values. The library's girder Type is TH Type;
the separate seat type remains in the end editor.

## Windows exercise

1. Use **? → Load edge and girder sections study**. Open the Smart Sections
   Library and inspect EDGE, G-WALL, G-COLUMN and G-SPECIAL. Use the picture
   button to scroll the extended catalog.
2. In Girder detailing, inspect supports G1 and G2. Both initially share piece
   mark G1, quantity 2, reference span 83′-4″ and horizontal OAL 82′-7″.
   G-WALL has raw EXT 2″, face 6″ and resolved EXT −4″. G-COLUMN has raw
   gap 2″, face 3″ and resolved EXT −5″.
3. Change G-WALL EXT to 3″ and Apply. G1 follows the revision: its OAL becomes
   82′-8″ and needs re-marking. G2 is fixed and stays 82′-7″. Preview the
   combined marker, then apply or undo. Undo the section change as well.
4. Try batch section assignment, invalid bearing/face input, Cancel, undo/redo,
   copying a girder, and save/reopen. Editing a named end manually switches the
   saved assignment to manual values. A following incompatible revision must
   reject without partially updating the drawing.
5. Inspect the joist with EDGE on its right end: OAL 50′-3½″; Edge 1¼″ and
   Offset −½″ remain entered metadata. Export DWG and Excel and compare the
   labels/parameter sheets with `Sample-DWG/edge-girder`.

These are synthetic values, not engineering defaults. Their unverified
designations require the existing Draft export option.

## Verification and remaining work

**700 regression checks pass**, including all 24 girder conditions, invalid
batches, fixed/following revisions, stale previews, undo, copy, archives,
serialization, old fingerprints, mirrored connections, rotation, re-marking and native output. Build: zero
warnings/errors. **32 native DWGs and five workbooks** pass independent output
checks. The new check verifies exact girder label positions, 19 profile rows,
four resolved girder ends, five parameter rows and grouped girder quantities and
lengths. Reports and binary hashes are retained in the package.

The Windows UI review harness now includes captures 135–142 for these dialogs.
It has **not run on this Mac**. Actual Windows input/DPI rendering and AutoCAD
open/edit/plot/save/reopen acceptance remain unverified. Full source formula and
rounding behavior, some attachment/beam options, engineering/fabrication rules,
customer job/template reconciliation and production distribution still remain.
Phase 1 is not complete; see the [acceptance checklist](41-phase-1-acceptance.md).
