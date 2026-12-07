# V38 — Phase 1 completion pass

Implementation record, 2026-11-02. The governing scope is the engineer's [Phase 1 response](../research/references/engineer-phase-1-response.md): joist drafting, SJI reference screening, automatic marks/BOM, native DWG and a sample-style Excel schedule. Deck remains Phase 2. Windows, AutoCAD and engineer acceptance are separate from implementation.

## Changes in this release

| Area | Implemented behavior | Detailed record |
|---|---|---|
| Automatic piece marks | New desktop drawings enable numbered joist/tie/girder marking after edits; existing projects retain their setting. Meaningful changes split groups or join identical retained groups. Unchanged pieces keep their marks. | Policy below |
| H/V bridging | H and four V drawing orientations, shared viewport/DWG geometry, mirror/rotation, saved metadata and optional attachment identity. | [Bridging orientations](49-bridging-orientations.md) |
| SJI references | Pinned 2020 K/KCS/LH/DLH uniform-load screening and candidate selection, with separate KCS moment/shear/inertia evaluation and DLH span rules. | [Reference checks](50-sji-series-reference-checks.md) |
| Bearing faces | Signed support-normal placement offsets, editor/run preservation, mirror and reversal handling. | [Customer replay](51-charlotte-car-wash-replay.md) |
| Customer drawing replay | All twelve joists on the Charlotte car-wash sheet, measured spacing chain and centered wall envelopes; persisted model, BOM and native drawing checks. | [Customer replay](51-charlotte-car-wash-replay.md) |
| Beam display | Schematic channel orientation cues and explicit stud glyph choices with shared native/display geometry. | [Beam symbols](52-beam-symbols.md) |

## Automatic re-marking policy

The engineer explicitly requests a new piece mark after applicable properties change. This release implements that as a project setting, available through **Tools → Automatic re-marking after edits**. The recorded source also demonstrates manual re-marking and reviewing changed lists [S2V30-sample2@3:33] [S2V31-sample2@0:22] [S2V31-sample2@1:17]. Automatic maintenance is a rebuild policy fulfilling the written requirement; it is not claimed as a recovered original timer or event algorithm.

New desktop drawings enable the setting and install the pinned SJI 2020 reference catalog. Existing files preserve their saved mode; absence means manual review mode. The catalog edition is explicit and can be replaced through reviewed catalog import.

1. Geometry, linked elevations and following end-detail changes resolve first.
2. Stale or new modeled identities are allocated an unused J/TJ/G label, or join a compatible retained group. All labels present before the edit and all issued labels are reserved during allocation.
3. Unchanged members keep their labels. A changed group cannot silently reuse its previous label for a different identity. Reverting one member can join an unchanged identical group.
4. Label movement and project presentation edits do not change fabrication identity. The identity still only includes the modeled properties described in the existing marking guide; it is not an assertion of complete shop fabrication equivalence.
5. Geometry and automatic marking commit in one transaction. Undo/Redo restore both. Failed geometry, invalid prefixes or number exhaustion leave the project unchanged.
6. Tie-joist classification remains explicit. Entered design marks remain stored; this automatic mode allocates numbered marks. The combined marker remains available for a deliberate renumbering operation.
7. Disabling the setting keeps existing marks; later meaningful edits flag stale marks for the established manual workflow.

The setting is stored under schema 24. Existing rows with no new option preserve their legacy serialization and mark fingerprints. New H/V, stud display, transverse bearing offset or extended reference-catalog data also promotes to schema 24.

## Test and delivery status

Final verification: 951 regression checks passed, zero build warnings/errors, 48 independent native DWG checks and fifteen independent workbook checks. New workbook views were rendered and visually inspected. Installer payload extraction, manifest hashes, repeat-install preservation and tamper rejection passed on the host; actual Windows execution remains unverified. The installer and portable ZIP must contain the same tested libraries and matching sample hashes. A successful cross-build and independent file read do not constitute a Windows/AutoCAD run.

See [the acceptance ledger](41-phase-1-acceptance.md) for the remaining release evidence. Unknown source formulas, physical bridging connection design and manufacturer fabrication rules are not assigned invented values. Explicit project inputs and the documented drafting assumptions remain available for the team's review.

[Customer coverage audit](53-customer-coverage-audit.md): the twelve-joist replay fulfills the representative software workflow test. Full91 drawing reconstruction remains useful additional coverage, not a newly introduced Phase 1 blocker.
