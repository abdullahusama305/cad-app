using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>Rectangle orientation and ellipse coordinate editing. No framing or design effect.</summary>
public static class DraftShapes
{
    public static PlanPoint Center(DrawingAnnotation a)=>new((a.Start.X+a.End.X)*.5m,(a.Start.Y+a.End.Y)*.5m);
    public static ImmutableArray<PlanPoint> RectangleCorners(DrawingAnnotation a)
    {
        if(a.Kind!=AnnotationKind.DraftRectangle)throw new ArgumentException("Choose a rectangle.");
        var center=Center(a);
        return [..new[]{a.Start,new PlanPoint(a.End.X,a.Start.Y),a.End,new(a.Start.X,a.End.Y)}.Select(p=>RotatePoint(p,a.DraftRotationDegrees,center))];
    }
    public static DrawingAnnotation RectangleFromCorners(DrawingAnnotation a,PlanPoint first,PlanPoint opposite)
    {
        var old=RectangleCorners(a);if(first==old[0] && opposite==old[2])return a;
        var center=new PlanPoint((first.X+opposite.X)*.5m,(first.Y+opposite.Y)*.5m);
        var result=a with {Start=RotatePoint(first,-a.DraftRotationDegrees,center),End=RotatePoint(opposite,-a.DraftRotationDegrees,center)};DraftPrimitives.Validate(result);return result;
    }
    public static DrawingAnnotation RotateRectangle(DrawingAnnotation a,decimal delta,PlanPoint pivot)
    {
        if(a.Kind!=AnnotationKind.DraftRectangle || delta is <-360 or >360)throw new ArgumentException("Choose a rectangle and an angle from -360 to 360 degrees.");
        var center=Center(a);var next=RotatePoint(center,delta,pivot);var shift=new PlanPoint(next.X-center.X,next.Y-center.Y);
        return DraftPrimitives.Move(a,shift) with {DraftRotationDegrees=PlanTransform.Normalize(a.DraftRotationDegrees+delta)};
    }
    public static DrawingAnnotation TransformRectangle(DrawingAnnotation a,OrthogonalTransform transform)
    {
        var center=transform.Point(Center(a));var x=(a.End.X-a.Start.X)*.5m;var y=(a.End.Y-a.Start.Y)*.5m;
        if(transform.Operation is AssemblyTransform.MirrorVertical or AssemblyTransform.MirrorHorizontal)y*= -1;
        return a with {Start=new(center.X-x,center.Y-y),End=new(center.X+x,center.Y+y),DraftRotationDegrees=transform.Angle(a.DraftRotationDegrees)};
    }
    private static PlanPoint RotatePoint(PlanPoint point,decimal angle,PlanPoint pivot)=>GridGeometry.Round(new PlanTransform(angle,pivot).Apply(new(new(point.X.Inches-pivot.X.Inches),new(point.Y.Inches-pivot.Y.Inches))));
    public static PlanPoint CircleCorner(PlanPoint first,PlanPoint cursor)
    {
        var dx=(cursor.X-first.X).Inches;var dy=(cursor.Y-first.Y).Inches;var side=decimal.Max(decimal.Abs(dx),decimal.Abs(dy));
        return new(first.X+new Length(side*(dx<0?-1:1)),first.Y+new Length(side*(dy<0?-1:1)));
    }
    public static DrawingAnnotation Ellipse(DrawingAnnotation item,PlanPoint center,Length horizontalRadius,Length verticalRadius)
    {
        if(item.Kind!=AnnotationKind.DraftEllipse || horizontalRadius.Inches<=0 || verticalRadius.Inches<=0)throw new ArgumentException("Ellipse radii must be greater than zero.");
        return item with {Start=new(center.X-horizontalRadius,center.Y-verticalRadius),End=new(center.X+horizontalRadius,center.Y+verticalRadius)};
    }
    /// <summary>Entered center coordinates use a common system transform and its recorded origin; individual axis transformations are not a coordinate frame.</summary>
    public static PlanTransform CoordinateFrame(ReferenceSystem system)
    {
        var transforms=system.Axes.Select(a=>a.Transform).Distinct().ToArray();if(transforms.Length>1)throw new ArgumentException("This reference system has independently transformed axes. Use Global center coordinates.");
        var t=transforms.FirstOrDefault()??PlanTransform.Identity;return new(t.Degrees,t.Apply(new(system.OriginX,system.OriginY)));
    }
}
