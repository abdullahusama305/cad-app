using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void SetPlan(DrawingPlan plan)
    {
        var old=Project.Plans.FirstOrDefault(p=>p.Id==plan.Id);
        if(old is not null && old.Name!=plan.Name) throw new ArgumentException("Use Rename to change a plan's name and its contents together.");
        if(DrawingPlans.Names(Project).Any(n=>n!=plan.Name && string.Equals(n,plan.Name,StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("A plan with that name already exists.");
        session.ApplyEdit(Project with {Plans=old is null?Project.Plans.Add(plan):Project.Plans.Replace(old,plan)});
    }
    public DetailingPreview PreviewRenamePlan(string source,string destination)
    {
        ValidatePlanDestination(source,destination);
        var result=Project with {
            AxisLevelDisplays=Project.AxisLevelDisplays.Select(v=>v.Plan==source?v with {Plan=destination}:v).ToImmutableArray(),
            ElementVisibility=Project.ElementVisibility.Select(v=>v with {HiddenPlans=v.HiddenPlans.Select(n=>n==source?destination:n).ToImmutableArray()}).ToImmutableArray(),
            ConstructionLines=Project.ConstructionLines.Select(l=>l.PlanId==source?l with {PlanId=destination}:l).ToImmutableArray(),
            Plans=Project.Plans.Select(p=>p.Name==source?p with {Name=destination}:p).ToImmutableArray(),
            Joists=Project.Joists.Select(j=>j.PlanId==source?j with {PlanId=destination}:j).ToImmutableArray(),
            Supports=Supports.Select(s=>s.PlanId==source?s with {PlanId=destination}:s).ToImmutableArray(),
            Annotations=Project.Annotations.Select(a=>a.Plan==source?a with {Plan=destination}:a).ToImmutableArray() };
        result.Validate();
        return new(Project,result,$"Rename {source} → {destination}. All member, support and annotation plan references change together. Coordinates, marks and issued snapshots stay fixed.",[]);
    }
    private void ValidatePlanDestination(string source,string destination)
    {
        if(!DrawingPlans.Names(Project).Contains(source)) throw new ArgumentException("Choose an existing source plan.");
        if(string.Equals(destination,"All plans",StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(destination) || destination!=destination.Trim() || destination.Length>200 || destination.Any(char.IsControl)) throw new ArgumentException("Enter a new plan name of 1–200 characters without surrounding whitespace or control characters.");
        if(DrawingPlans.Names(Project).Any(n=>string.Equals(n,destination,StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("The destination plan already exists. Enter a different name.");
    }
    public DetailingPreview PreviewCopyPlan(string source,string destination)
    {
        ValidatePlanDestination(source,destination);
        var supports=Supports.Where(s=>s.PlanId==source).ToArray(); var joists=Project.Joists.Where(j=>j.PlanId==source).ToArray();
        var construction=Project.ConstructionLines.Where(l=>l.PlanId==source).ToArray();
        var annotations=Project.Annotations.Where(a=>a.Plan==source).ToArray(); var plan=DrawingPlans.Find(Project,source);
        var bridgingRuns=annotations.Where(a=>a.BridgingReference is not null).Select(a=>a.BridgingReference!.RunId).Distinct().ToDictionary(id=>id,_=>Guid.NewGuid());
        var systems=supports.SelectMany(s=>new[] {s.StartGrid?.ReferenceSystemId,s.EndGrid?.ReferenceSystemId,s.StartContinuation?.DatumGrid?.ReferenceSystemId,s.EndContinuation?.DatumGrid?.ReferenceSystemId})
            .Concat(Project.ReferenceSystems.Where(r=>r.Axes.Any(a=>supports.Any(s=>s.Intersection is {} i && (i.FirstId==a.Id || i.SecondId==a.Id)))).Select(r=>(Guid?)r.Id)).Append(plan?.ReferenceSystemId).Where(id=>id is not null).Select(id=>id!.Value).Distinct().ToArray();
        var references=Project.ReferenceSystems.Where(s=>systems.Contains(s.Id)).ToArray();
        var dimensions=Project.GridDimensions.Where(d=>systems.Contains(d.ReferenceSystemId)).ToArray();
        var map=construction.Select(l=>l.Id).Concat(supports.Select(s=>s.Id)).Concat(joists.Select(j=>j.Id)).Concat(annotations.Select(a=>a.Id)).Concat(references.Select(s=>s.Id))
            .Concat(references.SelectMany(s=>s.Axes.Select(a=>a.Id))).Concat(dimensions.Select(d=>d.Id)).Distinct().ToDictionary(id=>id,_=>Guid.NewGuid());
        GridAttachment? Link(GridAttachment? g)=>g is null?null:g with {ReferenceSystemId=map[g.ReferenceSystemId],XAxisId=map[g.XAxisId],YAxisId=map[g.YAxisId]};
        var names=Project.Joists.Select(j=>j.PieceMark).Concat(Project.Issues.SelectMany(i=>i.Pieces).Select(p=>p.Mark)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var refNames=Project.ReferenceSystems.Select(s=>s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string ReferenceName(string original) { var value=destination+" - "+original; var suffix=1; while(!refNames.Add(value)) value=destination+" - "+original+" "+suffix++; return value; }
        var nextPlan=plan is null?new DrawingPlan(Guid.NewGuid(),destination,destination,"",""):
            plan with {Id=Guid.NewGuid(),Name=destination,Title=destination,SheetNumber="",Revision="",ReferenceSystemId=plan.ReferenceSystemId is {} id?map[id]:null};
        var result=Project with {
            TieJoistPreferences=Project.TieJoistPreferences is {} tp && plan is not null && tp.PlanIds.Contains(plan.Id)?tp with {PlanIds=tp.PlanIds.Add(nextPlan.Id)}:Project.TieJoistPreferences,
            Plans=Project.Plans.Add(nextPlan),
            ConstructionLines=Project.ConstructionLines.AddRange(construction.Select(l=>l with {Id=map[l.Id],PlanId=destination})),
            Supports=Supports.AddRange(supports.Select(s=>s with {Id=map[s.Id],PlanId=destination,BeamDetail=BeamWorkflows.RemapLevel(s.BeamDetail,plan?.Id,nextPlan.Id),WallDetail=s.WallDetail?.RemapLevel(plan?.Id,nextPlan.Id),ColumnDetail=s.ColumnDetail?.RemapLevel(plan?.Id,nextPlan.Id),GirderMark=null,Intersection=s.Intersection is {} ir?new(map[ir.FirstId],map[ir.SecondId]){IntersectionIndex=ir.IntersectionIndex}:null,StartGrid=Link(s.StartGrid),EndGrid=Link(s.EndGrid),
                StartContinuation=BeamContinuations.Remap(s.StartContinuation,map,q=>q,c=>c is null?null:c with {ColumnId=map[c.ColumnId]},Link),EndContinuation=BeamContinuations.Remap(s.EndContinuation,map,q=>q,c=>c is null?null:c with {ColumnId=map[c.ColumnId]},Link),
                StartColumn=s.StartColumn is {} sc?sc with {ColumnId=map[sc.ColumnId]}:null,EndColumn=s.EndColumn is {} ec?ec with {ColumnId=map[ec.ColumnId]}:null})),
            Joists=Project.Joists.AddRange(joists.Select(j=>j with {Id=map[j.Id],PlanId=destination,PieceMark=NextName(names,"P"),IsTemporaryMark=true,AutomaticMark=null,NonStandardAcceptance=null,
                Placement=j.Placement is {} p?new(p.Start with {SupportId=map[p.Start.SupportId]},p.End with {SupportId=map[p.End.SupportId]}):null})),
            Annotations=Project.Annotations.AddRange(annotations.Select(a=>DetailMarkup.Remap(DimensionPreferences.PreserveCopy(Project,a),map) with {Id=map[a.Id],Plan=destination,BridgingReference=a.BridgingReference is {} r?r with {RunId=bridgingRuns[r.RunId]}:null})),
            ReferenceSystems=Project.ReferenceSystems.AddRange(references.Select(s=>s with {Id=map[s.Id],Name=ReferenceName(s.Name),Axes=s.Axes.Select(a=>a with {Id=map[a.Id]}).ToImmutableArray()})),
            GridDimensions=Project.GridDimensions.AddRange(dimensions.Select(d=>DimensionPreferences.PreserveCopy(Project,d) with {Id=map[d.Id],ReferenceSystemId=map[d.ReferenceSystemId],FirstAxisId=map[d.FirstAxisId],SecondAxisId=map[d.SecondAxisId]})) };
        result=result with {AxisLevelDisplays=result.AxisLevelDisplays.AddRange(AxisLevelDisplays.Remap(Project,map,source,destination)),ElementVisibility=result.ElementVisibility.AddRange(DrawingVisibility.Remap(Project,result,map,source,destination))};
        result=DeckZoneWorkflows.Regenerate(Project,result,annotations.Where(a=>a.Kind==AnnotationKind.DeckZone).Select(a=>map[a.Id]));
        result=DeckZoneWorkflows.RemapCopiedLabels(Project,result,map);
        result.Validate();
        return new(Project,result,$"Copy {source} → {destination}: {supports.Length} supports, {joists.Length} joists, {annotations.Length} annotations and {references.Length} independent grid systems. Links are remapped. Libraries stay shared; new joists use temporary marks. Sheet number/revision reset.",map.Values.Append(nextPlan.Id).ToImmutableArray());
    }
    public DetailingPreview PreviewDeleteMembers(IEnumerable<Guid> selection,bool includeDependents)
    {
        var selected=selection.ToHashSet(); var known=Supports.Select(s=>s.Id).Concat(Project.Joists.Select(j=>j.Id)).ToHashSet();
        if(selected.Count==0 || !selected.IsSubsetOf(known)) throw new ArgumentException("Select existing supports or joists.");
        var removed=selected.ToHashSet();
        foreach(var s in Supports.Where(s=>s.StartColumn is {} a && removed.Contains(a.ColumnId) || s.EndColumn is {} b && removed.Contains(b.ColumnId))) removed.Add(s.Id);
        var prior=-1;while(prior!=removed.Count){prior=removed.Count;foreach(var id in removed.ToArray())removed.UnionWith(BeamContinuations.Related(Project,id));foreach(var s in Supports.Where(s=>BeamContinuations.Ends(s).Any(e=>e.Connection.DatumColumn is {} c && removed.Contains(c.ColumnId))))removed.Add(s.Id);}
        foreach(var j in Project.Joists.Where(j=>j.Placement is {} p && (removed.Contains(p.Start.SupportId)||removed.Contains(p.End.SupportId)))) removed.Add(j.Id);
        var annotations=Project.Annotations.Where(a=>a.Members.Any(removed.Contains)).ToArray();
        if(!includeDependents && (removed.Count!=selected.Count || annotations.Length>0)) throw new ArgumentException($"Selection has {removed.Count-selected.Count} dependent members and {annotations.Length} linked annotations. Include dependents to review their removal, or detach them first.");
        var result=Project with {Supports=Supports.Where(s=>!removed.Contains(s.Id)).ToImmutableArray(),Joists=Project.Joists.Where(j=>!removed.Contains(j.Id)).ToImmutableArray(),Annotations=Project.Annotations.Except(annotations).ToImmutableArray()}; result=DrawingVisibility.Prune(result);result.Validate();
        return new(Project,result,$"Delete {Project.Joists.Length-result.Joists.Length} joists, {Supports.Length-result.Supports.Length} supports and {annotations.Length} linked annotations. Issue archives and reserved marks remain. One Undo restores the drawing.",[]);
    }
    public DetailingPreview PreviewDeletePlan(string name)
    {
        if(!DrawingPlans.Names(Project).Contains(name)) throw new ArgumentException("Choose an existing plan.");
        var result=Project with {TieJoistPreferences=Project.TieJoistPreferences is {} tp?tp with {PlanIds=tp.PlanIds.Where(id=>!Project.Plans.Any(x=>x.Id==id && x.Name==name)).ToImmutableArray()}:null,ConstructionLines=Project.ConstructionLines.Where(l=>l.PlanId!=name).ToImmutableArray(),Plans=Project.Plans.Where(p=>p.Name!=name).ToImmutableArray(),Supports=Supports.Where(s=>s.PlanId!=name).ToImmutableArray(),
            Joists=Project.Joists.Where(j=>j.PlanId!=name).ToImmutableArray(),Annotations=Project.Annotations.Where(a=>a.Plan!=name).ToImmutableArray()}; result=DeckZoneWorkflows.PruneDeletedZones(Project,result);result=DrawingVisibility.Prune(result);result.Validate();
        return new(Project,result,$"Delete plan {name}: {Project.Joists.Length-result.Joists.Length} joists, {Supports.Length-result.Supports.Length} supports, {Project.Annotations.Length-result.Annotations.Length} annotations. Reference systems and issued archives remain. One Undo restores all removed objects.",[]);
    }
}
