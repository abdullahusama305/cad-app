using System.Collections.Immutable;
using System.Globalization;
namespace JoistDetailer.Core;

public sealed record DrawingLineReference(Guid ElementId,int SegmentIndex=0);
public sealed record DimensionReferenceLine(DrawingLineReference Reference,string Name,PlanPoint Start,PlanPoint End);

/// <summary>Recorded drawing geometry only: V13-intro@4:30 Angle and Wall Thickness tools.</summary>
public static class LinkedDimensions
{
    public static bool IsKind(AnnotationKind kind)=>kind is AnnotationKind.LinkedLinearDimension or AnnotationKind.AngularDimension or AnnotationKind.WallThicknessDimension or AnnotationKind.PersonalizedOffset;
    public static IEnumerable<DimensionReferenceLine> Lines(ProjectSnapshot p,string plan,bool visibleOnly=false)
    {
        foreach(var s in p.Supports.Where(s=>s.PlanId==plan && s.Kind!=SupportKind.Column && s.Curve is null && (!visibleOnly || DrawingLayers.Visible(p,DrawingLayers.For(s)) && DrawingVisibility.Visible(p,s.Id,plan))))
            yield return new(new(s.Id),s.Name,s.Start,s.End);
        foreach(var j in p.Joists.Where(j=>j.PlanId==plan && j.Placement is not null && (!visibleOnly || DrawingLayers.Visible(p,"JOISTS"))))
        {var e=PlacementOperations.Resolve(j.Placement!,p.Supports,plan);yield return new(new(j.Id),j.PieceMark,e.Start,e.End);}
        var system=DrawingPlans.Find(p,plan)?.ReferenceSystemId;
        foreach(var r in p.ReferenceSystems.Where(r=>system is null || r.Id==system))
            foreach(var a in r.Axes.Where(a=>a.Curve is null && (!visibleOnly || a.State==GridAxisDisplayState.Visible && DrawingLayers.Visible(p,"GRID") && DrawingVisibility.Visible(p,a.Id,plan))))
            {var e=GridGeometry.Ends(a);yield return new(new(a.Id),a.Name,e.Start,e.End);}
        foreach(var c in p.ConstructionLines.Where(c=>c.Curve is null && c.PlanId==plan && (!visibleOnly || c.Visible && DrawingLayers.Visible(p,"CONSTRUCTION") && DrawingVisibility.Visible(p,c.Id,plan))))yield return new(new(c.Id),c.Name,c.Start,c.End);
        foreach(var a in p.Annotations.Where(a=>a.Plan==plan && a.Kind==AnnotationKind.DraftLine && (!visibleOnly || DrawingLayers.Visible(p,"OTHER"))))
        {var lines=DraftPrimitives.Geometry(a).Lines;for(var i=0;i<lines.Length;i++)yield return new(new(a.Id,i),$"Drawing line / segment {i+1}",lines[i].Start,lines[i].End);}
    }
    public static DimensionReferenceLine Resolve(ProjectSnapshot p,string plan,DrawingLineReference reference)
    {
        // Saved dimensions may explicitly reference an independent pasted system. The active
        // plan's reference picker limits hit testing, not existing model relationships.
        if(reference.SegmentIndex==0 && p.ReferenceSystems.SelectMany(s=>s.Axes).FirstOrDefault(a=>a.Id==reference.ElementId) is {} axis)
        {if(axis.Curve is not null)throw new ArgumentException("A linked straight-line dimension cannot treat a curved axis as its chord. Detach or remove that dimension before converting the axis.");var e=GridGeometry.Ends(axis);return new(reference,axis.Name,e.Start,e.End);}
        return Lines(p,plan).SingleOrDefault(l=>l.Reference==reference)??throw new ArgumentException("A linked dimension references a missing line, segment or another plan. Remove or update the dimension first.");
    }
    public static DrawingAnnotation Create(ProjectSnapshot p,string plan,AnnotationKind kind,IEnumerable<DrawingLineReference> references,PlanPoint at)
    {
        var refs=references.ToImmutableArray();var members=refs.Select(r=>r.ElementId).Where(id=>p.Supports.Any(s=>s.Id==id)||p.Joists.Any(j=>j.Id==id)).Distinct().ToImmutableArray();
        var item=new DrawingAnnotation(Guid.NewGuid(),plan,kind,at,default,"","",1,null,members){DimensionLineReferences=refs};
        (p with {Annotations=p.Annotations.Add(item)}).Validate();return item;
    }
    public static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.Kind==AnnotationKind.LinkedLinearDimension){LinearDimensions.Validate(p,a);return;}
        if(a.Kind==AnnotationKind.PersonalizedOffset){PersonalizedDimensions.Validate(p,a);return;}
        if(!IsKind(a.Kind) || a.DimensionLineReferences.Length!=(a.Kind==AnnotationKind.AngularDimension?2:1) || a.DimensionLineReferences.Distinct().Count()!=a.DimensionLineReferences.Length || a.DetailTextHeight.Inches is <1 or >120 || !a.DetailAnchors.IsEmpty || !a.BridgingStations.IsEmpty || a.TextRotationDegrees!=0)throw new ArgumentException("Linked angle and wall dimensions require their reference lines and 1–120 inch text.");
        var members=a.DimensionLineReferences.Select(r=>r.ElementId).Where(id=>p.Supports.Any(s=>s.Id==id)||p.Joists.Any(j=>j.Id==id)).ToHashSet();
        if(!members.SetEquals(a.Members))throw new ArgumentException("Linked dimension member references disagree with its lines.");
        foreach(var r in a.DimensionLineReferences)_=Resolve(p,a.Plan,r);_ = Geometry(p,a);
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.Kind==AnnotationKind.LinkedLinearDimension)return LinearDimensions.Geometry(p,a);
        if(a.Kind==AnnotationKind.PersonalizedOffset)return PersonalizedDimensions.Geometry(p,a);
        if(a.Kind==AnnotationKind.WallThicknessDimension)
        {
            var wall=p.Supports.SingleOrDefault(s=>s.Id==a.DimensionLineReferences.Single().ElementId && s.PlanId==a.Plan && s.Kind==SupportKind.ConcreteWall)??throw new ArgumentException("Choose a concrete wall with a recorded thickness.");
            if(wall.Thickness is not {} width || width.Inches<=0)throw new ArgumentException("Enter the wall thickness before dimensioning it.");
            var (ux,uy)=DimensionGeometry.Unit(wall.Start,wall.End);var station=decimal.Clamp((a.Start.X-wall.Start.X).Inches*ux+(a.Start.Y-wall.Start.Y).Inches*uy,0,JoistGeometry.Distance(wall.Start,wall.End).Inches);
            PlanPoint At(decimal sign)=>GridGeometry.Round(new(new(wall.Start.X.Inches+ux*station-uy*width.Inches*.5m*sign),new(wall.Start.Y.Inches+uy*station+ux*width.Inches*.5m*sign)));
            var first=At(-1);var last=At(1);return new([],[],[new(first,last,width){FirstOrigin=first,SecondOrigin=last}]);
        }
        var firstLine=Resolve(p,a.Plan,a.DimensionLineReferences[0]);var secondLine=Resolve(p,a.Plan,a.DimensionLineReferences[1]);var center=Intersection(firstLine,secondLine);
        var angles=new[]{Angle(firstLine.Start,firstLine.End),Angle(firstLine.End,firstLine.Start),Angle(secondLine.Start,secondLine.End),Angle(secondLine.End,secondLine.Start)}.Order().ToArray();
        if(a.Start==center)throw new ArgumentException("Move the angle label away from the intersection.");
        var chosen=Angle(center,a.Start);var index=Array.FindLastIndex(angles,x=>x<=chosen);if(index<0)index=3;
        var begin=angles[index];var end=index==3?angles[0]+360:angles[index+1];var measurement=end-begin;
        var radius=new Length(decimal.Max(a.DetailTextHeight.Inches*2,JoistGeometry.Distance(center,a.Start).Inches));
        PlanPoint Polar(decimal degrees,decimal r){var (x,y)=PlanTransform.Trig(degrees);return GridGeometry.Round(new(new(center.X.Inches+x*r),new(center.Y.Inches+y*r)));}
        var lines=ImmutableArray.CreateBuilder<DraftSegment>();
        foreach(var angle in new[]{begin,end})
        {
            var tip=Polar(angle,radius.Inches);var (tx,ty)=PlanTransform.Trig(angle+90);var sign=angle==begin?1m:-1m;var h=a.DetailTextHeight.Inches*.6m;var (rx,ry)=PlanTransform.Trig(angle);
            lines.Add(new(center,Polar(angle,radius.Inches+h)));
            lines.Add(new(tip,GridGeometry.Round(new(new(tip.X.Inches+sign*tx*h+rx*h*.3m),new(tip.Y.Inches+sign*ty*h+ry*h*.3m)))));
            lines.Add(new(tip,GridGeometry.Round(new(new(tip.X.Inches+sign*tx*h-rx*h*.3m),new(tip.Y.Inches+sign*ty*h-ry*h*.3m)))));
        }
        var label=new DraftLabel(Polar((begin+end)/2,radius.Inches+a.DetailTextHeight.Inches),a.DimensionPreferences?.FormatAngle(measurement)??measurement.ToString("0.0000",CultureInfo.InvariantCulture)+"°") {TextHeight=a.DetailTextHeight,Style=new(){Height=a.DetailTextHeight,Justification=TextJustification.MiddleCenter,Layer="DIMENSIONS"}};
        return new(lines.ToImmutable(),[label],[]){Arcs=[new(center,radius,begin,end)]};
    }
    public static PlanPoint Placement(ProjectSnapshot p,string plan,DrawingLineReference first,DrawingLineReference second,PlanPoint firstPick,PlanPoint secondPick)
    {
        var center=Intersection(Resolve(p,plan,first),Resolve(p,plan,second));if(firstPick==center || secondPick==center)throw new ArgumentException("Choose points away from the line intersection to determine the angle sector.");var a=Angle(center,firstPick);var b=Angle(center,secondPick);var delta=PlanTransform.Normalize(b-a);if(delta>180)delta-=360;
        var radius=decimal.Max(12,decimal.Min(JoistGeometry.Distance(center,firstPick).Inches,JoistGeometry.Distance(center,secondPick).Inches)*.65m);var (x,y)=PlanTransform.Trig(a+delta/2);
        return GridGeometry.Round(new(new(center.X.Inches+x*radius),new(center.Y.Inches+y*radius)));
    }
    public static PlanPoint Intersection(DimensionReferenceLine a,DimensionReferenceLine b)
    {
        var (ux,uy)=DimensionGeometry.Unit(a.Start,a.End);var (vx,vy)=DimensionGeometry.Unit(b.Start,b.End);var cross=ux*vy-uy*vx;
        if(decimal.Abs(cross)<.00000001m)throw new ArgumentException("An angle dimension needs two nonparallel lines.");
        var dx=(b.Start.X-a.Start.X).Inches;var dy=(b.Start.Y-a.Start.Y).Inches;var t=(dx*vy-dy*vx)/cross;
        return GridGeometry.Round(new(new(a.Start.X.Inches+ux*t),new(a.Start.Y.Inches+uy*t)));
    }
    private static decimal Angle(PlanPoint a,PlanPoint b)=>PlanTransform.Normalize((decimal)(Math.Atan2((double)(b.Y-a.Y).Inches,(double)(b.X-a.X).Inches)*180/Math.PI));
}
