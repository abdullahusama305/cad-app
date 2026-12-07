# V10 — automatic piece marking and re-marking

Implemented 2026-10-16. This is the unissued drafting workflow for the properties
currently modeled in the app. It does not implement issued-mark revision history
or certify a complete engineering equality rule.

## Recording evidence

| Evidence | Implementation |
|---|---|
| **Observed:** the piece-marker dialog has joist/girder prefix and start fields, continuous TJ numbering, four 2D corners, selected-only, replace-existing and regroup controls. A targeted full-resolution frame is saved at 1:59. `[S2V30-sample2@1:59]` | Classic floating dialog with joist/TJ prefixes, starts, continuous/separate counters, four scan corners, scope, replace and regroup controls. Girders are visibly unavailable. |
| **Stated:** identical notes and properties receive the same mark. `[S2V30-sample2@2:17]` `[S2V30-sample2@2:21]` | Exact comparison of all currently recorded piece properties; each instance keeps its own stable ID. |
| **Observed:** the editable list includes J1 quantity 2, J2 quantity 3, TJ3 quantity 1, J4 quantity 5, J5/J6 quantity 2 each, J7 quantity 1 and J8 quantity 2. `[S2V31-sample2@1:08]` | Synthetic 18-piece workflow fixture reproduces these eight group counts. It is not a reconstruction of the building or its engineering geometry. |
| **Observed/stated:** a slope edit makes the pieces different; the edit is undone. Notes P1/P2 are then assigned to the previously equal pair. `[S2V31-sample2@0:22]` `[S2V31-sample2@0:29]` `[S2V31-sample2@1:17]` | Accept changed draft definitions under their old mark; show separate conflicting BOM rows and mark-review status. |
| **Observed:** Replace Existing Marks is used; the former pair becomes J1/J2, with subsequent groups renumbered, including TJ4. `[S2V31-sample2@2:12]` `[S2V31-sample2@2:39]` | Preview and apply a complete re-marking transaction. The note split produces nine groups, still totaling 18 pieces. |

## Delivered behavior and explicit implementation choices

| Area | V10 behavior |
|---|---|
| Entry | Tools → Joist piece marker; Update → Re-mark joists; Joist List → Re-mark joists. |
| Preview | Old/new labels, plan, tie classification, designation, note revisions, placement status and assignment reason. Changing an option invalidates the preview. Cancel is read-only. Apply is one undoable operation; an intervening project edit invalidates an old preview. |
| Equality | Exact designation, reference length/basis, both complete modeled end records, end-template names/revisions, slope text, ordered note codes/revisions and explicit tie classification. Null differs from zero; decimal scales do not. Case, whitespace inside stored strings and note order remain significant. No engineering tolerance or missing fabrication field is invented. |
| Non-identity fields | Instance ID, placement, plan, shipping sequence, current mark and temporary/automatic status do not define equality. Their quantities still reconcile independently in the BOM. |
| Scope | All plans, a named plan, selected joists, or the intersection. Selected support IDs are excluded from the dialog's joist selection. Empty/stale scopes reject without changing history. |
| Replace | Checked by default: renumber all pieces in scope. Unchecked: only explicitly temporary pieces receive new marks; other labels stay. Older files' manual P-prefixed labels are not automatically assumed temporary. |
| Retained labels | Unselected/retained members keep every field. Their labels are reserved case-insensitively. In continuous mode a retained J5 or TJ5 reserves number 5 for both prefixes. |
| Regroup | Equal pieces being marked share a new group. Optional reuse of consistent retained groups inside/outside scope is explicit. Temporary, conflicting or stale retained groups are never reused. Multiple compatible retained labels choose the ordinal-first label deterministically; none is renamed. These edge-case policies are implementation choices pending Q31. |
| J/TJ | Separate prefixes, positive start values and shared or separate numeric counters. Prefixes accept 1–16 letters/hyphens/underscores, beginning with a letter. Joist Properties and Update Elements explicitly classify tie joists. **Tie classification is not inferred from bearings, designation or an old typed TJ label.** Check it before replacing marks in older files. Repeated copies preserve the explicit classification. |
| Order | Chosen corner controls midpoint Y row order, then midpoint X. Plans sort by ordinal name. Unplaced members follow placed members, ordered by saved ID. This deterministic choice is visible in the dialog; the clips do not establish all geometric tie-breaks or multi-level sorting. |
| After changes | Notes, slope text, ends/templates, designation, reference-length changes and tie classification can invalidate an automatic assignment. Original labels remain until re-marking; changed/conflicting/temporary labels are orange with an asterisk on the canvas. Lists and the status bar explain the pending review. |
| BOM/export | Differing definitions under a mark appear as separate draft rows; no quantity is dropped. Excel rejects conflicting, stale or explicitly temporary marks before touching an existing output file. After re-marking it exports the current groups/quantities. Manual consistent labels remain supported. |
| Persistence | Exact properties, explicit classification, temporary status and automatic-assignment fingerprints save/reopen and undo/redo together. Re-running an unchanged marking pass creates no extra history entry. Fingerprints detect property changes; they are not an issue/revision audit. |

