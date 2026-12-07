using System.Collections.Immutable;
namespace JoistDetailer.Core;
public sealed record RevisionCloudDefaults(Length SegmentLength,string Layer)
{
    public void Validate(ProjectSettings settings){if(SegmentLength.Inches<=0 || SegmentLength.Inches>1200 || !settings.Layers.Any(l=>l.Name==Layer))throw new ArgumentException("Cloud segment length must be positive, at most 100 feet, with an existing drawing layer.");}
    public static RevisionCloudDefaults Default=>new(new(12),"REVISION");
}
public static class RevisionCloudGeometry
{
    public static DrawingAnnotation Create(string plan,IEnumerable<PlanPoint> points,RevisionCloudDefaults defaults)
    {
        var vertices=points.ToImmutableArray();if(vertices.Length>1 && vertices[0]==vertices[^1])vertices=vertices.RemoveAt(vertices.Length-1);
        var item=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.RevisionCloud,vertices.IsEmpty?default:vertices[0],vertices.Length<2?default:vertices[^1],"","",1,null,[]){CloudVertices=vertices,CloudArcSpan=defaults.SegmentLength,CloudLayer=defaults.Layer};_=Geometry(item);return item;
    }
    public static AnnotationGeometry Geometry(DrawingAnnotation item)
    {
        var vertices=item.CloudVertices;if(vertices.IsDefault || vertices.Length is <3 or >2048 || item.CloudArcSpan.Inches<=0)throw new ArgumentException("A cloud requires 3–2048 points and a positive segment length.");
        var twiceArea=vertices.Select((p,i)=>p.X.Inches*vertices[(i+1)%vertices.Length].Y.Inches-p.Y.Inches*vertices[(i+1)%vertices.Length].X.Inches).Sum();
        if(twiceArea==0)throw new ArgumentException("A cloud must enclose a nonzero area.");if(twiceArea<0)vertices=vertices.Reverse().ToImmutableArray();
        var arcs=ImmutableArray.CreateBuilder<DraftArc>();
        for(var i=0;i<vertices.Length;i++)
        {
            var a=vertices[i];var b=vertices[(i+1)%vertices.Length];var length=JoistGeometry.Distance(a,b);if(length.Inches==0)throw new ArgumentException("Cloud neighboring vertices must differ.");var (ux,uy)=DimensionGeometry.Unit(a,b);
            var count=(int)decimal.Ceiling(length.Inches/item.CloudArcSpan.Inches);if(arcs.Count+count>2048)throw new ArgumentException("Cloud exceeds 2048 arcs. Increase segment length or use fewer points.");
            var step=length.Inches/count;var angle=(decimal)(Math.Atan2((double)uy,(double)ux)*180/Math.PI);
            for(var n=0;n<count;n++){var center=GridGeometry.Round(new(new(a.X.Inches+ux*step*(n+.5m)),new(a.Y.Inches+uy*step*(n+.5m))));arcs.Add(new(center,new(step*.5m),angle+180,angle+360));}
        }
        return new([],string.IsNullOrWhiteSpace(item.Text)?[]:[new(item.Start,item.Text)],[]){Arcs=arcs.ToImmutable()};
    }
    public static IEnumerable<(int Index,PlanPoint Point)> Grips(DrawingAnnotation item)
    {
        if(item.CloudVertices.IsEmpty){yield return(0,item.Start);yield return(1,item.End);yield return(-1,new((item.Start.X+item.End.X)*.5m,(item.Start.Y+item.End.Y)*.5m));yield break;}
        for(var i=0;i<item.CloudVertices.Length;i++)yield return(i,item.CloudVertices[i]);
        yield return(-1,new(new(item.CloudVertices.Average(p=>p.X.Inches)),new(item.CloudVertices.Average(p=>p.Y.Inches))));
    }
    public static DrawingAnnotation MoveGrip(DrawingAnnotation item,int index,PlanPoint at,PlanPoint delta)
    {
        if(index<0)return Move(item,delta);
        if(item.CloudVertices.IsEmpty)return index==0?item with {Start=at}:item with {End=at};
        var points=item.CloudVertices.SetItem(index,at);var next=item with {CloudVertices=points,Start=points[0],End=points[^1]};_=Geometry(next);return next;
    }
    public static DrawingAnnotation Move(DrawingAnnotation item,PlanPoint delta)=>item with {Start=new(item.Start.X+delta.X,item.Start.Y+delta.Y),End=new(item.End.X+delta.X,item.End.Y+delta.Y),CloudVertices=item.CloudVertices.Select(p=>new PlanPoint(p.X+delta.X,p.Y+delta.Y)).ToImmutableArray()};
}
