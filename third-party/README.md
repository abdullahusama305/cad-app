# DWG dependency

ACadSharp 3.8.0, MIT license. V27 builds the pinned source in
`acadsharp-patched/ACadSharp.Patched.csproj`, with a minimal native ATTRIB
writer/reader correction. See its README, upstream hashes and patch. The original
NuGet provenance remains below.
- Package: https://www.nuget.org/packages/ACadSharp/3.8.0
- Source: https://github.com/DomCR/ACadSharp/tree/v3.8.0
- NuGet repository commit: 3a1c66b9932f9e2dbfbbf3f03660c97d52e49b02
- License: ACadSharp-LICENSE.txt (included with the Windows distribution).
- Embedded CSUtilities/CSMath shared code: https://github.com/DomCR/CSUtilities;
  its MIT notice is retained in CSUtilities-LICENSE.txt.

Used only by the DWG adapter. Stored engineering dimensions remain decimal;
the adapter converts drawing coordinates to the DWG format's floating-point values.

DwgHeaderCompatibility adapts the pinned upstream header layout/mask to correct
an off-by-one section count in newly generated files. Both MIT notices also
cover this attributed implementation. See docs/20-native-dwg-export.md for
independent verification and remaining SDK/AutoCAD acceptance limitations.