New fields are additive to the existing project format. Old files open with
manual marks and no inferred classification. **Use V10 for V10 files**: older
builds do not understand or preserve the new marking metadata.

## Reproducible Windows exercise

1. Extract V10 fully and open `JoistDetailer.exe` on x64 Windows. Choose
   **? → Load marking workflow demo**. The title explicitly identifies synthetic
   geometry; notes are demonstration text, not structural instructions.
2. Open **Tools → Joist piece marker**. Defaults should preview eight groups for
   18 pieces. Apply. File → List → Joists should show quantities
   `J1=2, J2=3, TJ3=1, J4=5, J5=2, J6=2, J7=1, J8=2`.
3. In Edit → Editable Joist List, edit the first J1's notes to
   `P1 | demo-1`, then the second J1's notes to `P2 | demo-1`.
   Both labels stay J1, the BOM shows two conflicting J1 rows, and export refuses
   until marking is resolved. Save/reopen should retain this draft state.
4. Reopen the piece marker with Replace existing marks. Preview J1/J2 splitting,
   TJ3 becoming TJ4, and nine groups totaling 18. Apply; export should succeed.
5. Undo once: recover the conflicting draft labels and both note edits. Undo each
   note edit separately to recover the original eight groups. Redo all three.
6. Select one piece and test selected-only with/without regrouping outside scope.
   Compare the preview and ensure unselected members keep their labels.
7. Try corner order, custom prefix/start and separate TJ numbering. Cancel once
   and verify nothing changed. Check 100%/150% display scaling and dialog scrolling.

The package includes `Review-Windows-UI.cmd`, which captures the marker preview,
marked canvas, conflicting list and re-marked canvas in addition to earlier UI
checks. It has been compiled, **not executed on this macOS build host**.

## Verification and remaining boundaries

**151 regression checks pass, 0 failures**, including 22 new marking checks.
The suite covers the eight-to-nine-group note split, merging, exact identity,
decimal scales, note ordering/revisions, four scan corners, selected-only and
plan scopes, reserved J/TJ numbers, retained-mark reuse, stale previews, number
exhaustion, no-op history, support propagation, repeated ties, save/reopen, undo
and export protection. Two earlier tests now accept conflicting draft edits
while requiring export to reject them. Invalid geometry still rolls back.

Release C#/XAML compilation succeeds with zero warnings/errors. Actual Windows
rendering, click/keyboard interactions and visual comparison remain pending.

Remaining: issued-mark preservation/audit, complete engineering equality rules,
levels/divisions/design marks, automatic OSHA/tie classification, girder marking,
mark-side controls and grouped annotation bars. Approved SJI/AISC data, bridging,
complete end/slope calculations, native DWG and customer workbook fidelity remain
separate unfinished work. Q31/Q38/Q43 track marking-specific unknowns.
