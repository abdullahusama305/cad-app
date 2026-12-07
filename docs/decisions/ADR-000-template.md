# ADR-000 — <title>

- **Status:** proposed | accepted | superseded by ADR-###
- **Date:**
- **Deciders:**

## Context

What's true, what's forcing a decision now, which open questions are still open.
Cite the research (`[V03@04:12]`).

## Options

| Option | Pros | Cons | Cost to reverse |
|---|---|---|---|

## Decision

What we're doing, and the single reason that decided it.

## Consequences

What becomes easy, what becomes hard, what we've committed to.

## Revisit if

The specific fact that, if it changed, would reopen this.

---

## The decisions to make early (each gets its own ADR)

1. **Plugin or standalone** — depends on `Q3`. Changes everything.
2. **Market / standard** — depends on `Q1`. Changes the whole rules engine.
3. **Geometry representation** — parametric shape codes vs explicit coordinates.
4. **Drawing ↔ model direction of truth** — depends on `Q2`.
5. **Dimension storage type** — integer mm / fixed-point decimal, never float.
6. **Desktop or web.** Detailers work on Windows workstations with existing CAD
   installs; that pulls hard toward desktop regardless of what's fun to build.
