# UI inventory

Built from OCR of keyframes — **not** from re-watching. `grep` the index:

```bash
grep -ri "bridging" research/sessions/*/ui-strings.tsv
```

41 keyframes of the 5-minute sample yielded **2,283 OCR'd text items / 399
distinct UI strings**, in 17 seconds. Everything below came from that index
before the narration was even transcribed.

## Application

- **Joist Modeler** — Win32 desktop app, classic **menu bar**, no ribbon
- Project files `*.jm2`; **templates** `*.jmt` — filter reads
  `Joist Modeler Files (*.jm2;*.jmt)` `[V01-sample@2:14]`
- Title bar: `<path>\<PO>.jm2 - Joist Modeler` `[V01-sample@3:14]`
- Sample job: client **JOIST USA LLC**, project **5 CAMP MORRIS**, `PO# 405`
  `[V01-sample@2:14]`

Menu-bar app of this vintage is useful competitive information: it sets the UX
bar, and hints at a long-lived codebase whose behaviour is accreted rather than
designed.

## Top-level menus  `[V01-sample@3:28]`

`File` · `Edit` · `Option` · `Libraries` · `Preferences` · `Update` · `Tools` ·
`Display` · `Administration` · `?`

## `File`  `[V01-sample@1:50]`

| Item | Shortcut | Status-bar hint | Notes |
|---|---|---|---|
| New | | *Creates a new document* | |
| Open… | `Ctrl+O` | *Opens an Existing Document* | |
| Close | | | |
| Save | `Ctrl+S` | *Saves Active Document* | |
| Save as… | | *Saves Current Document Under a New Name* | |
| Save as Template… | | *Saves document as template* | → `*.jmt`. Freezes project properties across jobs — `Detailing Method`=US, `Mark to display`=Erection, loading=ASD `[V01-sample@2:40]` |
| File repair… | | | `.jm2` corrupts often enough to ship a tool for it |
| Properties… | | *Document properties* | *"tells you where the file is saved… the file name and the location"* `[V01-sample@3:17]`. Also Creation version, Last saved version, comments, **Send Trace by Email** `[V01-sample@3:20]` |
| Print… | `Ctrl+P` | *Print Active Document* | |
| Import | ▸ | | `*.dwg` picker observed `[V01-sample@4:26]` |
| Export | ▸ | | → *Lists to Export* `[V01-sample@3:49]` |
| List | ▸ | | **the bill of materials.** *"List is basically bill of materials"*; output is *"kind of an Excel sheet"* `[V01-sample@3:30]` |
| CAD software transfer | ▸ | | → *Drawings Transfer to CAD software* `[V01-sample@4:26]` |
| Quit | | *Closes Application* | |

## Preferences and entity/settings inventory

Correction after direct frame review, 2026-09-23: **General Information is under
Preferences, with Ctrl+I**, followed by Drawing Parameters and entity/display
preferences. The earlier OCR inventory attributed this block to Option; OCR
strings alone do not establish the parent menu. `[V01-intro@2:39]`
The table below retains the earlier strings as an inventory, not a verified
single-menu hierarchy. `[V01-sample@2:39]`

**This menu is the domain model.** Each item is a settings/definition screen for
one modelled thing, which tells us what the software knows about:

| Item | What it implies |
|---|---|
| General Information… | order/project header — see below |
| **Joists…** | core entity |
| **Girders…** | joist girders are modelled separately from joists |
| **Bridgings…** | bridging is a first-class entity, not a derived attribute |
| **Deck** | **steel deck too** — this is not a joists-only package |
| **Concrete Wall…** | supports/bearing conditions are modelled |
| Dimensions… | dimensioning style |
| Lines and Leaders… | annotation style |
| Revision Clouds… | revisions are a real feature |
| Drawing Parameters… | sheet/drawing setup |
| **Anchor clips calculation…** | a *calculation* screen — belongs in `docs/05` |
| **Bolts calculation…** | ditto |
| List Preferences… | BOM output configuration |
| BIM Transfer… | Revit/Tekla-class interop |
| Smart Sections… `[V01-sample@4:17]` | auto-generated sections — likely a marquee feature |
| Plan… `[V01-sample@4:17]` | plan generation |

## `General Information` dialog `[V01-sample@2:42]`

The order header. Every label here is an attribute of the top-level aggregate.

**Parties:** `Customer:` · `Architect:` · `Engineer:` · `Checker:` ·
`Detailer:` · `Detailing Office:` · `Fabrication Plant:`

