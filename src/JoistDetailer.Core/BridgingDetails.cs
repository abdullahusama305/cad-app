using System.Collections.Immutable;
using System.Text.Json;

namespace JoistDetailer.Core;

public sealed record BridgingAttachmentDetail(string Type="",string Mark="",Length? Depth=null);
public sealed record BridgingDetailProperties
{
    public string MaterialLibraryMark {get;init;}="";
    public string MaterialLibrarySection {get;init;}="";
    public Length? GroupingSpacing {get;init;}
    public string Paint {get;init;}="";
    public string SpecialPaint {get;init;}="";
    public Length? MaterialLength {get;init;}
    public decimal? ExtraPercent {get;init;}
    public string TopErectionMark {get;init;}="";
    public string BottomErectionMark {get;init;}="";
    public bool ImposedMarks {get;init;}
    public bool ImposedAttachments {get;init;}
    public BridgingAttachmentDetail Left {get;init;}=new();
    public BridgingAttachmentDetail Right {get;init;}=new();
    public Length? DifferenceInTop {get;init;}
    public void Validate(DrawingAnnotation row)
    {
        if(!row.IsBridging)throw new ArgumentException("Bridging properties require a bridging row.");
        if(GroupingSpacing is {Inches:<=0} || MaterialLength is {Inches:<=0} || ExtraPercent is <0 or >100)
            throw new ArgumentException("Spacing and material length must be positive; extra percentage must be from 0 through 100.");
        foreach(var text in new[]{Paint,SpecialPaint,TopErectionMark,BottomErectionMark,MaterialLibraryMark,MaterialLibrarySection})
            if(text is null || text.Length>250 || text.Contains('\n') || text.Contains('\r'))throw new ArgumentException("Bridging fields accept a single line of up to 250 characters.");
        if(Paint=="Special Paint" && string.IsNullOrWhiteSpace(SpecialPaint))throw new ArgumentException("Describe the special paint.");
        foreach(var a in new[]{Left,Right})
        {
            if(a is null || a.Type is null || a.Mark is null || a.Type.Length>250 || a.Mark.Length>250 || a.Depth is {Inches:<=0})throw new ArgumentException("Attachment descriptions require text and a positive depth when supplied.");
        }
    }
}
public sealed record BridgingResolvedDetails(ImmutableArray<Length> OriginalSpacings,Length? GroupingSpacing,
    BridgingAttachmentDetail Left,BridgingAttachmentDetail Right,Length? DifferenceInTop,string TopMark,string BottomMark);
public static class BridgingDetails
{
    public static BridgingResolvedDetails Resolve(ProjectSnapshot p,DrawingAnnotation row)
    {
        if(!row.IsBridging)throw new ArgumentException("Choose a bridging row.");
        var points=BridgingDrawing.DirectedPoints(p,row);var detail=row.BridgingDetail;
        var spacing=points.Zip(points.Skip(1),(a,b)=>JoistGeometry.Distance(a,b)).ToImmutableArray();
        var type=BridgingTypes.All.FirstOrDefault(t=>t.Code==row.BridgingStyle?.TypeCode)?.Attachment.Split(" / ")??[];
        (BridgingAttachmentDetail Attachment,Length? Elevation) End(bool left)
        {
            var at=left?points[0]:points[^1];
            var match=row.Members.Select((id,i)=>(Joist:p.Joists.Single(j=>j.Id==id),Index:i)).FirstOrDefault(x=>
            {var e=PlacementOperations.Resolve(x.Joist.Placement!,p.Supports,row.Plan);return JoistGeometry.AtStation(e.Start,e.End,row.BridgingStations[x.Index])==at;});
            var j=match.Joist;Length? depth=j is null?null:ApprovedDesignations.Lookup(j.Definition.Designation,ApprovedDesignations.JoistCategory(j.Definition.Designation)).Record?.NominalDepthInches is {} d?new(d):null;
            Length? elevation=null;
            if(j?.BeamSlopeLink is not null)
            {var levels=BeamSlopeLinks.Bearings(p,j);var t=row.BridgingStations[match.Index].Inches/j.Definition.ReferenceLength.Inches;elevation=new(levels.Left.Inches+(levels.Right-levels.Left).Inches*t);}
            return (new(type.Length==2?type[left?0:1]:"",j?.PieceMark??"",depth),elevation);
        }
        var l=End(true);var r=End(false);var imposed=detail?.ImposedAttachments==true;
        return new(spacing,detail?.GroupingSpacing??(spacing.Distinct().Count()==1?spacing[0]:null),
            imposed?detail!.Left:l.Attachment,imposed?detail!.Right:r.Attachment,
            imposed?detail!.DifferenceInTop:l.Elevation is {} le && r.Elevation is {} re?re-le:null,
            detail?.ImposedMarks==true?detail.TopErectionMark:row.Text,detail?.ImposedMarks==true?detail.BottomErectionMark:row.Text);
    }
    public static string AttachmentIdentity(ProjectSnapshot p,DrawingAnnotation row)
    {
        if(row.BridgingDetail?.ImposedAttachments!=true)return "";
        var d=Resolve(p,row);return JsonSerializer.Serialize(new{d.Left.Type,d.Left.Depth,RightType=d.Right.Type,RightDepth=d.Right.Depth,d.DifferenceInTop});
    }
}
