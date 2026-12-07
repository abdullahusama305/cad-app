namespace JoistDetailer.Core;
public static class DraftArcs
{
    public static DrawingAnnotation Create(string plan,CircularArc curve)=>WithCurve(new(Guid.NewGuid(),plan,AnnotationKind.DraftArc,default,default,"","",1,null,[]),curve);
    public static DrawingAnnotation FromThreePoints(string plan,PlanPoint start,PlanPoint through,PlanPoint end)=>Create(plan,CircularArc.FromThreePoints(start,through,end));
    public static DrawingAnnotation FromRadius(string plan,PlanPoint start,PlanPoint end,Length radius,bool clockwise=false,bool major=false)=>Create(plan,CircularArc.FromRadius(start,end,radius,clockwise,major));
    public static DrawingAnnotation WithCurve(DrawingAnnotation item,CircularArc curve)
    {
        curve.Validate();var result=item with {Kind=AnnotationKind.DraftArc,DraftArc=curve,Start=curve.Start,End=curve.End,DraftIntermediatePoints=[],DraftClosed=false,DraftRotationDegrees=0};DraftPrimitives.Validate(result);return result;
    }
    public static DrawingAnnotation ToLine(DrawingAnnotation item)
    {
        if(item.Kind!=AnnotationKind.DraftArc || item.DraftArc is null)throw new ArgumentException("Choose an arc.");
        var result=item with {Kind=AnnotationKind.DraftLine,DraftArc=null};DraftPrimitives.Validate(result);return result;
    }
    public static DrawingAnnotation Trim(DrawingAnnotation item,PlanPoint cut,bool keepStart)=>WithCurve(item,(item.DraftArc??throw new ArgumentException("Choose an arc.")).Trim(cut,keepStart));
    public static DrawingAnnotation SetGrip(DrawingAnnotation item,int index,PlanPoint at)
    {
        var curve=item.DraftArc??throw new ArgumentException("Choose an arc.");
        return WithCurve(item,index switch {0=>CircularArc.FromThreePoints(at,curve.Point(.5m),curve.End),1=>CircularArc.FromThreePoints(curve.Start,curve.Point(.5m),at),2=>CircularArc.FromThreePoints(curve.Start,at,curve.End),3=>curve with {Center=at},_=>throw new ArgumentException("Choose an arc endpoint, midpoint or center grip.")});
    }
}
