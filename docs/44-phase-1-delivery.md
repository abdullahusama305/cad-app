# V34 — Section rules, beam records, sample BOM and Windows setup

2026-11-02. This increment closes several software gaps. **It does not constitute Phase 1 engineering or Windows/AutoCAD acceptance.** See the requirement-by-requirement [acceptance record](41-phase-1-acceptance.md).

## Delivered

- Editable formulas and rounding for section EXT, C, SH and BCX; previewed library revisions update following ends atomically, preserve fixed revisions and trigger re-marking when resolved properties change. The same values persist and export.
- Beam gauge, stud quantity/spacing/symbol, U orientation, HSS dimension-inversion flag and left/right levels. Save/reopen, property drafts, undo, native DWG XData and a Beam Details workbook tab retain these entered records.
- A first `Joist BOM Print` tab for the app's Excel export and deliverable packages. Its black table uses four sequence columns, quantity, mark, designation, slope, EXTL/reference/EXTR, both types/clearances/depths/holes/chord extensions, OAL and notes. Additional sequences receive continuation blocks without double-counting quantities. The existing review tabs remain available.
- The Charlotte sample now records all 18 printed BOM rows' end columns and the 14 supplied note definitions. Exact signed lengths, 91 joists, negative clearance, zero dimensions and unknown hole/extension fields are retained. `DT` has no definition on the supplied note page and remains unresolved.
- A per-user Windows setup EXE with embedded runtime/application, manifest/hash verification, Desktop/Start menu shortcuts and an uninstall entry. The portable ZIP is also available.

## Evidence and implementation choices

The beam dialog visibly contains Gauge, U Near/Far/Top/Bottom orientation, HSS inversion, stud quantity/calculation/symbol/spacing, endpoint attachment/level and drawn-length controls. This release adds the entered fields listed above; it does not implement the source's stud calculation, level-ID attachment or drawn-length percentage semantics. [S2V11-sample2@3:15]

The source section library shows an F field and rounding buttons. Our bounded arithmetic editor is an explicit rebuild design; the recordings do **not** establish the original F grammar, default formulas or exact signed-rounding policy. Existing picture selection, K/LH columns and compact library layout remain. [S2V19-sample2@1:25]

The print schedule follows the visible Charlotte BOM field order and black grid, not an unavailable original Excel template. Page 2 establishes the row values; page 4 establishes the note text, including visually recovered SD2. It does not establish formula internals or a complete CAD placement model. [PCLT-BOM pp.2,4]

The captured evidence and source hashes are in `research/reviews/v34/review-index.json`. No new structural sizing or manufacturer defaults were inferred from screenshots.

## Rules contract

Open **Libraries → Smart sections gallery → Rules…**, or any Rounding button. Available inputs are raw decimal inches: `EXT`, `C`, `SH`, `BCX`, `BD`, `FACE`, `EDGE`, `OFFSET`, `TH`, `TH2`. Expressions accept decimal literals, `+ - * /`, unary signs and parentheses. Example: `EXT + OFFSET`. There are no functions, scripts or external access. Expressions are bounded to 256 characters/32 nesting levels.

All formulas read the original inputs simultaneously. Formula results pass through the selected reference/face conversion, then rounding. Missing inputs reject the operation; blank is not zero. Literal/arithmetic precision loss and inexact decimal division reject rather than silently round. Rounding increments use normal architectural input such as `1/8"`:

- Exact keeps the value.
- Nearest rounds ties away from zero.
- Up rounds toward positive infinity.
- Down rounds toward negative infinity.

For example, at 1/8-inch increments, −1.07 inches rounds Up to −1 inch and Down to −1.125 inches. These definitions are visible in the dialog. Pictures without SH reject SH rules. A picture change resets formulas and rounding and displays that reset in the draft message; re-enter applicable rules before applying the revision.

The new fields require native project schema 20. Older projects remain readable; projects using these features require V34 or later to preserve them.

## Test exercise

1. Open **? → Load Phase 1 rules and beam study**. This is synthetic drafting data with unverified designations; use Draft export.
2. In the section gallery inspect G-WALL r2. Its formula is `EXT + OFFSET`, rounded Down to 1/8 inch. Raw EXT = 2 inches, OFFSET = −1/2 inch and face distance = 6 inches produce resolved EXT = −4 1/2 inches.
3. G1 follows r2 and has OAL **82′-6 1/2″**. G2 keeps r1 and OAL **82′-7″**. They have separate marks, quantity one each. Edit/revise, preview, apply and undo to check propagation and mark changes.
4. Open beam B1 properties. Gauge = 3 1/2 inches, studs = 12, spacing = 12 inches, symbol = S1, orientation = Near, levels = 12 feet / 12 feet 6 inches. These record entered properties; they do not calculate capacity, a stud pattern or attached-member slope.
5. Export Excel; inspect Joist BOM Print, Section Rules, Beam Details and Girder Section Assignments. Save/reopen the project and compare.
6. Load Charlotte and export Excel. Compare its 18 rows and 91-piece total with the supplied PDF. This sample does not reconstruct the roof placement or demonstrate structural adequacy.

Ready-made files are in `Sample-DWG/phase1`. The Windows UI harness includes captures through **146**, covering the study, gallery, formulas and beam dialog. The harness has been compiled, not executed on this Mac.

## Install and remove

Run `JoistDetailer-Setup-v34.exe` on x64 Windows. It installs under `%LOCALAPPDATA%\Programs\JoistDetailer\0.34.0`, needs no administrator account and includes .NET. It verifies every packaged file before moving the staged folder into place. A repeated install checks the existing version; modified application files are not overwritten silently. Older version folders and user-created projects remain.

Windows Settings → Apps → Joist Detailer 0.34.0 invokes the uninstaller. It removes unchanged packaged files and shortcuts targeting this version; modified files and projects are retained. Setup, shortcuts, launch and uninstall still need an actual Windows pilot. Both application and setup are unsigned; no signing certificate is available in this workspace.

Portable alternative: extract **all** of `JoistDetailer-Windows-CAD-v34.zip`, then run `JoistDetailer.exe` at its root beside README-FIRST.txt. A Windows executable does not run directly on macOS.

## Verification and limits

**744 regression checks pass.** These include exact formula/rounding boundaries, missing-input rejection, revision propagation/fixed ends, atomic failure, schema/undo, sequence total conservation, unsafe installer paths, payload integrity and preservation of existing projects.

**34 native DWGs** pass independent LibreDWG checks; **seven workbooks** pass independent openpyxl checks. The new study verifies native beam metadata, raw/resolved rules, girder split marks/lengths and every printed Charlotte end column/note. Both new print worksheets were rendered and inspected; their cached totals agree with independent workbook recalculation. Published model/export binaries are hash-matched to the tested binaries. Package and installer evidence is in Verification/ and the dist verification reports.

Still open: supported-series/load-case and fabrication rules beyond the stated table screening; automatic bridging sizing/locations; remaining video semantics and full sample-job replay; Windows UI/input/DPI/recovery/performance and installer execution; target AutoCAD editing/plotting/save/reopen; detailing-team acceptance. Recorded fields, a passing parser or a successful independent DWG read do not close those gates. Deck remains Phase 2.
