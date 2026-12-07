# ADR-001 - Windows desktop and native DWG handoff

Date: 2026-09-21

Status: **Windows desktop and native DWG are decided by the user.** .NET 10 and
WPF are implemented for the grid/properties/BOM prototype. V11 integrates ACadSharp 3.8.0 as an isolated native DWG pilot adapter.
AutoCAD acceptance, customer templates and final deployment remain pending.
The MIT license is retained in the distribution; no commercial SDK purchase or
trial registration has been performed.

## Context

Phase 1 creates joist drawings and Excel BOMs. The team finishes drawings and
produces PDFs in AutoCAD. The user has explicitly required native DWG; a DXF-only
export does not meet that contract. See [the baseline](../11-phase-1-requirements.md).

## Architecture direction

Use a Windows desktop shell with a domain/rules library independent of rendering,
persistence, and DWG APIs. C#/.NET 10 with WPF is the initial implemented shell;
WPF is Windows-only according to [Microsoft's overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/).
Confirm the chosen SDK's supported host/runtime before finalizing CAD integration.

Store editable joist/project data in a versioned project model. Export ordinary
editable CAD entities where feasible so AutoCAD final detailing can proceed
without requiring our app's object plug-in. Whether the team needs custom CAD
objects or round-trip property synchronization is unresolved.

## DWG options to evaluate

| Candidate | Primary-source capability | What the spike must establish |
|---|---|---|
| Autodesk RealDWG | Autodesk documents DWG read/write APIs for C++ and .NET. The current product page lists RealDWG 2027, Windows 11, and .NET 10/Visual Studio 2026. [Product documentation](https://forge.autodesk.com/developer/overview/realdwg-api) | Compatible supported release for the target Windows/AutoCAD versions; SDK access; licence/deployment terms; how the app will render/select geometry. DWG I/O does not by itself select the editor architecture. |
| ODA Drawings SDK | ODA documents creating, editing, viewing, and saving DWG, including layers, dimensions, and standard objects. [Product documentation](https://www.opendesign.com/products/drawings) | Exact Windows/.NET package and host support, editor integration, chosen DWG version, fidelity, licence/deployment terms, and performance on supplied-style plans. |

These are candidates, not assertions that either has been integrated or that a
given pricing/licensing arrangement is suitable. Do not choose from marketing
claims alone; verify with the target files and AutoCAD installation.

## Smallest meaningful interoperability proof

1. Create full-size imperial model geometry for a few grids, supports, joists,
   tags, and dimensions, using a representative set of layers and line styles.
2. Add a 24 × 36-inch layout with a 1:96 plan viewport, plus a detail at a
   separate scale if required by the sample/template. The ratio follows the
   requested 1/8 inch = 1 foot drawing scale.
3. Write a genuine DWG through the candidate SDK. An intermediate file renamed
   to `.dwg`, a raster-only drawing, or a viewer screenshot is not a valid result.
4. On Windows, open it in the team's target AutoCAD version; inspect units,
   layer/entity types, editable text/dimensions, fonts, and plot appearance.
   Edit an entity, save, close, and reopen. Record actual findings.
5. Decide the supported DWG version, title-block/template handling, and whether
   final AutoCAD edits are only presentation edits or must affect the app model.
6. Select the SDK and runtime only after documenting the result and resolving
   access/deployment requirements.

## Present constraints

The current workspace is macOS. A project-local .NET 10.0.401 SDK is installed
under `.tools`; the core/workspace regression checks pass and the WPF code compiles
using Windows targeting references. A Windows runtime and target AutoCAD
installation have not been provided. Native DWG generation and library read-back have passed; Windows UI
execution/visual verification and target AutoCAD acceptance have not occurred. Final Windows/DWG acceptance cannot
be replaced by cross-compilation, core checks or PDF inspection. See the
[implementation backlog](../13-implementation-backlog.md).

## V11 pilot decision — 2026-10-16

Use pinned [ACadSharp 3.8.0](https://www.nuget.org/packages/ACadSharp/3.8.0),
[MIT-licensed source](https://github.com/DomCR/ACadSharp/tree/v3.8.0), behind
`DwgExporter`. It writes 2013 and 2018 files directly in the managed process.
This is a pilot implementation choice; acceptance of actual AutoCAD behavior
remains the production gate. The domain/workspace have no CAD SDK dependency.

We retain editable standard entities, source-ID metadata, inch coordinates,
project layers and a locked viewport. Default drawings use an original simple
border; importing customer DWG templates is a separate milestone. The commercial
SDK candidates remain alternatives if pilot fidelity proves insufficient.
See [the export record and acceptance checklist](../20-native-dwg-export.md).
