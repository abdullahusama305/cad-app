using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>Independent drawing geometry; never contributes members, loads or BOM quantities.</summary>
public static class DraftPrimitives
{
    public static ImmutableArray<PlanPoint> Vertices(DrawingAnnotation item)=>[item.Start,..item.DraftIntermediatePoints,item.End];
    public static bool IsKind(AnnotationKind kind) => kind is AnnotationKind.DraftLine or AnnotationKind.DraftRectangle or AnnotationKind.DraftEllipse or AnnotationKind.DraftPoint or AnnotationKind.DraftArc;
    public static string Name(AnnotationKind kind) => kind switch { AnnotationKind.DraftLine=>"Line",AnnotationKind.DraftRectangle=>"Rectangle",AnnotationKind.DraftEllipse=>"Ellipse",AnnotationKind.DraftPoint=>"Reference point (dot)",AnnotationKind.DraftArc=>"Arc",_=>throw new ArgumentException("Choose a drafting tool.") };
    public static void Validate(DrawingAnnotation item)
    {
        if(item.DraftRotationDegrees is <0 or >=360 || item.Kind!=AnnotationKind.DraftRectangle && item.DraftRotationDegrees!=0)throw new ArgumentException("Rectangle orientation must be 0 to less than 360 degrees; other primitive types have no stored rotation.");
        if(item.DraftIntermediatePoints.IsDefault || item.DraftIntermediatePoints.Length>9998 || item.Kind!=AnnotationKind.DraftLine && (!item.DraftIntermediatePoints.IsEmpty||item.DraftClosed))throw new ArgumentException("Only lines support up to 10,000 vertices.");
        if(item.Kind==AnnotationKind.DraftLine)
        {
            var vertices=Vertices(item);
            if(vertices.Zip(vertices.Skip(1)).Any(pair=>pair.First==pair.Second) || item.DraftClosed && (vertices.Length<3 || vertices[0]==vertices[^1]))throw new ArgumentException("Line segments need distinct neighboring vertices; Closed requires at least three vertices without a repeated endpoint.");
        }
        if(!IsKind(item.Kind) || !item.Members.IsEmpty || !item.DetailAnchors.IsEmpty || !item.BridgingStations.IsEmpty || item.WeightPounds is not null || item.Quantity!=1 || item.Material.Length!=0 || item.TextRotationDegrees!=0)
            throw new ArgumentException("Drafting primitives use independent points, without member links, weights or quantities.");
        if(item.Kind==AnnotationKind.DraftArc)
        {
            var arc=item.DraftArc??throw new ArgumentException("An arc primitive needs its circular geometry.");arc.Validate();if(item.Start!=arc.Start || item.End!=arc.End)throw new ArgumentException("Arc endpoints must match its circular geometry.");
        }
        else if(item.Kind==AnnotationKind.DraftPoint)
        {
            if(item.Start!=item.End || item.PointDiameter.Inches is <=0 or >120) throw new ArgumentException("A reference dot needs one point and a diameter greater than zero, at most 120 inches.");
        }
        else if(item.Start==item.End || item.Kind is AnnotationKind.DraftRectangle or AnnotationKind.DraftEllipse && (item.Start.X==item.End.X || item.Start.Y==item.End.Y))
            throw new ArgumentException("Choose distinct line endpoints or two corners with nonzero width and height.");
    }
    public static DrawingAnnotation Create(string plan,AnnotationKind kind,PlanPoint start,PlanPoint end,Length? diameter=null)
    {
        var item=new DrawingAnnotation(Guid.NewGuid(),plan,kind,start,kind==AnnotationKind.DraftPoint?start:end,"","",1,null,[]) {PointDiameter=diameter ?? new(6)};
        Validate(item); return item;
    }
    public static AnnotationGeometry Geometry(DrawingAnnotation item)
    {
        Validate(item);
        if(item.Kind==AnnotationKind.DraftArc)return new([],[],[]){Arcs=item.DraftArc!.ToDraftArcs()};
        if(item.Kind==AnnotationKind.DraftPoint) return new([],[],[]) {Dots=[new(item.Start,item.PointDiameter*.5m)]};
        if(item.Kind==AnnotationKind.DraftLine){var points=Vertices(item);var lines=points.Zip(points.Skip(1),(a,b)=>new DraftSegment(a,b)).ToImmutableArray();if(item.DraftClosed)lines=lines.Add(new(points[^1],points[0]));return new(lines,[],[]);}
        if(item.Kind==AnnotationKind.DraftRectangle)
        {
            var p=DraftShapes.RectangleCorners(item);return new([new(p[0],p[1]),new(p[1],p[2]),new(p[2],p[3]),new(p[3],p[0])],[],[]);
        }
        var center=new PlanPoint((item.Start.X+item.End.X)*.5m,(item.Start.Y+item.End.Y)*.5m);
        return new([],[],[]) {Ellipses=[new(center,new(decimal.Abs((item.End.X-item.Start.X).Inches)/2),new(decimal.Abs((item.End.Y-item.Start.Y).Inches)/2))]};
    }
    public static DrawingAnnotation Move(DrawingAnnotation item,PlanPoint delta) => item.Kind==AnnotationKind.DraftArc?DraftArcs.WithCurve(item,item.DraftArc!.Translate(delta)):item with
    {Start=new(item.Start.X+delta.X,item.Start.Y+delta.Y),End=new(item.End.X+delta.X,item.End.Y+delta.Y),DraftIntermediatePoints=item.DraftIntermediatePoints.Select(p=>new PlanPoint(p.X+delta.X,p.Y+delta.Y)).ToImmutableArray()};
    public static DrawingAnnotation SetGrip(DrawingAnnotation item,int index,PlanPoint at)
    {
        if(item.Kind==AnnotationKind.DraftArc)return DraftArcs.SetGrip(item,index,at);
        if(item.Kind==AnnotationKind.DraftRectangle){var corners=DraftShapes.RectangleCorners(item);return index switch {0=>DraftShapes.RectangleFromCorners(item,at,corners[2]),1=>DraftShapes.RectangleFromCorners(item,corners[0],at),_=>throw new ArgumentException("Choose a rectangle corner grip.")};}
        var changed=item.Kind==AnnotationKind.DraftPoint?item with {Start=at,End=at}:index switch
        {0=>item with {Start=at},1=>item with {End=at},_ when item.Kind==AnnotationKind.DraftLine && index>=2 && index-2<item.DraftIntermediatePoints.Length=>item with {DraftIntermediatePoints=item.DraftIntermediatePoints.SetItem(index-2,at)},_=>throw new ArgumentException("Choose an endpoint/corner grip.")};
        Validate(changed); return changed;
    }
    public static IEnumerable<(PlanPoint Point,string Label)> Snaps(ProjectSnapshot project,string plan)
    {
        foreach(var a in project.Annotations.Where(a=>a.Plan==plan && a.IsDraftPrimitive && DrawingLayers.Visible(project,DrawingLayers.For(a))))
        {
            if(a.Kind==AnnotationKind.DraftArc){var curve=a.DraftArc!;yield return(curve.Start,"Arc start");yield return(curve.End,"Arc end");yield return(curve.Point(.5m),"Arc midpoint");yield return(curve.Center,"Arc center");continue;}
            if(a.Kind==AnnotationKind.DraftEllipse)
            {
                var e=Geometry(a).Ellipses[0]; yield return(e.Center,"Ellipse center");
                yield return(new(e.Center.X-e.RadiusX,e.Center.Y),"Ellipse quadrant");yield return(new(e.Center.X+e.RadiusX,e.Center.Y),"Ellipse quadrant");
                yield return(new(e.Center.X,e.Center.Y-e.RadiusY),"Ellipse quadrant");yield return(new(e.Center.X,e.Center.Y+e.RadiusY),"Ellipse quadrant");
            }
            else
            {
                if(a.Kind==AnnotationKind.DraftRectangle){foreach(var corner in DraftShapes.RectangleCorners(a))yield return(corner,"Rectangle corner");yield return(DraftShapes.Center(a),"Rectangle center");continue;}
                yield return(a.Start,Name(a.Kind));
                if(a.Kind!=AnnotationKind.DraftPoint) yield return(a.End,Name(a.Kind));
                if(a.Kind==AnnotationKind.DraftRectangle){yield return(new(a.End.X,a.Start.Y),"Rectangle corner");yield return(new(a.Start.X,a.End.Y),"Rectangle corner");}
                if(a.Kind==AnnotationKind.DraftLine){foreach(var point in a.DraftIntermediatePoints)yield return(point,"Line vertex");foreach(var segment in Geometry(a).Lines)yield return(new((segment.Start.X+segment.End.X)*.5m,(segment.Start.Y+segment.End.Y)*.5m),"Line midpoint");}
            }
        }
    }
}
public sealed record DraftEllipse(PlanPoint Center,Length RadiusX,Length RadiusY);
public sealed record DraftDot(PlanPoint Center,Length Radius);
