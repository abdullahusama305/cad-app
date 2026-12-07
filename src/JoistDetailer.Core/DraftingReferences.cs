using System.Collections.Immutable;

namespace JoistDetailer.Core;

/// <summary>Rigid decimal transform. Local dimensions are never overwritten by rotated coordinates.</summary>
public sealed record PlanTransform(decimal Degrees, PlanPoint Translation)
{
    public static PlanTransform Identity { get; } = new(0, default);
    public static decimal Normalize(decimal degrees) => (degrees % 360 + 360) % 360;
    public static (decimal Cos, decimal Sin) Trig(decimal degrees)
    {
        degrees = Normalize(degrees);
        if (degrees == 0) return (1, 0); if (degrees == 90) return (0, 1);
        if (degrees == 180) return (-1, 0); if (degrees == 270) return (0, -1);
        if (degrees > 180) degrees -= 360;
        var x = degrees * 3.1415926535897932384626433833m / 180;
        decimal sin = x, cos = 1, s = x, c = 1;
        for (var n = 1; n < 24; n++) { s *= -x*x/((2*n)*(2*n+1)); c *= -x*x/((2*n-1)*(2*n)); sin += s; cos += c; }
        return (cos, sin);
    }
    public PlanPoint Apply(PlanPoint p)
    {
        var (c,s) = Trig(Degrees);
        return new(new(p.X.Inches*c-p.Y.Inches*s+Translation.X.Inches), new(p.X.Inches*s+p.Y.Inches*c+Translation.Y.Inches));
    }
    public PlanPoint Inverse(PlanPoint p) => new PlanTransform(-Degrees, default).Apply(new(new(p.X.Inches-Translation.X.Inches),new(p.Y.Inches-Translation.Y.Inches)));
    public PlanTransform Rotate(decimal angle, PlanPoint pivot)
    {
        var rotated = new PlanTransform(angle,default).Apply(new(new(Translation.X.Inches-pivot.X.Inches),new(Translation.Y.Inches-pivot.Y.Inches)));
        return new(Normalize(Degrees+angle),new(new(rotated.X.Inches+pivot.X.Inches),new(rotated.Y.Inches+pivot.Y.Inches)));
    }
}

public static class GridGeometry
{
    public static CircularArc? Curve(GridAxis a)=>a.Curve?.Transform(a.Transform);
    public static PlanPoint LocalPoint(GridAxis a, Length along) => a.Curve is {} curve?curve.Point(along.Inches/curve.Length.Inches):a.Family == GridAxisFamily.X ? new(a.Coordinate,along) : new(along,a.Coordinate);
    public static PlanPoint Point(GridAxis a, Length along) => Curve(a) is {} curve?curve.Point(along.Inches/a.End.Inches):Round(a.Transform.Apply(LocalPoint(a,along)));
    public static (PlanPoint Start, PlanPoint End) Ends(GridAxis a) => (Point(a,a.Start),Point(a,a.End));
    public static bool Parallel(GridAxis a, GridAxis b) => a.Curve is null && b.Curve is null && PlanTransform.Normalize(a.Transform.Degrees+(a.Family==GridAxisFamily.X?90:0)-b.Transform.Degrees-(b.Family==GridAxisFamily.X?90:0)) % 180 == 0;
    public static PlanPoint? Intersection(PlanPoint a, PlanPoint b, PlanPoint c, PlanPoint d, bool segments = true)
    {
        var rx=b.X.Inches-a.X.Inches; var ry=b.Y.Inches-a.Y.Inches;
        var sx=d.X.Inches-c.X.Inches; var sy=d.Y.Inches-c.Y.Inches;
        var det=rx*sy-ry*sx;
        if (decimal.Abs(det)<0.000000000001m) return null;
        var dx=c.X.Inches-a.X.Inches; var dy=c.Y.Inches-a.Y.Inches;
        var t=(dx*sy-dy*sx)/det; var u=(dx*ry-dy*rx)/det;
        if (segments && (t < -0.000000001m || t > 1.000000001m || u < -0.000000001m || u > 1.000000001m)) return null;
        return Round(new(new(a.X.Inches+t*rx),new(a.Y.Inches+t*ry)));
    }
    public static PlanPoint Round(PlanPoint p) => new(new(decimal.Round(p.X.Inches,6,MidpointRounding.AwayFromZero)),new(decimal.Round(p.Y.Inches,6,MidpointRounding.AwayFromZero)));
    public static PlanPoint? Intersection(GridAxis a, GridAxis b, bool segments = true)
    {var points=Intersections(a,b,segments);return points.Length switch {0=>null,1=>points[0],_=>throw new ArgumentException("These references have more than one intersection. Select the intended crossing to retain its branch.")};}
    public static ImmutableArray<PlanPoint> Intersections(GridAxis a,GridAxis b,bool segments=true)
    {var x=Ends(a);var y=Ends(b);return Intersections(x.Start,x.End,Curve(a),y.Start,y.End,Curve(b),segments);}
    public static ImmutableArray<PlanPoint> Intersections(PlanPoint start,PlanPoint end,CircularArc? curve,PlanPoint otherStart,PlanPoint otherEnd,CircularArc? otherCurve,bool segments=true)
    {
        if(curve is not null)return otherCurve is null?curve.Intersections(otherStart,otherEnd,segments):curve.Intersections(otherCurve);
        if(otherCurve is not null){var (x,y)=DimensionGeometry.Unit(start,end);return [..otherCurve.Intersections(start,end,segments).OrderBy(p=>(p.X.Inches-start.X.Inches)*x+(p.Y.Inches-start.Y.Inches)*y)];}
        return Intersection(start,end,otherStart,otherEnd,segments) is {} point?[point]:[];
    }
    public static (PlanPoint Start, PlanPoint End, PlanPoint Label, PlanPoint ExtensionStart, PlanPoint ExtensionEnd) Dimension(ReferenceSystem system, GridDimension d)
    {
        var a=system.Axes.Single(a=>a.Id==d.FirstAxisId); var b=system.Axes.Single(a=>a.Id==d.SecondAxisId);
        if (!Parallel(a,b)) throw new ArgumentException("A grid dimension requires parallel axes. Remove the linked dimension before rotating just one of its axes.");
        var p=Point(a,d.LineCoordinate);
        var normal=a.Transform.Apply(a.Family==GridAxisFamily.X ? new(new(a.Coordinate.Inches+1),d.LineCoordinate) : new(d.LineCoordinate,new(a.Coordinate.Inches+1)));
        var ends=Ends(b); var q=Intersection(p,normal,ends.Start,ends.End,false) ?? throw new ArgumentException("Cannot resolve dimension.");
        var localQ=a.Transform.Inverse(q); var localP=LocalPoint(a,d.LineCoordinate);
        var label=a.Family==GridAxisFamily.X ? new PlanPoint(new((localP.X.Inches+localQ.X.Inches)/2+d.LabelOffset.Inches),d.LineCoordinate+d.LabelNormalOffset) : new PlanPoint(d.LineCoordinate+d.LabelNormalOffset,new((localP.Y.Inches+localQ.Y.Inches)/2+d.LabelOffset.Inches));
        var e1=Ends(a); var e2=Ends(b);
        PlanPoint Nearest((PlanPoint Start,PlanPoint End) e,PlanPoint point) => JoistGeometry.Distance(e.Start,point).Inches <= JoistGeometry.Distance(e.End,point).Inches ? e.Start:e.End;
        return (p,q,Round(a.Transform.Apply(label)),Nearest(e1,p),Nearest(e2,q));
    }
}

