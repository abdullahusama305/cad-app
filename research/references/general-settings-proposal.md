# General settings proposal source map

Source: `Joist_Deck_Software_General_Settings_Specification.docx`, supplied by the user.

Authority: proposed product and CAD defaults. This document is not evidence of
the legacy application's behavior and does not establish structural design rules.

Implemented in the current project-settings foundation:

- Architectural Imperial dimensions and full-size 1:1 model geometry.
- Default 1:96 drawing scale with the listed predefined ratios available through
  exact scale denominators.
- Configurable workspace background, minor/major grid, grid/object snaps, ortho,
  polar tracking and dimension fraction precision.
- Listed sheet sizes, orientation, plotting toggles, standard CAD layer names,
  screen colors, linetypes and specified lineweights.
- Settings-only reusable project templates.
- Mouse-wheel zoom, middle-button pan, double-middle zoom extents and standard
  Ctrl+N/O/S/Z/Y commands.

Still dependent on later drawing/output phases:

- Title blocks, general-note templates, symbols, annotation fonts/heights,
  layouts, PDF/print drivers and final plot-style behavior.
- Joist component sublayers in generated native DWG geometry.
- Structural properties whose values must come from approved engineering data,
  including camber, weight, bridging and design-table selection.