**Identity:** `Project Name:` · `Project No.:` · `Location:` *(values seen:
`MAGNA`, `POINT OF ROCKS`, `OLD GREENWICH, CT`)*

**Dates:** `Project Starting Date:` · `Date Sent for Approval:` ·
`Date Sent for Use:` · `Checking Date:` — resolves `Q7`

**Scope toggles:** `Steel` · `Steel Deck` · `Joists` · `Bridging` · `Deck`

**Materials:** `Grade:` · `Paint:`

**Method:** the directly reviewed General Info frame shows U.S./Canada detailing
choices and ASD/LRFD loading choices. The earlier OCR reading `ASD / Design`
was unreliable. Visible choices do not establish their calculation rules.
`[V01-intro@2:42]`

**Numeric behaviour:** `Accuracy of Joist Length:` — **this is the rounding rule**
predicted in `docs/05`, and it is user-configurable. Capture its options.

**Output:** `Unit of Measure:` `Imperial` · `Exported Unit of Measure:` *(so
export units differ from working units)* · `Additional Title Boxes:` ·
`TJ label text:` · `List Only` · `List by Division` · `AutoCAD Transfer` ·
`Transfer to DESGO` · `Library Export`

## `Update` — library maintenance `[V01-sample@3:28]`

| Item | Notes |
|---|---|
| Import Data from BIM Software… | inbound BIM |
| Project Information Importation | |
| **Bridging Types File Update** | libraries are *files*, updated in place |
| **Hole File Update** | |
| **Material File Update** | |
| Autocad … | |

So the reference data is file-based and separately versioned — consistent with
the "tables are data, not code" rule in `docs/05`. **Get copies of these files.**

## Lists / output `[V01-sample@3:32]`

- `Joists bundles list…` · `Bridging Bundles List…` · `Standard List…`
  `[V01-sample@3:34]` — **bundles are shipping units**, as expected
- `Desgo (Joists/Bridging Bundles)…` · `Desgo…` · `Deck SPM`
- `Export Data to BIM Software…`
- `Lists to Export` dialog: `DeckList`, unit `Imperial`, `Options…`
  `[V01-sample@3:49]`
- `Division to Transfer - Selected Lists` `[V01-sample@3:54]` — two-pane
  `Add →` / `Add All →→` / `← Remove` / `← Remove All`, over **`Division`**
- `Printing Options` `[V01-sample@3:57]`: `Order` · `Selection` · `Exclude` ·
  `Print description sheet` · `File Name`

**`Division` is a structural concept we had not anticipated** — orders subdivide
into divisions, and lists/transfers are scoped per division. Add to the domain
model.

**DESGO** is a downstream system this feeds joist and bridging bundles into.
Find out what it is — if it is the production/manufacturing system, then Joist
Modeler is the middle of a pipeline, not the end of one, and that changes what
"done" means for us.

## `Drawings Transfer to CAD software` `[V01-sample@4:26]`

The DWG output path, and the most concretely-specified screen in the sample.

- `Drawings to transfer` list, columns `(MODEL/LAYOUT)` and `File Name`
- Rows seen: `DeckPlanPage`, `BASEMENT DECK PLAN`, `DECK SECTIONS`, `Level`
- `Template File:` · `Default Title Block` · `Add drawing office address`
- `Directory:` · `File Name:`
- `Dimension` · `Dimensions labels` ·
  `Above (labels are not grouped with the dimension)`
- `Open CAD software automatically by default`
- Source DWG seen: `…\Downloads\...M Deck Plan (2) (1).dwg`

Partially answers `Q3`: **standalone application that writes DWG and launches
the CAD app**, rather than a plugin hosted inside it. Confirm the import
direction separately.

## Canvas `[V01-sample@0:00]`

Dark background plan view. Joists **magenta**, dimensions **yellow**, callouts
boxed white (`1A1 6 @ 24'-6"`, `1A2 7 @ 22'-2"`, `1A3 4 @ 4'-10"`). Sample bay
about `24'-11"` × `22'-3"`. Status bar reads `Ready`.

## Keyboard shortcuts

Ask for the reference sheet. Shortcut usage is invisible on screen and reveals
which operations are high-frequency — which is what we optimise for.

| Keys | Action | Source |
|---|---|---|
| `Ctrl+O` | Open | `[V01-sample@1:50]` |
| `Ctrl+S` | Save | `[V01-sample@1:50]` |
| `Ctrl+P` | Print | `[V01-sample@1:50]` |
