# V19 — published reference checks and standard seats

Implementation record, 2026-10-22. Windows build **0.19.0**, project schema **8**.
These workflows and defaults are implementation choices made under the user's
instruction to proceed with documented assumptions. They are not new observations
of the legacy application and are not project engineering approval.

## Delivered

| Feature | Behavior | Limits |
|---|---|---|
| Bundled SJI reference | 6,158 numeric span rows for 228 K/LH designations, approximate weights, nominal depths, source pages and PDF SHA-256. Available offline through Libraries → Engineering reference catalog. | Explicitly adopts the 2020 ASD tables. The user activates this reference for a project; existing projects retain their imported catalog. |
| Table span | An explicit adjustment maps drawing reference length to published table span. A recorded note states the support convention. The adjustment follows reference-length changes. | No inferred conversion from top extensions, horizontal overall length or support thickness. The default zero adjustment assumes a matching steel centerline reference and is editable before applying. |
| Uniform-load screening | Service TL/LL, explicit inclusion/addition of approximate self-weight, user-selected live deflection denominator, source-backed adjacent-span interpolation and numeric capacity explanations. | Horizontal K/LH only. No LRFD, KCS, DLH, concentrated-load, uplift, connection, extension, bridging or erection-stability pass is inferred. Shorter-span extensions and extrapolation are rejected. |
| Candidate selection | Individual choice or batch preview. Batch ranking uses approximate weight, then depth, then designation within explicit series/depth limits. | This ranking is our implementation choice. It does not optimize cost or approve end details. One failing member prevents the batch from committing. |
| Standard seat depths | Preview left/right standard non-sloping bearing-depth values. Fill missing values by default, or explicitly replace existing values. Reference clear bearing, minimum steel bearing and plate widths appear in the preview. | Modified ends detach from end-template revisions. Special reaction locations, sloped seats, plate design, anchors, holes and connection geometry require separate detailing. |
| Change tracking | Preview source guards, atomic validation, single-operation undo/redo, persisted assumptions and selection fingerprints. Table input/designation/seat edits invalidate affected marking or reference selections. | Issued snapshots remain fixed. A changed member requires a new check and, where appropriate, re-marking. |
| Export | An optional SJI Table Inputs worksheet records entered and checked loads, span mapping, capacities, interpolation, source pages and hashes. Native DWG/BOM use the resulting designation and recorded ends. | A table pass is explicitly limited to uniform-load screening. |

## Adopted references

- [Official SJI load tables](https://steeljoist.org/wp-content/uploads/2021/05/LoadTables_K_LH_DLH-Series_0820.pdf): 2020 ASD K tables, printed pp.71–74, and LH tables, pp.133–141. Rules were visually checked on p.70 and read on p.132. The dataset contains numeric facts, not a redistributed PDF or table artwork.
- [SJI 100-2020 specification](https://steeljoist.org/wp-content/uploads/2021/05/StandardSpecs_K_LH_DLH-Series_0820.pdf): Figure 5.2-1, printed p.46, and Tables 5.4-1/2/3, pp.47–48, establish the cited span/end conventions.
- The [current SJI standards page](https://steeljoist.org/professional-resources/standards-and-specifications/) lists SJI 100-2025 while linking the 2020 load-table PDF above. V19 deliberately identifies its adopted 2020 reference; it does not claim implementation of the full 2025 specification.
- The [official AISC v16 database page](https://www.aisc.org/aisc/publications/steel-construction-manual/aisc-shapes-database-v160/) was located, but the workbook download returned HTTP 403 on this host. No third-party copy was substituted. Existing reviewed JSON shape import remains available; a bundled AISC database remains open.

The extraction script pins the original PDF hash and checks numeric positions,
cell colors, column/row coverage and every matching LRFD companion row's weight,
deflection value and corresponding total capacity. All 6,158 extracted ASD rows
passed these consistency checks. This verifies transcription, not the complete
engineering applicability of those values. See
[extraction report](../research/references/sji-2020-extraction.json).

## Windows test exercise

1. Extract **JoistDetailer-Windows-CAD-v19.zip** fully on x64 Windows. Open
   `windows-cad-preview-v19/JoistDetailer.exe`; keep Samples and ThirdParty beside it.
2. Choose **? → Load V19 SJI reference demo**. It contains 18 synthetic joists:
   12 exact-span cases, three interpolated cases, and three L/480 cases. Loads and
   assumptions are test inputs, not values approved for a real job.
3. Open **Libraries → Engineering reference catalog**. Select one or several
   members. Inspect table-pass reasons and set TL/LL as needed. Open **Set SJI
   span / self-weight / deflection inputs** to review each derived table span.
4. Use **Preview batch SJI candidate selection**. Restrict nominal depth, preview
   before/after designations, weights and capacities, then apply. Undo restores
   the entire operation. Change a load above capacity and verify no batch is
   partially applied when a member has no candidate.
5. Use **Preview standard bearing-seat depths**. Test missing-only versus replace,
   left/right scope and undo. Re-mark after changing fabrication properties.
6. Move a bearing support; the table span follows the reference length and the
   old selection becomes stale. Repeat candidate selection and re-mark.
7. Save/reopen, export native DWG and Excel. Inspect the SJI Table Inputs sheet.
   The supplied demo workbook has ten sheets and a paired native DWG.
8. Run **Review-Windows-UI.cmd** for the existing capture suite plus five V19
   stages (68–72). These capture stages are implemented but have not run here.

## Verification and release boundaries

**332 regression checks pass**, including published-cell examples, capacity
boundaries, interpolation, missing rows, self-weight, deflection limits, depth
filters, batch rollback, stale previews, support movement, schema round trips,
seat groups, undo and workbook values. Independent checks reconcile demo loads
and lowest-weight choices using decimal arithmetic and the source CSV.

V19 reads schemas 1–7. Saving the new reference data/inputs produces schema 8,
which older builds reject. Keep a separate project copy when comparing versions.

The Windows executable is a self-contained, unsigned portable review build.
Compilation and independent native-DWG reading do not establish Windows launch,
mouse/DPI behavior or AutoCAD open/edit/save/reopen compatibility.

Remaining substantial work: full slope/skew and fabrication geometry; complete
structural/end/bridging/girder rules; AISC reference integration; final shop
identity/rounding conventions and customer templates; broader drafting gestures;
complete project reconciliation with the engineers; Windows/AutoCAD performance
and acceptance; installer/signing. Deck remains the separately scoped Phase 2.
The earlier 65–70% figure was a planning estimate, not an audited completion
metric. V19 advances reference checking and standard end detailing; no new
percentage or completed-release claim is made.
