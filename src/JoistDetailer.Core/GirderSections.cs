using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
namespace JoistDetailer.Core;

public sealed record GirderSectionAssignment(EndDetailTemplateReference Reference,SupportKind Bearing,bool Follow)
{
    // Follow is update policy, not a fabrication property.
    public string Signature()=>JsonSerializer.Serialize(new{Reference.Name,Reference.Revision,Face=Reference.FaceDistance?.Inches.ToString("G29",CultureInfo.InvariantCulture),Bearing});
}
public static class GirderSections
{
    public static bool Applicable(SupportElement s,EndDetailTemplate t,bool left,SupportKind bearing)=>
        s.Kind==SupportKind.JoistGirder && SmartSections.IsGirder(t) && t.ApplicableSupports.Contains(bearing)
        && ((left?s.StartColumn:s.EndColumn) is null || bearing==SupportKind.Column);
    public static EndDetailTemplate? Find(ProjectSnapshot p,GirderSectionAssignment a,bool current=false)=>p.EndDetailLibrary.SingleOrDefault(t=>
        string.Equals(t.Name,a.Reference.Name,StringComparison.OrdinalIgnoreCase) && (current?t.IsCurrent:t.Revision==a.Reference.Revision));
    public static SupportElement Assign(ProjectSnapshot p,SupportElement s,EndDetailTemplate t,bool left,SupportKind bearing,bool follow,Length? face=null)
    {
        if(s.GirderDetail is not {} d)throw new ArgumentException("Add recorded girder details before assigning a section.");
        if(!Applicable(s,t,left,bearing))throw new ArgumentException("Choose a girder section compatible with the entered bearing and linked column.");
        var resolved=SmartSections.ResolveGirder(t,face);var a=new GirderSectionAssignment(new(t.Name,t.Revision){FaceDistance=face},bearing,follow);
        return s with {GirderDetail=left?d with {Left=resolved,LeftSection=a}:d with {Right=resolved,RightSection=a}};
    }
    internal static void Validate(ProjectSnapshot p,SupportElement s)
    {
        foreach(var left in new[]{true,false})
        {
            var a=left?s.GirderDetail?.LeftSection:s.GirderDetail?.RightSection;if(a is null)continue;
            ArgumentNullException.ThrowIfNull(a.Reference);ArgumentException.ThrowIfNullOrWhiteSpace(a.Reference.Name);ArgumentException.ThrowIfNullOrWhiteSpace(a.Reference.Revision);
            if(!Enum.IsDefined(a.Bearing) || a.Reference.FaceDistance is {Inches:<0})throw new ArgumentException("Invalid girder bearing or face distance.");
            var t=Find(p,a);if(a.Follow && t?.IsCurrent!=true)throw new ArgumentException("A following girder end must reference the current section revision.");
            if(t is null)continue;
            if(!Applicable(s,t,left,a.Bearing))throw new ArgumentException("Assigned girder section does not match the bearing.");
            if(SmartSections.ResolveGirder(t,a.Reference.FaceDistance)!=(left?s.GirderDetail!.Left:s.GirderDetail!.Right))throw new ArgumentException("Girder end values do not match their section revision. Choose Manual values before changing them.");
        }
    }
    public static ProjectSnapshot Update(ProjectSnapshot p)=>p with {Supports=p.Supports.Select(s=>
    {
        if(s.GirderDetail is null)return s;var result=s;
        foreach(var left in new[]{true,false})
        {
            var a=left?s.GirderDetail.LeftSection:s.GirderDetail.RightSection;if(a is null || !a.Follow)continue;
            var t=Find(p,a,true)??throw new ArgumentException("A following girder end needs a current section.");
            result=Assign(p,result,t,left,a.Bearing,true,a.Reference.FaceDistance);
        }
        return result;
    }).ToImmutableArray()};
    public static IEnumerable<string> OutputIssues(ProjectSnapshot p,SupportElement s)=>new[]{s.GirderDetail?.LeftSection,s.GirderDetail?.RightSection}
        .Where(a=>a is not null && Find(p,a) is null).Select(a=>$"Girder {s.Name}: unresolved section {a!.Reference.Name} / {a.Reference.Revision}.");
    public static ImmutableArray<DraftLabel> Labels(ProjectSnapshot p,SupportElement s)
    {
        if(s.GirderDetail is null)return [];var (x,y)=DimensionGeometry.Unit(s.Start,s.End);
        var angle=(decimal)(Math.Atan2((double)y,(double)x)*180/Math.PI);if(angle>90)angle-=180;if(angle<-90)angle+=180;
        var inset=decimal.Min(18,GirderDetailing.Span(s).Inches/4);var labels=ImmutableArray.CreateBuilder<DraftLabel>();
        foreach(var left in new[]{true,false})
        {
            var a=left?s.GirderDetail.LeftSection:s.GirderDetail.RightSection;if(a is null || Find(p,a) is null)continue;
            var point=left?s.Start:s.End;var sign=left?1:-1;
            labels.Add(new(new(new(point.X.Inches+sign*x*inset-y*6),new(point.Y.Inches+sign*y*inset+x*6)),a.Reference.Name,angle){TextHeight=new(6)});
        }
        return labels.ToImmutable();
    }
}