public sealed record ConstructionLine(Guid Id,string PlanId,string Name,PlanPoint Start,PlanPoint End,bool Visible = true)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CircularArc? Curve {get;init;}
    public static ConstructionLine AtAngle(string plan,string name,PlanPoint start,Length distance,decimal degrees)
    {
        if(distance.Inches<=0) throw new ArgumentException("Construction line length must be positive.");
        var end=new PlanTransform(degrees,start).Apply(new(distance,Length.Zero));
        return new(Guid.NewGuid(),plan,name,start,GridGeometry.Round(end));
    }
    public ConstructionLine Rotate(decimal degrees,PlanPoint pivot)
    { var t=new OrthogonalTransform(AssemblyTransform.RotateArbitrary,pivot,default,degrees);var curve=Curve?.Transform(t);return this with {Start=curve?.Start??t.Point(Start),End=curve?.End??t.Point(End),Curve=curve}; }
}
public sealed record IntersectionReference(Guid FirstId,Guid SecondId)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int IntersectionIndex {get;init;}
    public PlanPoint Resolve(ProjectSnapshot p,string plan)
    {
        (PlanPoint Start,PlanPoint End,CircularArc? Curve) Ends(Guid id)
        {
            var axis=p.ReferenceSystems.SelectMany(s=>s.Axes).SingleOrDefault(a=>a.Id==id);
            if(axis is not null){var e=GridGeometry.Ends(axis);return(e.Start,e.End,GridGeometry.Curve(axis));}
            var line=p.ConstructionLines.SingleOrDefault(l=>l.Id==id && l.PlanId==plan) ?? throw new ArgumentException("A column references this line. Move or remove the column before deleting its reference.");
            return (line.Start,line.End,line.Curve);
        }
        if(FirstId==SecondId) throw new ArgumentException("Choose two different intersecting references.");
        var a=Ends(FirstId); var b=Ends(SecondId);
        var points=GridGeometry.Intersections(a.Start,a.End,a.Curve,b.Start,b.End,b.Curve);
        return IntersectionIndex>=0 && IntersectionIndex<points.Length?points[IntersectionIndex]:throw new ArgumentException("Column references no longer have the selected intersection branch within their extents. Extend the references or reposition the column.");
    }
}
public static class DraftingReferences
{
    public static IEnumerable<(IntersectionReference Reference,PlanPoint Point,string Name)> Intersections(ProjectSnapshot p,string plan,Guid? systemId=null,bool visibleOnly=true)
    {
        systemId ??= p.Plans.SingleOrDefault(x=>x.Name==plan)?.ReferenceSystemId;
        var lines=p.ReferenceSystems.Where(s=>systemId is null || s.Id==systemId).SelectMany(s=>s.Axes).Where(a=>!visibleOnly || DrawingLayers.Visible(p,"GRID") && a.State!=GridAxisDisplayState.Invisible).Select(a=>(a.Id,a.Name,Ends:GridGeometry.Ends(a),Curve:GridGeometry.Curve(a)))
            .Concat(p.ConstructionLines.Where(l=>l.PlanId==plan && (!visibleOnly || DrawingLayers.Visible(p,"CONSTRUCTION") && l.Visible)).Select(l=>(l.Id,l.Name,Ends:(l.Start,l.End),l.Curve))).ToArray();
        for(var i=0;i<lines.Length;i++) for(var j=i+1;j<lines.Length;j++)
        {var a=lines[i];var b=lines[j];var points=GridGeometry.Intersections(a.Ends.Item1,a.Ends.Item2,a.Curve,b.Ends.Item1,b.Ends.Item2,b.Curve);for(var k=0;k<points.Length;k++)yield return(new(a.Id,b.Id){IntersectionIndex=k},points[k],a.Name+" / "+b.Name+(points.Length>1?$" / crossing {k+1}":""));}
    }
    public static IntersectionReference At(ProjectSnapshot p,string plan,PlanPoint point,Guid? systemId=null,bool visibleOnly=true) => Intersections(p,plan,systemId,visibleOnly).Where(i=>i.Point==GridGeometry.Round(point)).Select(i=>i.Reference).FirstOrDefault()
        ?? throw new ArgumentException("Columns must be placed at a visible grid or construction-line intersection. Enable object snap and select the intended intersection.");
    public static ProjectSnapshot CheckColumnChanges(ProjectSnapshot before,ProjectSnapshot next)
    {
        return next with {Supports=next.Supports.Select(s=>
        {
            if(s.Kind!=SupportKind.Column) return s;
            var old=before.Supports.SingleOrDefault(x=>x.Id==s.Id);
            if(old is not null && old.Kind==s.Kind && old.PlanId==s.PlanId && old.Start==s.Start && old.StartGrid==s.StartGrid && old.Intersection==s.Intersection) return s;
            if(s.Intersection is not null) return s;
            var point=s.StartGrid?.Resolve(next) ?? s.Start;
            return s with {Start=point,End=point,Intersection=At(next,s.PlanId,point,visibleOnly:false),StartGrid=null,EndGrid=null};
        }).ToImmutableArray()};
    }
    public static void Validate(ProjectSnapshot p,HashSet<Guid> ids)
    {
        if(p.ConstructionLines.IsDefault || p.HiddenDrawingLayers.IsDefault) throw new ArgumentException("Drawing layers and construction lines must be initialized.");
        if(p.HiddenDrawingLayers.Distinct().Count()!=p.HiddenDrawingLayers.Length || p.HiddenDrawingLayers.Any(s=>!DrawingLayers.All.Contains(s))) throw new ArgumentException("Unknown or repeated drawing layer.");
        foreach(var l in p.ConstructionLines)
        {
            if(l.Id==Guid.Empty || !ids.Add(l.Id) || string.IsNullOrWhiteSpace(l.PlanId) || string.IsNullOrWhiteSpace(l.Name) || l.Curve is null && l.Start==l.End) throw new ArgumentException("Construction lines require a unique ID, plan, name and two different points.");
            if(l.Curve is {} curve){curve.Validate();if(l.Start!=curve.Start || l.End!=curve.End)throw new ArgumentException("Construction arc endpoints must match its circular geometry.");}
        }
        foreach(var s in p.Supports.Where(s=>s.Intersection is not null))
            if(s.Kind!=SupportKind.Column || s.StartGrid is not null || s.EndGrid is not null || s.Start!=s.Intersection!.Resolve(p,s.PlanId)) throw new ArgumentException("Column location must match its linked intersection.");
    }
}
public static class DrawingLayers
{
    public static string For(DrawingAnnotation a) => a.Kind is AnnotationKind.SupportDimensions or AnnotationKind.MemberDimensions or AnnotationKind.PointDimension
        ? "DIMENSIONS" : a.Kind==AnnotationKind.GroupMark ? "MEMBER_LABELS" : All.Contains(a.Layer) ? a.Layer : "OTHER";
    public static ImmutableArray<string> All => ["COLUMNS","BEAMS","JOISTS","JOIST_GIRDERS","WALLS","DIMENSIONS","MEMBER_LABELS","GRID","GRID_MARKS","CONSTRUCTION","OTHER"];
    public static string For(SupportElement s) => s.Kind switch { SupportKind.Column=>"COLUMNS",SupportKind.JoistGirder=>"JOIST_GIRDERS",SupportKind.ConcreteWall=>"WALLS",_=>"BEAMS" };
    public static bool Visible(ProjectSnapshot p,string layer) => !p.HiddenDrawingLayers.Contains(layer);
}
