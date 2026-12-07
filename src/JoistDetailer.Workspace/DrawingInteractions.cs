using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public enum GridSelectionKind { Axis, Dimension }
public enum GridAlignmentSide { Left, Right, Top, Bottom }
/// <summary>Selection order is part of the interaction: the last pick is the alignment reference.</summary>
public sealed class OrderedGridSelection
{
    private readonly List<Guid> ids=[];
    public GridSelectionKind Kind {get;private set;}
    public Guid? Reference => ids.Count==0?null:ids[^1];
    public IReadOnlyList<Guid> Ids=>ids.ToArray();
    public void Clear()=>ids.Clear();
    public void Pick(GridSelectionKind kind,Guid id,bool additive)
    {
        if(id==Guid.Empty)throw new ArgumentException("Select an existing item.");
        if(!additive || kind!=Kind)ids.Clear();
        Kind=kind;ids.Remove(id);ids.Add(id);
    }
    public void Retain(IEnumerable<Guid> existing){var valid=existing.ToHashSet();ids.RemoveAll(id=>!valid.Contains(id));}
}

public sealed class DraftPrimitiveSession
{
    private readonly DrawingAnnotation? continuation;
    public ProjectSnapshot Source {get;}
    public string Plan {get;}
    public AnnotationKind Kind {get;}
    public PlanPoint? First {get;private set;}
    public bool Completed {get;private set;}
    public bool Cancelled {get;private set;}
    public Length Diameter {get;}
    public string Prompt=>Kind==AnnotationKind.DraftPoint?"Reference point (dot): click to place; Esc finishes.":First is null?$"{DraftPrimitives.Name(Kind)}: click the first {(Kind==AnnotationKind.DraftLine?"endpoint":"corner")}. Esc cancels.":$"{DraftPrimitives.Name(Kind)}: click the second {(Kind==AnnotationKind.DraftLine?"endpoint":"corner")}. Esc cancels.";
    public DraftPrimitiveSession(ProjectSnapshot source,string plan,AnnotationKind kind,Length? diameter=null,DrawingAnnotation? continueLine=null)
    {if(!DraftPrimitives.IsKind(kind))throw new ArgumentException("Choose a drafting tool.");ArgumentException.ThrowIfNullOrWhiteSpace(plan);Source=source;Plan=plan;Kind=kind;Diameter=diameter??new(6);continuation=continueLine;
     if(continuation is not null){if(kind!=AnnotationKind.DraftLine || continuation.Kind!=kind || continuation.Plan!=plan || continuation.DraftClosed || !source.Annotations.Contains(continuation))throw new ArgumentException("Continue an existing open line in this plan.");First=continuation.End;}}
    public DrawingAnnotation? Preview(PlanPoint point)
    {EnsureActive();if(continuation is not null){var next=continuation with {End=point,DraftIntermediatePoints=continuation.DraftIntermediatePoints.Add(continuation.End)};DraftPrimitives.Validate(next);return next;}return Kind==AnnotationKind.DraftPoint || First is not null?DraftPrimitives.Create(Plan,Kind,First??point,point,Diameter):null;}
    public DrawingAnnotation? Pick(PlanPoint point)
    {
        EnsureActive();
        if(Kind!=AnnotationKind.DraftPoint && First is null){First=point;return null;}
        var item=Preview(point)!;(Source with {Annotations=continuation is null?Source.Annotations.Add(item):Source.Annotations.Replace(continuation,item)}).Validate();Completed=true;return item;
    }
    public void Cancel(){Cancelled=true;First=null;}
    private void EnsureActive(){if(Cancelled || Completed)throw new InvalidOperationException("Start a new drawing command.");}
}

