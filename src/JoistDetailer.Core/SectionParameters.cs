using System.Globalization;
namespace JoistDetailer.Core;

/// <summary>Explicit section fields. They do not imply a cut-length or connection design algorithm.</summary>
public sealed record SectionParameters(Length? Edge=null,Length? Offset=null,Length? TH=null,string? THType=null,string? Side=null,Length? TH2=null)
{
    public void Validate()
    {
        if(Edge is {Inches:<0} || TH is {Inches:<0} || TH2 is {Inches:<0})throw new ArgumentException("Edge, TH and TH2 must be nonnegative when entered. Offset is signed.");
        foreach(var text in new[]{THType,Side})if(text is not null && (string.IsNullOrWhiteSpace(text) || text.Length>64 || text.Any(char.IsControl)))throw new ArgumentException("Use a short nonblank section Type/Side value.");
    }
    public string Signature()=>string.Join("|",new[]{L(Edge),L(Offset),L(TH),THType,Side,L(TH2)}.Select(s=>s is null?"null":s.Length+":"+s));
    private static string? L(Length? v)=>v?.Inches.ToString("G29",CultureInfo.InvariantCulture);
    public string Summary()=>string.Join(" | ",new[]{Edge is {} e?"Edge "+e.ToArchitecturalExact():null,Offset is {} o?"Offset "+o.ToArchitecturalExact():null,TH is {} t?"TH "+t.ToArchitecturalExact():null,THType is {} ty?"TH type "+ty:null,Side is {} s?"Side "+s:null,TH2 is {} t2?"TH2 "+t2.ToArchitecturalExact():null}.Where(s=>s is not null));
}
