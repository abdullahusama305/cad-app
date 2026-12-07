using System.Collections.Immutable;
namespace JoistDetailer.Core;
/// <summary>Independent multi-segment leaders. Existing linked leaders retain their anchor model.</summary>
public static class LeaderPaths
{
    public static DrawingAnnotation Create(string plan,IEnumerable<PlanPoint> points)
    {
        var path=points.ToImmutableArray();if(path.Length<2)throw new ArgumentException("Pick at least two leader points.");
        return new(Guid.NewGuid(),plan,AnnotationKind.LeaderNote,path[^1],path[0],"","",1,null,[]){LeaderPoints=path,ShowMemberSummary=false};
    }
    public static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.Kind!=AnnotationKind.LeaderNote || a.LeaderPoints.IsDefault || a.LeaderPoints.Length is <2 or >10000 || !a.Members.IsEmpty || a.DetailAnchors.IsDefault || !a.DetailAnchors.IsEmpty || !a.BridgingStations.IsEmpty || a.Start!=a.LeaderPoints[^1] || a.End!=a.LeaderPoints[0] || a.LeaderPoints.Zip(a.LeaderPoints.Skip(1)).Any(pair=>pair.First==pair.Second))throw new ArgumentException("A continuous leader needs 2–10,000 independent, nonrepeated consecutive points and its label at the final point.");
        if(a.Text.Length>0)DrawingTextStyle.ValidateText(a.Text);a.TextStyle?.Validate(p);
        if(a.DimensionLineReferences.IsDefault || !a.DimensionLineReferences.IsEmpty || a.PersonalizedOffset is not null || a.DraftIntermediatePoints.IsDefault || !a.DraftIntermediatePoints.IsEmpty)throw new ArgumentException("Continuous leaders have independent points, not member, dimension or primitive links.");
        if(a.DetailTextHeight.Inches is <1 or >120)throw new ArgumentException("Leader arrow height must be 1–120 inches.");
    }
    public static DrawingAnnotation SetPoint(DrawingAnnotation a,int index,PlanPoint point)
    {
        if(index<0 || index>=a.LeaderPoints.Length)throw new ArgumentException("Choose a leader point.");
        var points=a.LeaderPoints.SetItem(index,point);return a with {LeaderPoints=points,Start=points[^1],End=points[0]};
    }
    public static DrawingAnnotation Translate(DrawingAnnotation a,PlanPoint delta)
    {var points=a.LeaderPoints.Select(p=>new PlanPoint(p.X+delta.X,p.Y+delta.Y)).ToImmutableArray();return a with {LeaderPoints=points,Start=points[^1],End=points[0]};}
    public static AnnotationGeometry Geometry(DrawingAnnotation a)
    {
        var lines=a.LeaderPoints.Zip(a.LeaderPoints.Skip(1),(x,y)=>new DraftSegment(x,y)).ToImmutableArray().ToBuilder();
        var first=a.LeaderPoints[0];var next=a.LeaderPoints[1];var (x,y)=DimensionGeometry.Unit(first,next);var h=decimal.Min(a.DetailTextHeight.Inches*.8m,JoistGeometry.Distance(first,next).Inches*.35m);
        foreach(var sign in new[]{-1m,1m})lines.Add(new(first,GridGeometry.Round(new(new(first.X.Inches+x*h-y*h*.35m*sign),new(first.Y.Inches+y*h+x*h*.35m*sign)))));
        var style=a.TextStyle??new DrawingTextStyle{Height=a.DetailTextHeight,Justification=TextJustification.BottomLeft};
        ImmutableArray<DraftLabel> labels=a.Text.Length>0?[new(a.Start,a.Text,a.TextRotationDegrees){TextHeight=style.Height,Style=style}]:[];
        return new(lines.ToImmutable(),labels,[]);
    }
}
