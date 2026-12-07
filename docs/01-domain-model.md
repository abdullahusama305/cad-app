# Domain model

**2026-09-21 update:** the supplied engineer response confirms designation
selection/validation and note-sensitive piece marking as Phase 1 requirements.
See [the current baseline](11-phase-1-requirements.md) and
[sample field map](12-sample-project-review.md). Earlier unanswered hypotheses
below are retained as research history; the new requirements take precedence.

**This is the actual product.** The UI is a skin over it. Get the model right and
screens are cheap to change; get it wrong and every screen is wrong.

## How to build this from videos

Watch what the software lets the user **edit**, and what it lets them **reuse**.
Editable fields are attributes; reusable things are entities; anything with an
identifier the user types or reads aloud is an aggregate root.

The `Option` menu turned out to be the fastest route in — it is one settings
screen per modelled thing, so it reads as a table of contents for the schema
`[V01-sample@2:39]`. A sample **bill of material** and a sample **`.jm2`** would
beat any recording; ask for both.

## Entities

Derived from the `Option` menu and the `General Information` dialog. These are
**observed as named concepts in the UI**; their attributes and relationships are
mostly still inferred.

| Entity | Evidence | Source |
|---|---|---|
| Order / Project | `General Information` dialog; one `.jm2` per `PO#` | `[V01-sample@2:42]` |
| **Division** | `Division to Transfer - Selected Lists`; `List by Division` | `[V01-sample@3:54]` |
| Joist | `Option > Joists…` | `[V01-sample@2:39]` |
| **Girder** | `Option > Girders…` — modelled separately from joists | `[V01-sample@2:39]` |
| **Bridging** | `Option > Bridgings…`; own bundle list; own type library | `[V01-sample@2:39]` |
| **Deck** | `Option > Deck`; `DeckList`; `DECK SECTIONS` | `[V01-sample@2:39]` |
| **Concrete Wall** | `Option > Concrete Wall…` — supports are modelled | `[V01-sample@2:39]` |
| Bundle | `Joists bundles list…`, `Bridging Bundles List…` | `[V01-sample@3:34]` |
| Plan / Page / Level | `DeckPlanPage`, `BASEMENT DECK PLAN`, `Level` | `[V01-sample@4:26]` |
| Drawing / Sheet | `Drawing Parameters…`, `Default Title Block` | `[V01-sample@2:39]` |
| Revision | `Option > Revision Clouds…` | `[V01-sample@2:39]` |
| Hole | `Hole File Update` | `[V01-sample@3:28]` |
| Material | `Material File Update`; `Grade:`, `Paint:` | `[V01-sample@3:28]` |
| Anchor clip, Bolt | `Anchor clips calculation…`, `Bolts calculation…` | `[V01-sample@2:39]` |

**Two corrections to our first guess, both from the menus:**

1. **This is not joists-only.** Deck, girders, bridging and concrete walls are
   each first-class. Scope is wider than assumed — see `docs/07`.
2. **`Division` exists** and we had not predicted it. Orders subdivide, and
   lists/transfers/prints are scoped per division. It sits between `Order` and
   the physical items, and it changes identity and rollup logic everywhere.

## Provisional structure — NOT YET EVIDENCED

Hypothesis to confirm or kill. Marked so it can never be mistaken for observation.

```
Client ──< Order (PO#)                     "JOIST USA LLC / 5 CAMP MORRIS / PO# 405"
             ├── GeneralInformation        parties, dates, method, units, accuracy
             ├──< Division                 <-- unpredicted; scopes lists & transfers
             │      └──< Plan (Level)
             │             ├──< JoistRun ──< Joist   ── Designation, span, seat, camber
             │             ├──< Girder
             │             ├──< BridgingRun
             │             ├──< DeckArea
             │             └──< ConcreteWall         (bearing/support)
             ├──< Bundle ──> Joist | Bridging        shipping units
             ├──< Drawing ──< Page ──  TitleBlock, Revision
             └──< List (BOM)                          per division
Libraries (files) ──  BridgingTypes, Holes, Materials
Downstream        ──  DESGO (joist & bridging bundles), BIM, AutoCAD
```

## `Order` attributes — observed `[V01-sample@2:42]`

Every label in `General Information` is an attribute. Grouped:

- **Parties:** Customer, Architect, Engineer, Checker, Detailer, Detailing
  Office, Fabrication Plant. *Seven party roles* — this is workflow-bearing
  metadata, not decoration, and it implies approval routing.
- **Identity:** Project Name, Project No., Location
- **Dates:** Project Starting, Sent for Approval, Sent for Use, Checking — a
  four-date approval lifecycle
- **Scope flags:** Steel, Steel Deck, Joists, Bridging, Deck
- **Materials:** Grade, Paint
- **Method:** Detailing Method; `ASD` / `Design`
- **Numeric:** **Accuracy of Joist Length** — rounding is configurable per order
- **Output:** Unit of Measure, **Exported Unit of Measure** *(export units are
  independent of working units)*, Additional Title Boxes, TJ label text, List
  Only, List by Division, AutoCAD Transfer, Transfer to DESGO, Library Export

## Structural questions that change everything downstream

- **Is the plan the source of truth, or the item list?** Does editing a list
  update the plan, or only plan → list? Biggest fork there is (`Q2`).
- **Is `Joist` an instance or a mark?** Does `1A2 7 @ 22'-2"` mean seven rows in
  the model, or one row with `qty = 7`? Decides whether one joist in a group can
  vary without splitting the mark — a real detailing need.
- **Is a mark scoped to a plan, a division, or an order?** Determines identity
  and whether marks can collide (`Q4`).
- **Is the designation chosen or solved for?** See below.
- **What is `Division`, really** — a building, a phase, a shipment, or a billing
  unit? Everything above it and below it depends on the answer (`Q17`).

## The computational core

The presence of **`ASD` / `Design`** as a project-level method, plus
**`Anchor clips calculation…`** and **`Bolts calculation…`** as their own
screens, says this software calculates rather than merely draws
`[V01-sample@2:39]`.

If it also **selects** joist designations from span and loading, that solver is
the product and everything else is packaging: a constrained lookup over SJI load
tables for the lightest designation satisfying span, load and depth limits.

Ask explicitly and early: *does it tell you which joist to use, or do you tell
it?* The answer decides the team, the timeline and the liability posture (`Q1`,
`B7`). Same question for bridging rows and camber, both table lookups.

## Units

Imperial, feet-inches-fractions: `24'-11"`, `22'-2"` `[V01-sample@0:00]`. US
market, SJI governing.

- Store canonically as **integer thousandths of an inch** or fixed-point decimal.
  Never store feet-inch-fraction strings; never use floats for dimensions that
  get summed into tonnage that has to reconcile on a purchase order.
- Feet-inch-fraction **parsing and formatting** is a real component with its own
  tests. Budget for it; don't let it get reinvented in a view layer.
- **Working units and export units are separate settings.** Unit conversion
  happens at the boundary, so it needs to be a boundary concern in our design
  too, not sprinkled through the model.
- Weights in lb/kips, loads in PLF/KLF. Record the unit on every attribute — an
  unlabelled number is a future defect.
