using System.Collections.Immutable;
namespace JoistDetailer.Core;
public sealed record DimensionContinuationSeed(string Plan,PlanPoint BaselineEnd,PlanPoint Origin,decimal Angle,DrawingLineReference? Reference,DrawingAnchor? OriginAnchor=null);
public static class LinearDimensions
{
    public static DimensionContinuationSeed Seed(ProjectSnapshot p,Guid id,int segment=-1)
    {
        if(p.GridDimensions.FirstOrDefault(d=>d.Id==id) is {} grid)
        {
            var system=p.ReferenceSystems.Single(s=>s.Id==grid.ReferenceSystemId);var g=GridGeometry.Dimension(system,grid);
            return new(p.Plans.FirstOrDefault(x=>x.ReferenceSystemId==system.Id)?.Name??"",g.End,g.ExtensionEnd,Angle(g.Start,g.End),new(grid.SecondAxisId));
        }
        var a=p.Annotations.SingleOrDefault(a=>a.Id==id)??throw new ArgumentException("Select an existing linear dimension.");
        var dimensions=a.Geometry(p).Dimensions;if(dimensions.IsEmpty)throw new ArgumentException("Choose a distance dimension to continue.");
        var d=dimensions[segment<0?dimensions.Length-1:segment];var origin=d.SecondOrigin??d.End;
        DrawingLineReference? reference=null;DrawingAnchor? originAnchor=null;
        if(a.Kind==AnnotationKind.LinkedLinearDimension)reference=a.DimensionLineReferences[^1];
        else if(a.Kind==AnnotationKind.PointDimension && a.DetailAnchors.Length==2)originAnchor=a.DetailAnchors[1];
        else if(a.Kind is AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions)
            reference=LinkedDimensions.Lines(p,a.Plan).Where(l=>a.Members.Contains(l.Reference.ElementId)).MinBy(l=>DistanceToLine(l,d.End))?.Reference;
        return new(a.Plan,d.End,origin,Angle(d.Start,d.End),reference,originAnchor);
    }
    public static DrawingAnnotation Continue(ProjectSnapshot p,string plan,DimensionContinuationSeed seed,DrawingLineReference target,PlanPoint pick,bool parallel)
    {
        if(seed.Plan.Length>0 && seed.Plan!=plan)throw new ArgumentException("Continue dimensions within their drawing plan.");
        if(seed.Reference==target)throw new ArgumentException("Select a different element for the next dimension.");
        var angle=seed.Angle;var normalized=(angle%180+180)%180;
        if(!parallel && (normalized==0 || normalized==90))angle=decimal.Abs((pick.X-seed.BaselineEnd.X).Inches)>=decimal.Abs((pick.Y-seed.BaselineEnd.Y).Inches)?0:90;
        // Turning a horizontal/vertical chain starts from its real last origin.
        var turned=(angle%180+180)%180!=normalized;var first=turned?null:seed.Reference;
        var anchor=first is null?seed.OriginAnchor:null;
        var refs=first is null?ImmutableArray.Create(target):ImmutableArray.Create(first,target);
        var item=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.LinkedLinearDimension,turned?seed.Origin:seed.BaselineEnd,default,"","",1,null,refs.Select(r=>r.ElementId).Concat(anchor?.MemberId is {} anchorId?new[]{anchorId}:[]).Where(id=>p.Supports.Any(s=>s.Id==id)||p.Joists.Any(j=>j.Id==id)).Distinct().ToImmutableArray())
        {DimensionLineReferences=refs,LinearDimensionAngleDegrees=angle,DetailAnchors=anchor is null?[]:[anchor],LinearDimensionFreeStart=first is null && anchor is null?seed.Origin:null};
        (p with {Annotations=p.Annotations.Add(item)}).Validate();return item;
    }
    public static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.LinearDimensionAngleDegrees is null or < -360 or >360 || a.DimensionLineReferences.Length!=(a.LinearDimensionFreeStart is null && a.DetailAnchors.IsEmpty?2:1) || a.DimensionLineReferences.Distinct().Count()!=a.DimensionLineReferences.Length || a.DetailAnchors.Length>1 || a.DetailAnchors.Any(x=>x is null) || (a.DetailAnchors.Length==1 && a.LinearDimensionFreeStart is not null) || !a.BridgingStations.IsEmpty || a.TextRotationDegrees!=0)throw new ArgumentException("Continued dimensions need a direction and their referenced elements.");
        var members=a.DimensionLineReferences.Select(r=>r.ElementId).Concat(DetailMarkup.References(a.DetailAnchors)).Where(id=>p.Supports.Any(s=>s.Id==id)||p.Joists.Any(j=>j.Id==id)).ToHashSet();if(!members.SetEquals(a.Members))throw new ArgumentException("Dimension references disagree with linked members.");
        _=Geometry(p,a);
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        var (ux,uy)=PlanTransform.Trig(a.LinearDimensionAngleDegrees!.Value);
        var baseline=new DimensionReferenceLine(new(Guid.Empty),"Dimension tracking",a.Start,GridGeometry.Round(new(new(a.Start.X.Inches+ux*120),new(a.Start.Y.Inches+uy*120))));
        var target=LinkedDimensions.Resolve(p,a.Plan,a.DimensionLineReferences[^1]);var end=LinkedDimensions.Intersection(baseline,target);
        PlanPoint start,origin;
        if((a.DetailAnchors.IsEmpty?a.LinearDimensionFreeStart:a.DetailAnchors[0].Resolve(p,a.Plan)) is {} free){origin=free;var t=(free.X-a.Start.X).Inches*ux+(free.Y-a.Start.Y).Inches*uy;start=GridGeometry.Round(new(new(a.Start.X.Inches+t*ux),new(a.Start.Y.Inches+t*uy)));}
        else{var first=LinkedDimensions.Resolve(p,a.Plan,a.DimensionLineReferences[0]);start=LinkedDimensions.Intersection(baseline,first);origin=NearestEnd(first,start);}
        var length=JoistGeometry.Distance(start,end);if(length.Inches==0)throw new ArgumentException("The next dimension has zero distance.");
        return new([],[],[new(start,end,length){FirstOrigin=origin,SecondOrigin=NearestEnd(target,end),TextOverride=a.DimensionTextOverride}]);
    }
    private static PlanPoint NearestEnd(DimensionReferenceLine line,PlanPoint at)=>JoistGeometry.Distance(line.Start,at).Inches<=JoistGeometry.Distance(line.End,at).Inches?line.Start:line.End;
    private static decimal DistanceToLine(DimensionReferenceLine line,PlanPoint at){var(u,v)=DimensionGeometry.Unit(line.Start,line.End);return decimal.Abs((at.X-line.Start.X).Inches*v-(at.Y-line.Start.Y).Inches*u);}
    private static decimal Angle(PlanPoint a,PlanPoint b)=>(decimal)(Math.Atan2((double)(b.Y-a.Y).Inches,(double)(b.X-a.X).Inches)*180/Math.PI);
}
