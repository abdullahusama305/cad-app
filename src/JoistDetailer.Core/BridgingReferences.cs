using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

public sealed record BridgingReferenceRequest(Length TopChordRy,string PropertySource,string SpanBasis,bool ConfirmLevel);
public sealed record BridgingReferenceResult(int TableRows,int Rows,Length MaximumSpacing,Length DrawingSpacing,
    int HorizontalForcePounds,int DiagonalForcePounds,string ReferenceWeld);
public sealed record BridgingPlanReference(Guid RunId,int RowCount,BridgingReferenceRequest Inputs,string Source,string Fingerprint,
    string Designation,Length Span,BridgingReferenceResult Result);

/// <summary>Pinned numeric reference data, not member sizing or erection approval.</summary>
public static class BridgingReferences
{
    public const string Source="SJI 100-2020, Tables 5.5-1/2 and Eqs. 5.5-2a/3, printed pp.51–54; https://steeljoist.org/wp-content/uploads/2021/05/StandardSpecs_K_LH_DLH-Series_0820.pdf; SHA256 a84bcb969d277e78a78fa30b6eed00b61888c8c601416483f2e948d7649695c9";
    public const string Scope="Reference layout only. Member capacity, chord area force calculation, connections, anchorage, uplift and erection stability require separate review. The table forces are minimum nominal demands, not capacities.";
    public const string KcsSource="KCS equivalent K-section mapping: SJI 45th edition ASD KCS table p.83, SHA256 c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029; https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf";
    public static string SourceFor(string designation)=>designation.Contains("KCS",StringComparison.Ordinal)?Source+"; "+KcsSource:Source;
    private static (string Series,int Section,int Depth) Parse(string designation)
    {
        var m=Regex.Match(designation,@"^(\d+)(KCS|DLH|LH|K)(\d+)$");
        if(!m.Success || ApprovedDesignations.Lookup(designation,m.Groups[2].Value).Record is null)
            throw new ArgumentException("Select an exact published K, KCS, LH or DLH designation; special/load designations are not mapped to this table.");
        if(m.Groups[2].Value=="KCS")
        {
            // KCS table supplies the equivalent K chord section; the KCS suffix is not that section.
            var kcs=BuiltInReferenceCatalog.Sji2020ExtendedAsd.KcsRows!.Value.Single(r=>r.Designation==designation);
            return ("K",kcs.BridgingSection,(int)kcs.NominalDepth.Inches);
        }
        return (m.Groups[2].Value,int.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture),int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture));
    }
    public static int MinimumRows(string designation,Length span)
    {
        var (series,s,d)=Parse(designation);
        if(designation.Contains("KCS",StringComparison.Ordinal) && span.Inches>d*24m)throw new ArgumentException("KCS span exceeds 24 times nominal depth.");
        if(span.Inches<=0 || span.Inches>(series=="K"?720:series=="LH"?1152:2880)) throw new ArgumentException("Span is outside the series reference range.");
        int[] limits=series=="K"?s switch {
            1=>[17,26,28],2=>[21,30,32],3=>[18,26,40],4=>[20,30,41,48],
            5 when d<=24=>[20,30,42,48],5=>[28,41,52],6 when d<=24=>[20,31,42,48],6=>[28,41,54,56],
            7 when d<=24=>[23,34,48],7=>[29,44,60],8 when d==24=>[25,39,48],8=>[29,44,60],
            9 when d<=24=>[22,34,48],9=>[29,44,60],10 when d<=24=>[22,38,48],10=>[29,48,60],
            11 when d==22=>[24,39,44],11=>[34,49,60],12 when d==24=>[25,43,48],12=>[29,47,60],
            _=>throw new ArgumentException("No bridging table band for this designation.")}
            :s switch {
                <=3=>[20,30,40],<=5=>[22,33,44,55],<=8=>[26,45,60,75],9=>[26,48,64,80],
                10=>[28,54,72,90],11=>[30,54,72,90,108],12=>[34,55,74,92,111],13=>[36,63,84,105,126],
                14=>[38,64,86,107,129],15=>[42,73,98,122,147],<=17=>[44,75,100,125,150,175],
                <=20=>[52,78,104,130,156,182,208,234],<=25=>[60,90,120,150,180,210],
                _=>throw new ArgumentException("No bridging table band for this designation.")};
        var index=Array.FindIndex(limits,feet=>span.Inches<=feet*12m);
        if(index>=0)return index+1;
        if(series=="K")throw new ArgumentException("Span exceeds the last published bridging band for this K section/depth group.");
        return limits.Length+1;
    }
    public static (int Horizontal,int Diagonal,string Weld) MinimumForces(string designation)
    {
        var (series,s,_)=Parse(designation);
        if(series=="K")return s<=8?(340,85,"1/8 x 1 in"):s<=10?(450,113,"1/8 x 1 in"):(560,140,"1/8 x 1 in");
        return s switch {<=3=>(450,113,"1/8 x 1 in"),<=5=>(560,140,"1/8 x 1 in"),<=8=>(750,188,"1/8 x 1 in"),
            9=>(850,213,"1/8 x 1 in"),10=>(900,225,"1/8 x 1 in"),11=>(950,238,"1/8 x 1 in"),
            12=>(1100,275,"1/8 x 1 in"),13=>(1200,300,"1/8 x 1 in"),14=>(1300,325,"1/8 x 1 in"),
            15=>(1450,363,"1/8 x 1 in"),<=17=>(1850,463,"1/8 x 1.5 in"),<=20=>(2350,585,"1/8 x 1.5 in"),
            <=22=>(3150,790,"1/8 x 2 in"),<=24=>(4130,1035,"1/8 x 3 in"),25=>(4770,1195,"1/8 x 3 in"),
            _=>throw new ArgumentException("No bridging force band for this designation.")};
    }
    public static BridgingReferenceResult Evaluate(string designation,Length span,Length topChordRy)
    {
        if(topChordRy.Inches<=0)throw new ArgumentException("Enter a positive joist top-chord radius of gyration about its vertical axis, in inches.");
        var table=MinimumRows(designation,span);var depth=Parse(designation).Depth;
        // Round the upper spacing limit downward, so rounding cannot weaken the limit.
        var max=decimal.Floor(Math.Min(124m+.67m*depth+28m*depth/(span.Inches/12m),170m)*topChordRy.Inches*1000000m)/1000000m;
        if(max<=0)throw new ArgumentException("Top-chord radius is too small for the supported drawing precision.");
        var needed=Math.Max(table,decimal.Ceiling(span.Inches/max)-1);
        if(needed>1000)throw new ArgumentException("The reference calculation exceeds the 1000-row drawing limit. Check the chord property and units.");
        var rows=(int)needed;var step=decimal.Floor(span.Inches/(rows+1)*1000000m)/1000000m;
        // Include the last support interval after station rounding.
        while(span.Inches-step*rows>max) {rows++;if(rows>1000)throw new ArgumentException("Too many rows for the supported drawing limit.");step=decimal.Floor(span.Inches/(rows+1)*1000000m)/1000000m;}
        var f=MinimumForces(designation);return new(table,rows,new(max),new(step),f.Horizontal,f.Diagonal,f.Weld);
    }
    public static void Validate(BridgingPlanReference? r,DrawingAnnotation row)
    {
        if(r is null)return;
        if(!row.IsBridging || r.RunId==Guid.Empty || r.RowCount is <1 or >1000 || r.Inputs is null || r.Inputs.TopChordRy.Inches<=0
            || string.IsNullOrWhiteSpace(r.Inputs.PropertySource) || r.Inputs.PropertySource.Length>500 || string.IsNullOrWhiteSpace(r.Inputs.SpanBasis) || r.Inputs.SpanBasis.Length>500 || !r.Inputs.ConfirmLevel
            || string.IsNullOrWhiteSpace(r.Designation) || r.Result is null || r.Span.Inches<=0 || r.RowCount!=r.Result.Rows
            || string.IsNullOrWhiteSpace(r.Source) || r.Fingerprint is null || r.Fingerprint.Length!=64 || !r.Fingerprint.All(Uri.IsHexDigit))
            throw new ArgumentException("Invalid bridging reference record.");
        if(r.Source==SourceFor(r.Designation) && r.Result!=Evaluate(r.Designation,r.Span,r.Inputs.TopChordRy))throw new ArgumentException("Stored bridging calculation does not match its reference inputs.");
    }
    public static string Fingerprint(ProjectSnapshot p,Guid run,BridgingReferenceRequest request)
    {
        var rows=p.Annotations.Where(a=>a.BridgingReference?.RunId==run).OrderBy(a=>a.Id).ToArray();
        var members=rows.SelectMany(a=>a.Members).Distinct().Order().Select(id=>{
            var j=p.Joists.Single(x=>x.Id==id);var ends=j.Placement is null?((PlanPoint Start,PlanPoint End)?)null:PlacementOperations.Resolve(j.Placement,p.Supports,j.PlanId);
            return new {j.Id,j.PlanId,j.Definition.Designation,j.Definition.ReferenceLength,j.Definition.TableInputs,j.Definition.SlopeGeometry,j.Definition.Slope,j.Definition.EndSkew,ends};}).ToArray();
        var saved=rows.FirstOrDefault()?.BridgingReference;
        var json=JsonSerializer.Serialize(new {request,members,saved?.Source,saved?.Designation,saved?.Span,saved?.Result,Rows=rows.Select(a=>new {a.Id,a.Plan,a.Kind,a.Start,a.End,a.Material,a.Quantity,a.BridgingPlane,a.Members,a.BridgingStations,Type=a.BridgingStyle?.TypeCode})},new JsonSerializerOptions{IncludeFields=true});
        var patterns=rows.Where(a=>BridgingDrawing.PatternCode(a).Length>0).Select(a=>new {a.Id,Pattern=BridgingDrawing.PatternCode(a)}).ToArray();
        if(patterns.Length>0)json+="|PATTERN38:"+JsonSerializer.Serialize(patterns);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectSnapshot,Dictionary<Guid,bool>> CurrentCache=new();
    public static bool IsCurrent(ProjectSnapshot p,DrawingAnnotation row)
    {
        if(row.BridgingReference is not {} r || r.Source!=SourceFor(r.Designation) || !row.IsLinkedBridging)return false;
        var cache=CurrentCache.GetValue(p,_=>new());
        lock(cache){if(cache.TryGetValue(r.RunId,out var current))return current;
        var run=p.Annotations.Where(a=>a.BridgingReference?.RunId==r.RunId).ToArray();
        return cache[r.RunId]=run.Length==r.RowCount && run.All(a=>a.BridgingReference==r && a.IsLinkedBridging) && Fingerprint(p,r.RunId,r.Inputs)==r.Fingerprint;}
    }
    public static string Status(ProjectSnapshot p,DrawingAnnotation row)=>IsCurrent(p,row)?"CURRENT reference inputs; design review required":"STALE reference layout — regenerate or review changed inputs";
    public static IEnumerable<string> Warnings(ProjectSnapshot p,string? plan=null)=>p.Annotations.Where(a=>a.BridgingReference is not null && (plan is null || a.Plan==plan) && !IsCurrent(p,a)).Select(a=>a.Text+": "+Status(p,a));
}
