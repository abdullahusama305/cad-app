using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void AttachSupport(Guid id,bool start,GridAttachment? anchor)
    {
        var support = Project.Supports.Single(s => s.Id == id);
        if (!start && support.Kind == SupportKind.Column) throw new ArgumentException("Use the start point for a column attachment.");
        if(support.Kind==SupportKind.Column)
        {
            if(anchor is null) throw new ArgumentException("Columns need a reference intersection. Reposition the column at another intersection instead of detaching it.");
            if(anchor.Offset!=default) throw new ArgumentException("Column grid attachments cannot have an offset. Select the actual grid intersection or create construction references.");
            var reference=new IntersectionReference(anchor.XAxisId,anchor.YAxisId);var point=reference.Resolve(Project,support.PlanId);
            session.ApplyEdit(Project with {Supports=Project.Supports.Replace(support,support with {Start=point,End=point,StartGrid=null,EndGrid=null,Intersection=reference})});return;
        }
        var replacement = start ? support with { StartGrid = anchor,StartColumn = null,Intersection=null } : support with { EndGrid = anchor,EndColumn = null };
        session.ApplyEdit(Project with { Supports = Project.Supports.Replace(support,replacement) });
    }
    public void AssignSteelShape(Guid supportId,SteelShape shape)
    {
        if (Project.Catalog is not { DemonstrationOnly: false } c || !c.Shapes.Contains(shape)) throw new ArgumentException("Select a shape from the installed reviewed catalog.");
        _ = ApprovedDesignations.CheckAssignment(shape.Designation,"STEEL",null);
        var support = Project.Supports.Single(s => s.Id == supportId);
        ReplaceSupport(support with { Section = shape.Designation,SectionWidth = shape.Width });
    }
    public void ImportCatalog(EngineeringCatalog catalog)
    { catalog.Validate(); session.ApplyEdit(Project with { Catalog = catalog }); }
    public void SetJoistLoads(IEnumerable<Guid> ids,JoistLoads loads)
    {
        loads.Validate(); var selected = ids.ToHashSet();
        if (selected.Count == 0 || selected.Except(Project.Joists.Select(j => j.Id)).Any()) throw new ArgumentException("Select existing joists.");
        session.ApplyEdit(Project with { Joists = Project.Joists.Select(j => selected.Contains(j.Id) ? j with { Definition = j.Definition with { Loads = loads } } : j).ToImmutableArray() });
    }
    public void SelectCandidate(Guid id,CatalogLoadRow row)
    {
        var joist = Project.Joists.Single(j => j.Id == id);
        if (Project.Catalog is not { } catalog || !EngineeringChecks.Candidates(joist.Definition,catalog,row.Series).Contains(row))
            throw new ArgumentException("This candidate does not pass the installed table at the member's current span and loads.");
        var replacement = joist with { Definition = joist.Definition with { Designation = row.Designation } };
        Replace(replacement with { ReferenceSelection = new(catalog.Id,catalog.Edition,row.SourcePage,DateTimeOffset.UtcNow,EngineeringChecks.Fingerprint(replacement,catalog)) });
    }
    public void AcceptNonStandard(Guid id,string reviewer,string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewer); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var joist = Project.Joists.Single(j => j.Id == id);
        var check = EngineeringChecks.Check(joist.Definition,Project.Catalog);
        if (check.Status is not (DesignationStatus.OutsideLimits or DesignationStatus.Unsupported))
            throw new InvalidOperationException("Acknowledgement is available only for an evaluated out-of-range or unsupported condition, not missing inputs/reference data or a pass.");
        Replace(joist with { NonStandardAcceptance = new(reviewer.Trim(),reason.Trim(),DateTimeOffset.UtcNow,EngineeringChecks.Fingerprint(joist,Project.Catalog)) });
    }
    public void ClearNonStandard(Guid id) { var j = Project.Joists.Single(j => j.Id == id); Replace(j with { NonStandardAcceptance = null }); }
    public void RecordIssue(string revision,string reviewer,string purpose) => session.RecordIssue(IssueHistory.Record(Project,revision,reviewer,purpose));
    public void AddAnnotation(DrawingAnnotation item) {if(item.Kind==AnnotationKind.DeckZone){ApplyDetailing(PreviewDeckZone(Project,item));return;}session.ApplyEdit(Project with { Annotations = Project.Annotations.Add(item) });}
    public void ReplaceAnnotation(DrawingAnnotation item)
    {
        if(item.Kind==AnnotationKind.DeckZone){ApplyDetailing(PreviewDeckZone(Project,item));return;}
        var old = Project.Annotations.Single(a => a.Id == item.Id);
        session.ApplyEdit(Project with { Annotations = Project.Annotations.Replace(old,item) });
    }
    public DrawingAnnotation CopyAnnotation(Guid id,PlanPoint delta)
    {
        var source = Project.Annotations.Single(a => a.Id == id);
        var copy = (source.IsLeaderPath?LeaderPaths.Translate(source,delta):source.Kind==AnnotationKind.RevisionCloud?RevisionCloudGeometry.Move(source,delta):source.IsDraftPrimitive?DraftPrimitives.Move(source,delta):source) with { Id = Guid.NewGuid(),Start = new(source.Start.X+delta.X,source.Start.Y+delta.Y),End = new(source.End.X+delta.X,source.End.Y+delta.Y),BridgingReference=source.BridgingReference is {} r?r with {RunId=Guid.NewGuid()}:null,LinearDimensionFreeStart=source.LinearDimensionFreeStart is {} free?new(free.X+delta.X,free.Y+delta.Y):null };
        copy=DimensionPreferences.PreserveCopy(Project,copy);
        copy=copy with {DetailAnchors=source.DetailAnchors.Select(t=>t.MemberId is null?t with {Position=new(t.Position.X+delta.X,t.Position.Y+delta.Y)}:t).ToImmutableArray()};
        if(source.DeckZone is {} zone)copy=copy with {DeckZone=DeckZones.Translate(zone,delta)};
        if(source.EdgeOfDeck is not null&&delta!=default)throw new ArgumentException("An Edge of Deck dimension follows its member or zone edge. Change its station in properties or copy its owner.");
        if(source.IsLinkedBridging)
        {
            if(delta==default) throw new ArgumentException("Enter a nonzero offset along the linked joists.");
            copy=copy with {BridgingStations=source.Members.Select((member,i)=>
            {
                var j=Project.Joists.Single(j=>j.Id==member); var p=PlacementOperations.Resolve(j.Placement!,Supports,j.PlanId);var unit=DimensionGeometry.Unit(p.Start,p.End);
                if(decimal.Abs(delta.X.Inches*unit.Y-delta.Y.Inches*unit.X)>.000001m) throw new ArgumentException("A linked bridging copy must move along its joists. Use an assembly copy to change its members.");
                return source.BridgingStations[i]+LinkedBridging.Station(default,unit,delta);
            }).ToImmutableArray()};
        }
        if(source.DeckZone is not null)
        {
            var map=new Dictionary<Guid,Guid>{{source.Id,copy.Id}};
            var linked=Project.Annotations.Where(a=>a.EdgeOfDeck?.ZoneEdge?.ZoneId==source.Id)
                .Select(a=>DetailMarkup.Remap(DimensionPreferences.PreserveCopy(Project,a),map) with {Id=Guid.NewGuid(),Start=new(a.Start.X+delta.X,a.Start.Y+delta.Y),End=new(a.End.X+delta.X,a.End.Y+delta.Y)}).ToImmutableArray();
            var preview=PreviewDeckZone(Project,copy);var result=preview.Result with {Annotations=preview.Result.Annotations.AddRange(linked)};result.Validate();
            ApplyDetailing(preview with {Result=result,NewIds=preview.NewIds.AddRange(linked.Select(a=>a.Id))});
        }
        else AddAnnotation(copy);
        return copy;
    }
    public void AlignGridEnds(Guid systemId,IEnumerable<Guid> ids,Guid referenceId,bool start,bool end)
    {
        if (!start && !end) throw new ArgumentException("Choose start and/or end to align.");
        var system = Project.ReferenceSystems.Single(s => s.Id == systemId); var selected = ids.ToHashSet();
        var reference = system.Axes.Single(a => a.Id == referenceId);
        if(reference.Curve is not null || system.Axes.Any(a=>selected.Contains(a.Id) && a.Curve is not null))throw new ArgumentException("Straight-axis end alignment does not apply to curved axes. Edit the arc angles instead.");
        if (selected.Count == 0 || selected.Except(system.Axes.Where(a => a.Family == reference.Family && a.Transform==reference.Transform).Select(a => a.Id)).Any())
            throw new ArgumentException("Select axes from the same system, family and rotation frame as the reference.");
        ReplaceReferenceSystem(system with { Axes = system.Axes.Select(a => selected.Contains(a.Id) ? a with { Start = start ? reference.Start : a.Start,End = end ? reference.End : a.End } : a).ToImmutableArray() });
    }
    public void AlignGridDimensions(IEnumerable<Guid> ids,Guid referenceId)
    {
        var reference = Project.GridDimensions.Single(d => d.Id == referenceId); var system = Project.ReferenceSystems.Single(s => s.Id == reference.ReferenceSystemId);
        var referenceAxis=system.Axes.Single(a=>a.Id==reference.FirstAxisId); var family = referenceAxis.Family; var selected = ids.ToHashSet();
        var compatible = Project.GridDimensions.Where(d => d.ReferenceSystemId == system.Id && system.Axes.Single(a => a.Id == d.FirstAxisId) is var axis && axis.Family == family && axis.Transform==referenceAxis.Transform).Select(d => d.Id).ToHashSet();
        if (selected.Count == 0 || !selected.IsSubsetOf(compatible)) throw new ArgumentException("Select parallel dimensions in the reference system.");
        session.ApplyEdit(Project with { GridDimensions = Project.GridDimensions.Select(d => selected.Contains(d.Id) ? d with { LineCoordinate = reference.LineCoordinate } : d).ToImmutableArray() });
    }
    public void RemoveAnnotation(Guid id) => session.ApplyEdit(DeckZoneWorkflows.PruneDeletedZones(Project,Project with { Annotations = Project.Annotations.Remove(Project.Annotations.Single(a => a.Id == id)) }));
    public void OffsetJoistLabels(IEnumerable<Guid> ids,PlanPoint offset)
    {
        var selected = ids.ToHashSet(); if (selected.Count == 0 || selected.Except(Project.Joists.Select(j => j.Id)).Any()) throw new ArgumentException("Select existing joists first.");
        session.ApplyEdit(Project with { Joists = Project.Joists.Select(j => selected.Contains(j.Id) ? j with { LabelOffset = offset } : j).ToImmutableArray() });
    }
}
