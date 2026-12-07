# Pinned ACadSharp source with native ATTRIB correction

This is the MIT-licensed ACadSharp **3.8.0** source at
[`3a1c66b9`](https://github.com/DomCR/ACadSharp/tree/3a1c66b9932f9e2dbfbbf3f03660c97d52e49b02),
with its pinned CSUtilities/CSMath submodule at
[`b1f53ee2`](https://github.com/DomCR/CSUtilities/tree/b1f53ee2c68143173100d031adcdb275f524aea9).
Only C# sources are included. `upstream.json` records archive checksums.
The local net10.0 project builds an unsigned dependency with informational version
`3.8.0-jd-attrib-1`. The three upstream MIT licenses are retained.

`native-attributes.patch` is the complete upstream source change. The pinned
[writer](https://github.com/DomCR/ACadSharp/blob/3a1c66b9932f9e2dbfbbf3f03660c97d52e49b02/src/ACadSharp/IO/DWG/DwgStreamWriters/DwgObjectWriter.Entities.cs)
omits the R2010+ duplicate-record policy byte after an ATTRIB's lock-position bit.
It emits the analogous byte for ATTDEF. The matching reader also omits it.
The patch stores, writes and reads that byte for ATTRIB only. It leaves other
entities and the DWG versions unchanged. No LibreDWG code is incorporated.

Independent LibreDWG 0.14 verification of both AC1027 and AC1032 outputs must show
no ATTRIB errors and nonzero, resolvable attribute text-style handles. Our own
read-back alone missed this problem, since the upstream reader and writer shared
it. See `tools/check_transfer_samples.py` and `CombinedTransferSpecs.cs`.

The project disables nullable analysis and implicit usings for upstream code,
and suppresses upstream missing-documentation and unreachable-code warnings.
Application code retains its normal warnings-as-errors policy. Existing header
and summary compatibility workarounds remain in JoistDetailer.Export.
