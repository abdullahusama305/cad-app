using System.Buffers.Binary;
using System.Text;

namespace JoistDetailer.Export;

/// <summary>
/// ACadSharp 3.8.0's AC18-family writer counts one fewer section page than it writes.
/// Normalize both checked header copies before read-back or publishing the file.
/// Layout/mask: upstream DwgFileHeaderWriterAC18 and DwgCheckSumCalculator (MIT).
/// See docs/20-native-dwg-export.md; never apply this to imported/customer DWGs.
/// </summary>
internal static class DwgHeaderCompatibility
{
    internal static void NormalizeGeneratedFile(string path)
    {
        const int headerOffset = 0x80, headerSize = 0x6c;
        using var file = new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None);
        var signature = new byte[6]; file.ReadExactly(signature);
        if (Encoding.ASCII.GetString(signature) is not ("AC1027" or "AC1032"))
            throw new InvalidOperationException("Unexpected DWG version during header verification.");
        file.Position = headerOffset;
        var encoded = new byte[headerSize]; file.ReadExactly(encoded);
        var header = encoded.ToArray(); Mask(header);
        if (Encoding.ASCII.GetString(header,0,12) != "AcFssFcAJMB\0")
            throw new InvalidOperationException("Unexpected DWG section header.");
        uint Read(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(offset,4));
        void Write(int offset,uint value) => BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(offset,4),value);
        var storedCrc = Read(0x68); Write(0x68,0);
        if (Crc32(header) != storedCrc) throw new InvalidOperationException("DWG section header checksum is invalid.");
        var repeatedOffset = BinaryPrimitives.ReadUInt64LittleEndian(header.AsSpan(0x34,8));
        if (repeatedOffset < headerOffset+headerSize || repeatedOffset != (ulong)file.Length-headerSize)
            throw new InvalidOperationException("Unexpected DWG repeated-header location.");
        file.Position = (long)repeatedOffset;
        var repeated = new byte[headerSize]; file.ReadExactly(repeated);
        if (!encoded.AsSpan().SequenceEqual(repeated)) throw new InvalidOperationException("DWG section header copies disagree.");
        var pages = Read(0x60); var count = Read(0x40);
        if (Read(0x3c) != 0 || Read(0x28) != pages || Read(0x50) != pages || pages < 2)
            throw new InvalidOperationException("Unexpected DWG section-page structure.");
        if (count == pages) return;
        if (count != pages-1) throw new InvalidOperationException("Unexpected DWG section-page count.");
        Write(0x40,pages); Write(0x68,Crc32(header)); Mask(header);
        file.Position = headerOffset; file.Write(header);
        file.Position = (long)repeatedOffset; file.Write(header);
        file.Flush(true);
    }

    // Symmetric header mask from the pinned MIT source; the DWG header is not encrypted for secrecy.
    private static void Mask(byte[] data)
    {
        uint seed = 1;
        for (var i=0;i<data.Length;i++)
        { seed = unchecked(seed*0x343fd+0x269ec3); data[i] ^= (byte)(seed>>16); }
    }
    private static uint Crc32(byte[] data)
    {
        var crc = uint.MaxValue;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit=0;bit<8;bit++) crc = (crc>>1)^((crc&1) == 0 ? 0 : 0xedb88320u);
        }
        return ~crc;
    }
}
