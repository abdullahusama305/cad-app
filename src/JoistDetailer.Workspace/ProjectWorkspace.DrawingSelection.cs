using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewDeleteDrawingSelection(IEnumerable<Guid> selection,bool includeDependents)
    {
        var known=DrawingSelection.Find(Project,new(){IncludeHidden=true}).Select(x=>x.Id).ToHashSet();var ids=selection.ToHashSet();
        if(ids.Count==0 || !ids.IsSubsetOf(known))throw new ArgumentException("Select existing drawing items before deleting.");
        var requested=ids.Count;var count=-1;
        while(count!=ids.Count)
        {
            count=ids.Count;
            bool Grid(GridAttachment? a)=>a is not null && (ids.Contains(a.XAxisId)||ids.Contains(a.YAxisId));
            foreach(var s in Supports.Where(s=>Grid(s.StartGrid)||Grid(s.EndGrid)||s.Intersection is {} i && (ids.Contains(i.FirstId)||ids.Contains(i.SecondId))||s.StartColumn is {} l && ids.Contains(l.ColumnId)||s.EndColumn is {} r && ids.Contains(r.ColumnId)))ids.Add(s.Id);
            foreach(var id in ids.ToArray())ids.UnionWith(BeamContinuations.Related(Project,id));
            foreach(var s in Supports.Where(s=>BeamContinuations.Ends(s).Any(e=>Grid(e.Connection.DatumGrid) || e.Connection.DatumColumn is {} c && ids.Contains(c.ColumnId))))ids.Add(s.Id);
            foreach(var j in Project.Joists.Where(j=>j.Placement is {} p && (ids.Contains(p.Start.SupportId)||ids.Contains(p.End.SupportId))))ids.Add(j.Id);
            foreach(var a in Project.Annotations.Where(a=>a.Members.Any(ids.Contains)||a.DimensionLineReferences.Any(r=>ids.Contains(r.ElementId))||DetailMarkup.References(a.DetailAnchors).Any(ids.Contains)||a.EdgeOfDeck?.ZoneEdge is {} edge&&ids.Contains(edge.ZoneId)))ids.Add(a.Id);
            foreach(var d in Project.GridDimensions.Where(d=>ids.Contains(d.FirstAxisId)||ids.Contains(d.SecondAxisId)))ids.Add(d.Id);
        }
        if(!includeDependents && ids.Count!=requested)throw new ArgumentException($"The selection has {ids.Count-requested} dependent drawing items. Include them in the preview or detach them first. Nothing changed.");
        var result=Project with {Joists=Project.Joists.Where(x=>!ids.Contains(x.Id)).ToImmutableArray(),Supports=Supports.Where(x=>!ids.Contains(x.Id)).ToImmutableArray(),Annotations=Project.Annotations.Where(x=>!ids.Contains(x.Id)).ToImmutableArray(),ConstructionLines=Project.ConstructionLines.Where(x=>!ids.Contains(x.Id)).ToImmutableArray(),GridDimensions=Project.GridDimensions.Where(x=>!ids.Contains(x.Id)).ToImmutableArray(),ReferenceSystems=Project.ReferenceSystems.Select(x=>x with {Axes=x.Axes.Where(a=>!ids.Contains(a.Id)).ToImmutableArray()}).ToImmutableArray()};
        result=DeckZoneWorkflows.PruneDeletedZones(Project,result);result=DrawingVisibility.Prune(result);result.Validate();
        return new(Project,result,$"Delete {ids.Count} drawing items ({requested} selected; {ids.Count-requested} dependent). Includes {Project.Joists.Length-result.Joists.Length} joists, {Supports.Length-result.Supports.Length} supports, {Project.Annotations.Length-result.Annotations.Length} annotations and {Project.GridDimensions.Length-result.GridDimensions.Length} grid dimensions. Project libraries, plans and issued archives remain. One Undo restores the full operation.",[]);
    }
}
