using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace JoistDetailer.Core;

/// <summary>Entered linked attachments, not inferred connection hardware or capacity.</summary>
public sealed record BridgingPieceAttachment(Length Station,string Side,Length Bay,AnnotationKind Kind,BridgingPlane Plane,string Type,string Material,int Quantity)
{
    public string Pattern {get;init;}="";
    public string Detail {get;init;}="";
    public string Section {get;init;}="";
}
public static class BridgingPieceIdentity
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectSnapshot,Dictionary<Guid,ImmutableArray<BridgingPieceAttachment>>> cache=new();
    public static ImmutableArray<BridgingPieceAttachment> Attachments(ProjectSnapshot p,Guid id)=>cache.GetValue(p,Build).GetValueOrDefault(id,[]);
    private static Dictionary<Guid,ImmutableArray<BridgingPieceAttachment>> Build(ProjectSnapshot p)
    {
        var result=new Dictionary<Guid,List<BridgingPieceAttachment>>();
        foreach(var row in p.Annotations.Where(a=>a.BridgingStyle?.AffectsPieceMarks==true))
        {
            if(!row.IsLinkedBridging)throw new ArgumentException("Piece marking requires a bridging row linked to joists.");
            _=LinkedBridging.Points(p,row);
            var anchors=row.Members.Select((id,i)=>{
                var j=p.Joists.Single(j=>j.Id==id);var ends=PlacementOperations.Resolve(j.Placement!,p.Supports,j.PlanId);
                return (j,Ends:ends,Station:row.BridgingStations[i],Point:JoistGeometry.AtStation(ends.Start,ends.End,row.BridgingStations[i]));
            }).OrderBy(x=>x.Point.X.Inches).ThenBy(x=>x.Point.Y.Inches).ToArray();
            for(var i=0;i<anchors.Length;i++)
            {
                var a=anchors[i];if(!result.TryGetValue(a.j.Id,out var list))result[a.j.Id]=list=[];
                foreach(var index in new[]{i-1,i+1}.Where(n=>n>=0 && n<anchors.Length))
                {
                    var b=anchors[index];var dx=(a.Ends.End.X-a.Ends.Start.X).Inches;var dy=(a.Ends.End.Y-a.Ends.Start.Y).Inches;
                    var cross=dx*(b.Point.Y-a.Point.Y).Inches-dy*(b.Point.X-a.Point.X).Inches;
                    list.Add(new(a.Station,cross>0?"Left":"Right",JoistGeometry.Distance(a.Point,b.Point),row.Kind,row.BridgingPlane,row.BridgingStyle!.TypeCode,row.Material,row.Quantity){Pattern=BridgingDrawing.PatternCode(row),Detail=BridgingDetails.AttachmentIdentity(p,row),Section=row.BridgingDetail?.MaterialLibrarySection??""});
                }
            }
        }
        return result.ToDictionary(x=>x.Key,x=>x.Value.OrderBy(Key,StringComparer.Ordinal).ToImmutableArray());
    }
    private static string Key(BridgingPieceAttachment a)=>string.Join("|",a.Station.Inches.ToString("G29",CultureInfo.InvariantCulture),a.Side,a.Bay.Inches.ToString("G29",CultureInfo.InvariantCulture),a.Kind,a.Plane,a.Type,Convert.ToBase64String(Encoding.UTF8.GetBytes(a.Material)),a.Quantity.ToString(CultureInfo.InvariantCulture))+(a.Pattern.Length==0?"":"|PATTERN38:"+a.Pattern)+(a.Detail.Length==0?"":"|DETAIL40:"+a.Detail)+(a.Section.Length==0?"":"|SECTION40:"+Convert.ToBase64String(Encoding.UTF8.GetBytes(a.Section)));
    public static string? Fingerprint(ProjectSnapshot p,Guid id)
    {
        var entries=Attachments(p,id);return entries.IsEmpty?null:Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n",entries.Select(Key)))));
    }
    public static string Combine(string signature,string? attachments)=>attachments is null?signature:Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signature+"|BR36:"+attachments)));
}
