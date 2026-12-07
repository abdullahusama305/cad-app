using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewExtendLine(Guid id,PlanPoint pick,bool construction=false)
    {
        if(construction)
        {
            var old=Project.ConstructionLines.Single(l=>l.Id==id);
            if(old.Curve is not null)throw new ArgumentException("Extend a straight construction line. Use Arc properties to change a curved reference.");
            var (a,b)=ExtendedEnds(old.Start,old.End,pick);var next=old with {Start=a,End=b};
            var result=NormalizeGeometry(Project with {ConstructionLines=Project.ConstructionLines.Replace(old,next)});result.Validate();
            return new(Project,result,"Extend the construction line along its existing direction; identity and linked crossings are retained.",[]);
        }
        var item=Project.Annotations.Single(a=>a.Id==id);
        if(item.Kind!=AnnotationKind.DraftLine || !item.DraftIntermediatePoints.IsEmpty || item.DraftClosed)throw new ArgumentException("Extend a single straight drawing line. Edit arc angles or polyline vertices in Properties.");
        var (start,end)=ExtendedEnds(item.Start,item.End,pick);
        return PreviewArcAnnotation(item,item with {Start=start,End=end},"Extend the drawing line along its existing direction; identity and style are retained.");
    }
    private static (PlanPoint Start,PlanPoint End) ExtendedEnds(PlanPoint start,PlanPoint end,PlanPoint pick)
    {
        var (x,y)=DimensionGeometry.Unit(start,end);var station=(pick.X.Inches-start.X.Inches)*x+(pick.Y.Inches-start.Y.Inches)*y;var length=JoistGeometry.Distance(start,end).Inches;
        if(station>=-.000001m && station<=length+.000001m)throw new ArgumentException("Pick beyond either end of the line to extend it.");
        var projected=GridGeometry.Round(new(new(start.X.Inches+station*x),new(start.Y.Inches+station*y)));
        return station<0?(projected,end):(start,projected);
    }
}
