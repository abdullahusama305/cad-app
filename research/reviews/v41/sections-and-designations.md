# V41 section illustrations and designation input review

Reviewed 2026-11-11. Engineer feedback is the revision request, not an independent engineering standard. The user's later clarification identifies “Sample Project 3” in that feedback as the supplied **Complete Sample Project no.2** ZIP. No missing Sample 3 dependency remains.

## Source inspection

The following full-resolution frames were opened again during V41. The observed content is separated from the redrawing choices below. The existing extracted files retain their original hashes; `sections-source/frame-manifest.json` records this review's inputs.

| Conditions / feature | Observed reference | Files inspected |
|---|---|---|
| 600/600a/600b/600c/600d/600e: extended top chord, shoe-hole omission, beam over column | [S2V19-sample2@1:45] | `../v31/frames/S2V19-0145.png` |
| 601/601a/601c: opposing joists on a beam; 602/602a and 603/603a/603b: bearing on a joist girder | [S2V19-sample2@1:59], [S2V22-sample2@4:05] | `../v32/frames/S2V19-0159.png`, `../v32/frames/S2V22-0405.png` |
| 604a/604b/604c: wall pocket, top-of-wall extension, pocket/face difference; 605: opposing wall bearing | [S2V22-sample2@4:08] | `../v32/frames/S2V22-0408.png` |
| 605a/605b/605c, 606/606a, 607/607a: extended wall bearing, column top, face seats and terminating column | [S2V22-sample2@4:11], [S2V22-sample2@4:13], [S2V22-sample2@4:17] | `../v32/frames/S2V22-0411.png`, `0413.png`, `0417.png` |
| 608/608a, 609/609a/609b/609c: EDGE, SH and BCX at column top/edge | [S2V19-sample2@1:53], [S2V19-sample2@1:58] | `../v33/frames/S2V19-113.1.png`, `../v32/frames/S2V19-0158.png` |
| 610/611/611a: opposing/single/extended joists on beam over column | [S2V19-sample2@1:58] | `../v32/frames/S2V19-0158.png` |
| 612/613: green I-column web and joist seat; 614/614a/615/615a: bottom-chord bearing, continuous web, wall-face offset | [S2V19-sample2@1:53] | `../v33/frames/S2V19-113.17.png`, `113.20.png` |
| 616: beam lower-flange arrangement; 700/700a/700b/701: girder wall top/pocket/face/edge | [S2V19-sample2@1:53] | `../v33/frames/S2V19-113.20.png`, `113.40.png` |
| 702/702a/702b/702c and 703/703a: six different side-plate/flange arrangements | [S2V19-sample2@1:53] | `../v33/frames/S2V19-113.40.png`, `113.45.png` |
| 704/704a/705/705a and 706/706a: girder face/edge seats | [S2V19-sample2@1:53] | `../v33/frames/S2V19-113.45.png`, `113.5.png` |
| 707/707a/707b, 708a/709a, 710/710a, SP Girder / SP Joist | [S2V19-sample2@1:54], [S2V19-sample2@1:55] | `../v32/frames/S2V19-0154.png`, `../v31/frames/S2V19-0155.png` |

Some rapidly scrolled frames contain partially redrawn or repeated tiles. Adjacent stable frames were used to distinguish those display artifacts from distinct conditions. Fractional-time filenames identify the original extraction time; citation precision is one second.

## Official SJI cross-check

