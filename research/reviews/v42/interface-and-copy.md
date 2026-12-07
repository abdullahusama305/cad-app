# V42 interface and joist-copy review

Reviewed 2026-11-11 against the newly supplied engineer feedback. Sample Project no.2 is the user's clarified recording reference. This is an interface/copy revision; no engineering capacity rules changed.

## Fresh source inspection

| Reference | Observed content | Implementation use |
|---|---|---|
| [V02-intro@0:16] | File/Edit/Option/Libraries/Preferences/Update/Tools/Display menus; small icon toolbars; Edit contains Cut, Copy, Paste, Select All and Group Selection. | Preserve menu access and established clipboard shortcuts. Uncommon toolbar tools move into named modules rather than disappearing. |
| [S2V15-sample2@1:59] | `Item Offset (Beams) (1)`, Offset Options, number, distance, total, offset-to-joists, OK/Cancel. Axis-only controls are disabled. | Keep the observed offset order and target choices for implemented beam/joist copying. |
| [S2V15-sample2@2:50] | `Item Offset (Joists) (1)`, number 2, distance 4′-2″, original still present; additional conversion targets are visible. Narration describes two offset copies. | Quantity counts additional copies; source remains; OK then choose side with a live preview. |

The full-resolution frames were opened during this revision, rather than relying only on old prose. `interface-copy-source-manifest.json` records their original paths, sizes and SHA-256 hashes.

## Implemented response to feedback

- Main toolbar follows the requested Joist → Copy → Move → Edit → Delete → Bridging → Dimension order. File and Undo/Redo remain adjacent. The second row groups Framing, Drafting, Dimensions and Deck; reference system, plan, axis visibility and snaps remain directly available. Existing menu commands remain available. This compact organization is a deliberate response to the new cleanup request, not a claim that these exact modules appear in the source.
- Find command (`Ctrl+K`) searches the actual registered menu commands, including their paths, aliases and shortcuts. Enter invokes the same menu item with the same Tag and validations. Disabled commands remain disabled. Up/Down chooses results; Escape cancels without executing. Searching `Copy Joist` puts that operation first rather than the generic clipboard.
- Copy Joist opens the established Item Offset operation. Quantity, spacing and total retain source order; OK/Cancel remain at the foot. The active joist workflow is compact; beam-to-joist conversion expands its necessary bearings/prototype fields. Invalid counts/spacing preserve entered values for correction. The last accepted quantity and spacing are reused.
- The same interaction now accepts multiple parallel placed joists in one plan. All sources use the reference member's signed normal vector. Hover previews every new member; a side click commits one atomic edit. This group extension is requested behavior, not independently demonstrated original-app semantics in the inspected clip. Reverse-directed parallel source members still translate together, rather than each using an opposite local normal.
- Copies receive new instance IDs, retain their recorded joist properties and applicable bearing links, and pass the existing overlap/bearing checks. When automatic marking is enabled, the existing fabrication-identity rules allocate/regroup marks. Equal fabrication pieces may intentionally share a piece mark; that is different from duplicate object IDs. With automatic marking disabled, copies receive distinct available temporary marks.
- Cancelling a repeated-joist dialog now returns to selection. Successful on-canvas run placement may continue to the next run; a standalone repeated run completes in selection. Pending offset/copy and cancelled dialogs do not mutate the workspace. Undo restores a whole group operation.
- The status area includes a selection-properties readout supplied by the parent integration (mark, designation, span, bearings). This subtask provides the XAML element and does not duplicate selection state.

## Verification and boundaries

`CommandAndCopySpecs.Run(Test)` adds command ranking/alias/availability checks and group-copy geometry, independent identity, properties, automatic marking, overlap/bounds, invalid selection, operation-size cap, stale source and Undo/Redo checks. The parent coordinates compiled build/regression results; this subtask did not run an independent .NET build.

XML well-formedness was checked for the revised MainWindow XAML. Windows visual acceptance, keyboard/pointer behavior and DPI must be distinguished from this static check and from core regressions. Suggested Windows review: open Find command, type `copy joist`, cancel and compare the serialized project; select two parallel joists, open Copy, change quantity/spacing then Cancel; repeat OK, hover both sides, Esc, then repeat and place; verify one Undo restores every added member.

The source's Item Offset also displays conversion to a construction line, beam, girder, angle/keep-length and axis-only controls. This joist-copy dialog does **not** claim those untried target combinations as implemented here. Existing Substitution/Angular Offset tools remain separate. Disabled axis controls and lengthy technical explanatory blocks were not copied into the compact joist workflow. Bearing geometry and overlap validations remain authoritative: unsupported skew-bearing translations use the existing separate support-station run or connected assembly tools. A copied joist alone does not clone a separately selected bridging/dimension annotation; full mixed-object clipboard/assembly workflows remain separate. No pixel-perfect or complete original-app parity claim is made.