public sealed partial class ProjectWorkspace
{
    public void ApplyDraftPrimitive(ProjectSnapshot source,DrawingAnnotation item)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The project changed during drafting. Start the command again.");
        DraftPrimitives.Validate(item);var old=Project.Annotations.SingleOrDefault(a=>a.Id==item.Id);
        session.ApplyEdit(Project with {Annotations=old is null?Project.Annotations.Add(item):Project.Annotations.Replace(old,item)});
    }
    public void AlignSelectedGrid(OrderedGridSelection selection,Guid systemId,GridAlignmentSide? side=null)
    {
        if(selection.Ids.Count<2 || selection.Reference is not {} id)throw new ArgumentException("Ctrl+Shift+click at least two items; pick the reference last.");
        if(selection.Kind==GridSelectionKind.Dimension){AlignGridDimensions(selection.Ids,id);return;}
        if(side is null || !Enum.IsDefined(side.Value))throw new ArgumentException("Choose the alignment side.");
        var system=FindReferenceSystem(systemId);var axis=system.Axes.Single(a=>a.Id==id);var ends=GridGeometry.Ends(axis);
        var horizontal=side is GridAlignmentSide.Left or GridAlignmentSide.Right;
        var delta=horizontal?(ends.End.X-ends.Start.X).Inches:(ends.End.Y-ends.Start.Y).Inches;
        if(decimal.Abs(delta)<.000001m)throw new ArgumentException("Choose top/bottom for vertical axes or left/right for horizontal axes.");
        var minimum=side is GridAlignmentSide.Left or GridAlignmentSide.Bottom;
        var start=minimum?delta>0:delta<0;
        AlignGridEnds(systemId,selection.Ids,id,start,!start);
    }
    public void OffsetAxisToConstruction(Guid systemId,GridOffsetRequest request,string plan)
    {
        var system=FindReferenceSystem(systemId);var reference=system.Axes.Single(a=>a.Id==request.ReferenceAxisId);var result=GridOperations.AddOffsets(system with {Axes=[reference]},request);
        var added=result.Axes.Where(a=>!system.Axes.Any(old=>old.Id==a.Id)).Select(a=>
        {var ends=GridGeometry.Ends(a);return new ConstructionLine(a.Id,plan,a.Name,ends.Start,ends.End);}).ToArray();
        session.ApplyEdit(Project with {ConstructionLines=Project.ConstructionLines.AddRange(added)});
    }
}

public sealed partial class ProjectWorkspace
{
    public void RemoveGridDimensions(IEnumerable<Guid> ids)
    {
        var selected=ids.ToHashSet();if(selected.Count==0 || selected.Except(Project.GridDimensions.Select(d=>d.Id)).Any())throw new ArgumentException("Select existing grid dimensions.");
        session.ApplyEdit(Project with {GridDimensions=Project.GridDimensions.Where(d=>!selected.Contains(d.Id)).ToImmutableArray()});
    }
    public void OffsetConstructionLine(Guid id,Length spacing,int count,OffsetDirection side)
    {
        if(spacing.Inches<=0 || count is <1 or >1000 || !Enum.IsDefined(side))throw new ArgumentException("Enter positive spacing, 1–1000 lines and a side.");
        var source=Project.ConstructionLines.Single(l=>l.Id==id);if(source.Curve is not null)throw new ArgumentException("Edit or copy a construction arc with Arc Properties; straight-line parallel offset is not a radius operation.");var (x,y)=DimensionGeometry.Unit(source.Start,source.End);
        var added=Enumerable.Range(1,count).Select(n=>
        {
            var delta=new PlanPoint(new(-y*spacing.Inches*n*(int)side),new(x*spacing.Inches*n*(int)side));
            return source with {Id=Guid.NewGuid(),Name=source.Name+"_"+n,Start=GridGeometry.Round(new(source.Start.X+delta.X,source.Start.Y+delta.Y)),End=GridGeometry.Round(new(source.End.X+delta.X,source.End.Y+delta.Y)),Curve=source.Curve?.Translate(delta)};
        });
        session.ApplyEdit(Project with {ConstructionLines=Project.ConstructionLines.AddRange(added)});
    }
}
