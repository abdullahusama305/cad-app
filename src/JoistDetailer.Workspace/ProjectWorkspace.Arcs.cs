using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewArcToAxis(Guid annotationId,Guid systemId,string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);var item=Project.Annotations.Single(a=>a.Id==annotationId);var curve=item.DraftArc??throw new ArgumentException("Choose a drawing arc.");var system=FindReferenceSystem(systemId);
        var axis=new GridAxis(item.Id,name.Trim(),GridAxisFamily.X,Length.Zero,Length.Zero,curve.Length,GridBubblePlacement.Both,GridAxisDisplayState.Visible){Curve=curve};
        var next=Project with {Annotations=Project.Annotations.Remove(item),ReferenceSystems=Project.ReferenceSystems.Replace(system,system with {Axes=system.Axes.Add(axis)})};next.Validate();
        return new(Project,next,"Substitute the arc with an arched global axis. Circular geometry and identity are retained; dimensions and crossings use the actual arc.",[axis.Id]);
    }
    public DetailingPreview PreviewAxisCurve(Guid systemId,Guid axisId,CircularArc? worldCurve)
    {
        var system=FindReferenceSystem(systemId);var old=system.Axes.Single(a=>a.Id==axisId);var ends=GridGeometry.Ends(old);GridAxis next;
        if(worldCurve is null)
        {
            if(old.Curve is null)throw new ArgumentException("Choose an arched axis to convert to a line.");
            if(ends.Start==ends.End)throw new ArgumentException("Trim the full circular axis before converting it to a line.");
            next=old with {Curve=null,Family=GridAxisFamily.Y,Coordinate=Length.Zero,Start=Length.Zero,End=JoistGeometry.Distance(ends.Start,ends.End),Transform=new(CircularArc.Angle(ends.End.X.Inches-ends.Start.X.Inches,ends.End.Y.Inches-ends.Start.Y.Inches),ends.Start),StartBubbleOffset=default,EndBubbleOffset=default};
        }
        else{worldCurve.Validate();next=old with {Curve=worldCurve,Coordinate=Length.Zero,Start=Length.Zero,End=worldCurve.Length,Transform=PlanTransform.Identity,StartBubbleOffset=default,EndBubbleOffset=default};}
        var result=NormalizeGeometry(Project with {AxisLevelDisplays=Project.AxisLevelDisplays.Select(r=>r.AxisId==axisId?r with {Start=null,End=null,StartBubbleOffset=null,EndBubbleOffset=null}:r).ToImmutableArray(),ReferenceSystems=Project.ReferenceSystems.Replace(system,system with {Axes=system.Axes.Replace(old,next)})});result.Validate();
        return new(Project,result,worldCurve is null?"Convert arched axis to its endpoint chord; dependent crossings are recalculated.":"Edit the actual curved axis; dependent crossings follow their selected branch. Straight-line dimension constraints must remain valid.",[]);
    }
    public DetailingPreview PreviewConstructionCurve(Guid id,CircularArc? worldCurve)
    {
        var old=Project.ConstructionLines.Single(l=>l.Id==id);worldCurve?.Validate();var next=old with {Curve=worldCurve,Start=worldCurve?.Start??old.Start,End=worldCurve?.End??old.End};
        var result=NormalizeGeometry(Project with {ConstructionLines=Project.ConstructionLines.Replace(old,next)});result.Validate();return new(Project,result,"Edit construction curve. Actual intersections follow the selected crossing branch; straight-line linked dimensions must remain valid.",[]);
    }
    public DetailingPreview PreviewLineToArc(Guid annotationId,PlanPoint throughPoint)
    {
        var old=Project.Annotations.Single(a=>a.Id==annotationId);if(old.Kind!=AnnotationKind.DraftLine || !old.DraftIntermediatePoints.IsEmpty || old.DraftClosed)throw new ArgumentException("Convert a single open line segment to an arc.");
        return PreviewArcAnnotation(old,DraftArcs.WithCurve(old,CircularArc.FromThreePoints(old.Start,throughPoint,old.End)),"Convert line to an arc through the entered point; endpoints and identity are retained.");
    }
    public DetailingPreview PreviewArcToLine(Guid annotationId)
    {var old=Project.Annotations.Single(a=>a.Id==annotationId);return PreviewArcAnnotation(old,DraftArcs.ToLine(old),"Convert arc to its endpoint chord.");}
    public DetailingPreview PreviewTrimArc(Guid annotationId,PlanPoint cut,bool keepStart)
    {var old=Project.Annotations.Single(a=>a.Id==annotationId);return PreviewArcAnnotation(old,DraftArcs.Trim(old,cut,keepStart),"Trim arc at the picked radial position; retain the selected start or end portion.");}
    public DetailingPreview PreviewTrimLine(Guid annotationId,PlanPoint cut,bool keepStart)
    {
        var old=Project.Annotations.Single(a=>a.Id==annotationId);if(old.Kind!=AnnotationKind.DraftLine || !old.DraftIntermediatePoints.IsEmpty || old.DraftClosed)throw new ArgumentException("Trim a single open line segment. Edit polyline vertices explicitly.");
        var point=TrimPoint(old.Start,old.End,cut);return PreviewArcAnnotation(old,keepStart?old with {End=point}:old with {Start=point},"Trim the selected line segment at its projected picked point.");
    }
    public DetailingPreview PreviewTrimConstruction(Guid id,PlanPoint cut,bool keepStart)
    {
        var old=Project.ConstructionLines.Single(l=>l.Id==id);if(old.Curve is {} curve)return PreviewConstructionCurve(id,curve.Trim(cut,keepStart));
        var point=TrimPoint(old.Start,old.End,cut);var next=keepStart?old with {End=point}:old with {Start=point};var result=NormalizeGeometry(Project with {ConstructionLines=Project.ConstructionLines.Replace(old,next)});result.Validate();return new(Project,result,"Trim construction line; any referenced crossing must remain on the retained portion.",[]);
    }
    private static PlanPoint TrimPoint(PlanPoint start,PlanPoint end,PlanPoint pick)
    {
        var(x,y)=DimensionGeometry.Unit(start,end);var station=(pick.X.Inches-start.X.Inches)*x+(pick.Y.Inches-start.Y.Inches)*y;var length=JoistGeometry.Distance(start,end).Inches;if(station<=.000001m || station>=length-.000001m)throw new ArgumentException("Pick an interior point to trim.");return GridGeometry.Round(new(new(start.X.Inches+station*x),new(start.Y.Inches+station*y)));
    }
    private DetailingPreview PreviewArcAnnotation(DrawingAnnotation old,DrawingAnnotation item,string description)
    {var result=Project with {Annotations=Project.Annotations.Replace(old,item)};result.Validate();return new(Project,result,description,[]);}
}
