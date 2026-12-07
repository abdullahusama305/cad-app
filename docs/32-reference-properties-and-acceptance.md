# V23 — published section properties and acceptance evidence

Implementation report, 2026-10-26. This describes the rebuilt app and its verification, not additional claims about the original application.

## Completed on the Mac

| Work | Result |
|---|---|
| Published AISC properties | All 1,904 source selections captured from 238 pages. 14,389 numeric dimensions/areas/weights reconciled against retained rendered HTML. |
| Source identity | Exact selection, displayed heading, material context, source field, raw value, URL and snapshot hash retained. Six selection/heading differences recorded explicitly. |
| Drawing width | Verified source width supplies the drawing when the manual override is blank. Changing a verified section updates the derived width; undo restores it. Stale or unmatched evidence yields unknown. |
| HSS contexts | Selecting an A1085 record retains that exact record through verification, snapshot refresh, save and reopen, even when an A500 record has the same designation. |
| Property editor and Excel | Support dialog shows published dimensions. Support Schedule separates override, effective drawing width and source. Designation Audit separates published properties from entered dimensions and calculated lengths. |
| Windows review harness | Adds published-property dialog and five zoom captures; records actual DPI, DIP size, pixel size, version and process architecture. Model serialization must remain unchanged after zoom. |
| AutoCAD review helper | `Review-AutoCAD.ps1` works on copied samples, audits without repairing, saves, reopens in a second Core Console process, and retains logs/hashes. It requires a local licensed AutoCAD installation. |
| Video coverage | All 51 machine transcripts read; all 51 chronological contact sheets inspected, comprising 950 sampled frames. Coverage includes source hashes and exact timestamps. |

The [approved AISC dimensioning tool](https://www.aisc.org/aisc/solutions-center/structural-steel-dimensioning-tool/) supplies drafting properties. Rounded detailing fractions are labelled as such. They are not substituted for unrounded structural design dimensions. Nominal depth is not inferred from an AISC name. The existing 346 SJI name records and limited 6,158-row K/LH ASD screening retain their separate scope.

Missing source fields remain absent: 185 fields display `-`. Composite gages and two anomalous source values (`3-1.2` and `3-4/9`) remain in the raw capture for review instead of becoming fabricated scalar dimensions. The complete list is in `Verification/independent-properties-check.json`. Source dimensions alone do not establish section, connection or load suitability.

## Reproduce the checks

```sh
python3 tools/build_approved_designations.py
python3 tools/check_published_properties.py --report outputs/v23-verification/independent-properties-check.json
bash tools/dotnet.sh build JoistDetailer.slnx -c Release --no-restore
bash tools/dotnet.sh tests/JoistDetailer.Specs/bin/Release/net10.0/JoistDetailer.Specs.dll --write-v22-samples outputs/dwg-v23
```

The sample-writer switch retains its V22 name; it emits the current implementation's samples. V23 is version `0.23.0`, project schema 11. Older source hashes become stale: use **Tools → Approved designation library → Verify project** to refresh exact records. This does not approve structural suitability.

## Windows and AutoCAD acceptance

Windows is not required for implementation, cross-compilation, model regression tests, or independent DWG/Excel checks. It is required to execute this WPF app and verify native pointer/keyboard, font, zoom and DPI behavior. AutoCAD is required to establish AutoCAD's own interpretation, regeneration, editing, saving and plotting. Neither is installed on the current build host; neither acceptance result is claimed.

1. Extract `JoistDetailer-Windows-CAD-v23.zip` on x64 Windows. Keep Samples and ThirdParty beside the EXE. Open **? → Load V22 review improvements demo**; that demo is also used by V23.
2. Run `Review-Windows-UI.cmd` at 100%, 150% and 200% display scaling. Each run creates a unique folder and records actual DPI. Inspect stages 86 and 87 in addition to the existing stages. The helper does not change Windows display settings.
3. Test mouse wheel zoom, pan, selection, drag grips, F2/F4, Escape, table edits, undo, save and reopen manually. The capture harness does not simulate the complete pointer/keyboard workflow.
4. In PowerShell, run `& .\Review-AutoCAD.ps1 -CoreConsole 'C:\Program Files\Autodesk\AutoCAD 2026\accoreconsole.exe'`, substituting the installed version's path. The script is source-reviewed but has not been executed here. It changes no execution policy or security settings. AutoCAD's English audit summary, completion marker and process exit must all pass; missing evidence is not success.
5. Inspect `%LOCALAPPDATA%\JoistDetailer\AutoCAD-Review` for reports. The two passes audit/save and reopen/audit/save copies. Open drawings interactively, edit a dimension, regenerate, save/reopen and plot a sheet. Interactive edits and plotting are explicitly outside the helper's result.

The helper follows Autodesk's [Core Console command-line interface](https://blog.autodesk.io/getting-started-with-accoreconsole/) and [AUDIT command behavior](https://help.autodesk.com/cloudhelp/2025/ENG/AutoCAD-Core/files/GUID-62DDB935-61B1-49DA-8238-3EF1CC45259B.htm). It does not automatically repair errors or treat an exit code alone as acceptance.

## Video review limits and follow-up matrix

See [coverage and contact sheets](../outputs/v23-verification/video-review/README.md). This turn reviewed the entire transcript archive and a chronology sampled every 15 seconds plus the final frame of each video. It did not perform continuous audiovisual viewing. Machine transcript wording, especially repetitive quiet sections, is not promoted to verified engineering rules. Targeted earlier evidence remains in the research sessions.

| Original workflow evidence | Rebuild coverage / remaining acceptance |
|---|---|
| Column/beam property and section editing [S2V11-sample2@0:45] [S2V12-sample2@0:45] | Published width now resolves from exact source data. Check the live property dialog and label/geometry appearance on Windows. |
| Label visibility editing [S2V13-sample2@1:30] | Implemented label controls; live selection/visibility parity needs acceptance. |
| Joist grouping and custom dimensions [S2V17-sample2@0:00] [S2V17-sample2@1:16] | Group bars and measured dimensions exist. Custom displayed measurement replacement requires a dedicated behavior review; a caption is not equivalent. |
| Bridging placement and material/category editing [S2V17-sample2@2:30] [S2V17-sample2@3:15] | Manual/linked rows, categories, planes and schedules exist. Automatic engineering row counts and manufacturer sizing are not established by this review. |
| Smart-section gallery and BOM edits [S2V19-sample2@1:45] [S2V23-sample2@2:15] | Revisioned templates, end records and live BOM exist. Complete manufacturer detail calculations and exact template fidelity remain open. |
| Equipment/reference geometry and text [S2V27-sample2@2:30] [S2V27-sample2@3:15] | Equipment/opening rectangles and text exist. Dedicated ellipse/line/reference-point workflow parity still needs detailed implementation review. |
| CAD-transfer and note assignment [S2V28-sample2@2:30] [S2V29-sample2@1:30] | Native DWG, plan packages and note library exist. Customer AutoCAD/template acceptance remains open. |
| Marking and BOM updates [S2V30-sample2@1:45] [S2V31-sample2@0:30] | Automatic marking/re-marking and BOM regression checks exist. Complete recorded job acceptance remains pending. |

The remaining acceptance items are therefore not all environment-related. Continuous audiovisual review, complete original-workflow parity, customer template fidelity and full engineering/manufacturer rules remain open. V23 is an unsigned portable development build, not a fully signed-off engineering release. Deck retains its agreed Phase 2 scope.
