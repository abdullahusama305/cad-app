using ACadSharp;

namespace JoistDetailer.Export;

/// <summary>
/// The pinned ACadSharp 3.8.0 AC18-family writer skips all-zero trailing section
/// pages while retaining their advertised size. Its SummaryInfo ends in zeros.
/// Append an application property and keep the last page's content nonzero.
/// No user metadata or generated drawing geometry is shortened or discarded.
/// </summary>
internal static class DwgSummaryCompatibility
{
    internal static void Prepare(CadSummaryInfo info)
    {
        const string key="JoistDetailerWriter";
        info.Properties[key]="ACadSharp 3.8.0";
        // AC1027/AC1032: eight UTF-16 strings (short length + terminator),
        // 24 date/edit-time bytes, two-byte property count, eight trailing zeros.
        long size=66+2L*new[] {info.Title,info.Subject,info.Author,info.Keywords,info.Comments,info.LastSavedBy,info.RevisionNumber,info.HyperlinkBase}.Sum(s=>s.Length);
        size+=info.Properties.Sum(p=>8L+2L*(p.Key.Length+p.Value.Length));
        // Last ASCII character has one zero UTF-16 byte, a two-byte terminator
        // and eight reserved zeros after it. A final page must include that char.
        while(size%256 is >0 and <12) {info.Properties[key]+="."; size+=2;}
    }
}