The official [SJI Code of Standard Practice PDF](https://steeljoist.org/wp-content/uploads/2021/05/COSP_K_LH_DLH-Series_Final_0820.pdf) was downloaded from steeljoist.org and pages 176–178 were rendered and visually inspected. Table 2.2-1 distinguishes bearing depth and seat width; Tables 2.2-2 and 2.2-3 show the bearing-seat/end-of-seat/top-chord-extension relationships. These establish the visual terminology and confirm that actual bearing conditions matter. They do **not** map the proprietary 600/700 picture numbers to connection designs. The gallery therefore retains symbolic dimension names rather than adding numerical seat sizes. No capacity tables or existing pinned engineering editions changed.

Local reference: `sections-source/sji-cosp-2020.pdf`, SHA-256 `abe5d7d1b90322268f11f219c141845a44f6acbb10fd2fc6dfabadafe02fae7a`. Rendered pages are `sections-source/sji-bearing-04.png` through `-06.png`. The actual rendered header reads **SJI COSP - 2020**; a web parser's old text-layer “2015” header is not used to identify the edition.

## Implemented changes

- All 66 existing section choices use shared, inspectable vector paths in `SectionIllustrations.cs`. The gallery and its exported review SVGs use those same paths. No bitmap screenshot crops or generic image placeholders are used.
- Wall hatching is clipped around pockets. Face-angle seats, top/edge bearings, bottom stabilizers, extended chords, paired members, I-column webs, continuous bottom-bearing webs and side-plate variants are drawn separately. Schematic EXT, SH, BD, Min Clear, BCX, EDGE and wall-face-offset labels follow the recorded families. SP Joist / SP Girder retain the source text-only tiles. [S2V19-sample2@1:53], [S2V19-sample2@1:54], [S2V22-sample2@4:08]
- Muted red member lines, gray supports, violet dimension labels, yellow girder webs, green I-column webs and the gray-beige background follow the section-picture palette in the videos. These are dialog illustrations; the new fixed model-space drafting palette is implemented separately. [S2V19-sample2@1:45], [S2V19-sample2@1:53]
- WPF uses a uniform scale and centers the complete 264×166 illustration. Resizing no longer stretches a section in one direction. Arial text remains vector text.
- Source-facing library fields and Apply/Notes/Close remain. Extra assignment shortcuts, duplicate/change-picture actions and lengthy reference explanations are under a collapsed Advanced expander. A required Reference field remains visible for a condition whose calculation basis is not established by the picture; SP bearing choice remains visible when applicable. The picture picker uses a concise tooltip instead of an extra explanatory paragraph. [S2V22-sample2@4:05]
- Designation comparison accepts upper/lower/mixed case and surrounding whitespace. Recognized names use the exact published library spelling for display (`W24x55`, `HSS8x8x3/8`, etc.); x/X separators are equivalent input. Numeric values, fractions and suffix text are not dropped or guessed. The selected AISC source record (including the separate A1085 HSS context) survives a case-only edit.
- New assignments normalize storage before marking. Existing legacy spellings are preserved during case-equivalent edits so their saved piece identities and marks do not change solely because of capitalization. Labels normalize separately; untouched project data is not silently rewritten.
- `HSS6x6`, `HSS6X6`, `hss6x6` and mixed-case forms all resolve to the same `HSS6x6` text. That incomplete section does not specify a wall thickness and does not match a complete published HSS record. It can still be retained through the explicit unverified drafting flow; case handling does not manufacture approval. Fully specified valid library records verify for all supplied steel and joist families.

## Verification and boundaries

`DesignationCaseSpecs` covers all supplied beam/channel/angle/HSS and K/KCS/LH/DLH families, incomplete and suffix-bearing names, project-specific load notation, source identity, live/bulk edits, atomic rejection, Undo/Redo, serialization, draft cancel, legacy storage and case-only automatic marking. `SectionIllustrationSpecs` covers all 66 vector/SVG outputs, bounded geometry, family-specific semantic features and variant separation. The coordinated V41 build and full regression results are recorded by the parent release process; no separate subagent .NET builds were run.

`SectionIllustrationSpecs.WriteSamples(folder)` exports all SVGs plus `index.html`. `render-section-gallery.py SOURCE DESTINATION` independently rasterizes those SVGs with librsvg and creates six contact sheets with a hash manifest. Visual review results are recorded after the generated artwork is inspected.

The drawings are deliberate schematics with unitless coordinates. Precise line offsets, label spacing and readable line widths are redrawing choices informed by the video, not measured steel dimensions. They are not manufacturer-approved fabrication details. The official SJI reference does not establish welds, bolts, plate sizes, wall-pocket design or complete connection capacities for the proprietary picture numbers. Existing unknown fields and explicit basis requirements remain unchanged. No claim of pixel-identical Windows rendering, Windows DPI execution or AutoCAD acceptance follows from the SVG review.

### Artwork review log

1. The first 66-image librsvg render was inspected across six contact sheets. This caught collisions between opposed short EXT/SH captions, crowding between EDGE and Min Clear, and an extra opposite-side girder-web segment in single joist-on-girder pictures.
2. Caption placement now follows the source's outboard short-dimension convention, edge labels use separate rows, and single-bearing girder sketches retain only the applicable web segment. A regression checks opposed-label separation and single/paired web extent. Final compiled render inspection is recorded below once the coordinated build is complete.
3. After the parent confirmed a fresh zero-warning build containing those corrections, the already-built Specs DLL was invoked in `--write-section-gallery` mode. All **66** SVGs were rasterized again and all **six** final contact sheets were opened and inspected. Opposed captions are separate, edge labels are readable, and the single-bearing web correction is present. No clipping, stretched geometry, missing glyph blocks or incomplete condition pictures were observed in this render. This is shared-vector visual QA, not Windows UI execution.

Final visual review: `section-gallery-visual-review.json`. Standalone gallery: `../../../outputs/v41-verification/section-gallery-finalreview/index.html`. Contact sheets: `section-gallery-rendered/contact-01.png` through `contact-06.png`. `section-gallery-rendered/render-manifest.json` records each SVG/PNG hash and the visual-review record pins the compiled Core DLL and source file hashes.
