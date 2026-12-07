# Recovery format compatibility and acceptance

This document records an implementation defect and its regression coverage. It is not a claim about an observed video workflow or evidence that Windows was executed on the development Mac.

## Defect and correction

An older project can remain at schema 1 in memory while the user adds newer features. Ordinary project save already calculates the minimum required schema on an immutable copy. Recovery save previously serialized the original in-memory schema directly. For example, a new bearing offset or automatic-marking policy could be present inside a recovery document whose embedded project still advertised schema 1. An older installed app could therefore accept that document and ignore data fields that it did not know.

`ProjectStorage.PrepareForStorage` is now the shared internal preparation boundary for ordinary save and recovery save. The existing feature predicates remain authoritative; the helper returns the prepared snapshot without JSON serialization or a second deserialization. `ProjectRecoveryStorage.Serialize` replaces only the embedded project on a copied recovery record before writing it. The recovery container remains schema 1; an embedded project requiring V38 features advertises schema 24. A genuinely legacy project remains at its original supported schema.

This change preserves the recovery timestamp, original project path, exact decimal geometry, piece marks, source catalog and evidence. It does not change the live workspace snapshot, dirty state or undo/redo history. Recovery still opens as unsaved work, and a subsequent normal Save makes that project authoritative.

## Shared recovery directory

Installed versions use `%LOCALAPPDATA%\JoistDetailer\Recovery`. A separate directory per version is unnecessary for new checkpoints: the embedded project schema is the compatibility boundary, and project validation rejects unsupported future versions. `MainWindow.OfferLatestRecovery` skips a recovery it cannot load without deleting that file. It can still offer an earlier compatible checkpoint from the same directory.

The correction applies to newly written checkpoints. It cannot retroactively change an already existing checkpoint that was written with an understated schema by an older build. Opening and editing such a project in the current app followed by autosave writes the correct minimum schema. No destructive cleanup or automatic rewrite of unrelated checkpoint files is added.

## Regression coverage

`tests/JoistDetailer.Specs/RecoveryVersionSpecs.cs` adds ten checks, run by the existing regression runner:

| Check | Expected behavior |
|---|---|
| Schema-1 project plus automatic marking | Embedded project promoted to 24; complete canonical data retained |
| Schema-1 project plus catalog schema 3 | Project promoted to 24; catalog evidence retained exactly |
| Schema-1 placed Charlotte car-wash fixture plus bearing offsets | Project promoted to 24; physical placement, decimal offsets and marks retained |
| Empty legacy and 91-piece legacy customer BOM | Stay schema 1; customer quantity remains 91 |
| Timestamp and original path | Full timestamp precision, offset, absolute path and null-path case retained |
| Saved live workspace | Autosave changes neither object identity nor clean/undo/redo state |
| Edited placed project | Recovery reopens the exact 11-piece edited snapshot as dirty; normal save/reopen matches; original undo remains intact |
| Future recovery container and future embedded project | Both read and write reject unsupported versions |
| Failed replacement checkpoint | Previous valid bytes remain unchanged; no temporary file remains |
| Future file in shared directory | Rejected read leaves the file untouched |

Run the registered tests with the repository .NET wrapper:

```sh
bash tools/dotnet.sh run --project tests/JoistDetailer.Specs/JoistDetailer.Specs.csproj -c Release
```

The release regression log establishes the execution result. These checks exercise the same core storage and workspace recovery APIs used by the desktop. They do not simulate timer scheduling, a forced Windows process crash or the Windows recovery prompt.

## Available-host acceptance boundary

The development host is macOS ARM64. Core/workspace regressions, real file save and recovery, package extraction/hash verification, native DWG decoding and independent workbook/customer checks can execute there. The installed host tools do not include Windows, WPF, AutoCAD Core Console or a Windows compatibility runtime. This is an execution limitation, not an additional feature requirement.

The shipped `Review-Windows-UI.cmd` and `Review-AutoCAD.ps1` helpers prepare target-host evidence. WPF launch and visual capture require Windows. AutoCAD's own open/AUDIT/save/reopen requires its actual Core Console; the independent DWG decoder does not stand in for that application. Native mouse/zoom/DPI usability and civil-engineer drawing acceptance remain separate from the software checks in this document.
