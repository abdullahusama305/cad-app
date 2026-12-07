using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

/// <summary>A copied value snapshot, not a live ID list. Dependencies are copied explicitly.</summary>
public sealed record SelectionClipboardPacket(int Version,string Plan,ImmutableArray<Guid> RequestedIds,ProjectSnapshot Snapshot)
{
    public ImmutableArray<Guid> DrawingIds=>DrawingSelection.Find(Snapshot,new(){IncludeHidden=true}).Select(i=>i.Id).Distinct().ToImmutableArray();
    public string Summary=>$"{RequestedIds.Length} selected; {DrawingIds.Length} drawing items including required bearings, columns, grids and linked detail anchors. Snapshot values are fixed at Copy time. Deck label links become independent displayed values; copied deck zones regenerate only their own takeoff quantities.";
}
public static class SelectionClipboard
{
    public const string Format="JoistDetailer.DrawingSelection.v1";
    public const int MaximumCharacters=25000000;
    public static SelectionClipboardPacket Capture(ProjectSnapshot p,IEnumerable<Guid> selection,string plan)
    {
        p.Validate();ArgumentException.ThrowIfNullOrWhiteSpace(plan);
        var known=DrawingSelection.Find(p,new(){IncludeHidden=true}).Select(i=>i.Id).ToHashSet();var requested=selection.Distinct().ToImmutableArray();var ids=requested.ToHashSet();
        if(ids.Count==0 || !ids.IsSubsetOf(known))throw new ArgumentException("Select existing drawing items to copy.");
        void Add(Guid? id){if(id is {} v)ids.Add(v);}
        var count=-1;
        while(count!=ids.Count)
        {
            count=ids.Count;
            foreach(var s in p.Supports.Where(x=>ids.Contains(x.Id)))
            {
                ids.UnionWith(BeamContinuations.Related(p,s.Id));
                foreach(var (_,c) in BeamContinuations.Ends(s)){Add(c.DatumColumn?.ColumnId);Add(c.DatumGrid?.XAxisId);Add(c.DatumGrid?.YAxisId);}
                Add(s.StartColumn?.ColumnId);Add(s.EndColumn?.ColumnId);Add(s.Intersection?.FirstId);Add(s.Intersection?.SecondId);
                foreach(var g in new[]{s.StartGrid,s.EndGrid}){Add(g?.XAxisId);Add(g?.YAxisId);}
            }
            foreach(var j in p.Joists.Where(x=>ids.Contains(x.Id))){Add(j.Placement?.Start.SupportId);Add(j.Placement?.End.SupportId);}
            foreach(var a in p.Annotations.Where(x=>ids.Contains(x.Id)))
            {
                ids.UnionWith(a.Members.Concat(DetailMarkup.References(a.DetailAnchors)).Concat(a.DimensionLineReferences.Select(r=>r.ElementId)));
                Add(a.EdgeOfDeck?.ZoneEdge?.ZoneId);
            }
            // A copied zone carries its edge dimensions; copying an edge dimension includes its owner.
            foreach(var a in p.Annotations.Where(a=>a.EdgeOfDeck?.ZoneEdge is {} edge&&ids.Contains(edge.ZoneId)))ids.Add(a.Id);
            foreach(var d in p.GridDimensions.Where(x=>ids.Contains(x.Id))){Add(d.FirstAxisId);Add(d.SecondAxisId);}
        }
        if(ids.Count>10000)throw new ArgumentException("Copy at most 10,000 drawing items including dependencies.");
        if(p.Supports.Any(x=>ids.Contains(x.Id)&&x.PlanId!=plan) || p.Joists.Any(x=>ids.Contains(x.Id)&&x.PlanId!=plan) || p.Annotations.Any(x=>ids.Contains(x.Id)&&x.Plan!=plan) || p.ConstructionLines.Any(x=>ids.Contains(x.Id)&&x.PlanId!=plan))throw new ArgumentException("Copy one plan at a time.");
        var systems=p.ReferenceSystems.Select(s=>s with {Axes=s.Axes.Where(x=>ids.Contains(x.Id)).ToImmutableArray()}).Where(s=>!s.Axes.IsEmpty).ToImmutableArray();
        // Project libraries retain recorded provenance for validation. Issues, unrelated drawing data
        // and contact/title information are deliberately not placed on the operating-system clipboard.
        var snapshot=p with {Issues=[],Information=new(),AutomaticMarking=null,HiddenDrawingLayers=[],DeckSchedule=DeckZoneWorkflows.CaptureSchedule(p,ids),
            Plans=p.Plans.Select(x=>x with {ReferenceSystemId=systems.Any(s=>s.Id==x.ReferenceSystemId)?x.ReferenceSystemId:null}).ToImmutableArray(),
            Supports=p.Supports.Where(x=>ids.Contains(x.Id)).ToImmutableArray(),Joists=p.Joists.Where(x=>ids.Contains(x.Id)).ToImmutableArray(),
            Annotations=p.Annotations.Where(x=>ids.Contains(x.Id)).Select(a=>a.DeckLabel is {} deck?a with {DeckLabel=DeckLabels.Resolve(p,deck) with {BundleId=null}}:a).ToImmutableArray(),ConstructionLines=p.ConstructionLines.Where(x=>ids.Contains(x.Id)).ToImmutableArray(),
            GridDimensions=p.GridDimensions.Where(x=>ids.Contains(x.Id)).ToImmutableArray(),ReferenceSystems=systems};
        snapshot=DrawingVisibility.Prune(snapshot);snapshot.Validate();return new(1,plan,requested,snapshot);
    }
    public static string Encode(SelectionClipboardPacket packet)
    {Validate(packet);var json=JsonSerializer.Serialize(packet);if(json.Length>MaximumCharacters)throw new ArgumentException("The drawing clipboard exceeds its 25 MB text limit. Copy a smaller selection.");return json;}
    public static SelectionClipboardPacket Decode(string json)
    {
        if(json.Length>MaximumCharacters)throw new ArgumentException("The drawing clipboard is too large.");
        var packet=JsonSerializer.Deserialize<SelectionClipboardPacket>(json)??throw new ArgumentException("Empty drawing selection clipboard.");Validate(packet);return packet;
    }
    public static void Validate(SelectionClipboardPacket packet)
    {
        if(packet.Version!=1 || packet.Snapshot is null || packet.RequestedIds.IsDefaultOrEmpty || packet.RequestedIds.Distinct().Count()!=packet.RequestedIds.Length || string.IsNullOrWhiteSpace(packet.Plan))throw new ArgumentException("Unsupported drawing selection clipboard.");
        packet.Snapshot.Validate();var ids=packet.DrawingIds;
        if(ids.Length>10000 || packet.RequestedIds.Except(ids).Any())throw new ArgumentException("The drawing selection clipboard has missing or excessive items.");
        if(packet.Snapshot.Supports.Any(x=>x.PlanId!=packet.Plan) || packet.Snapshot.Joists.Any(x=>x.PlanId!=packet.Plan) || packet.Snapshot.Annotations.Any(x=>x.Plan!=packet.Plan) || packet.Snapshot.ConstructionLines.Any(x=>x.PlanId!=packet.Plan))throw new ArgumentException("A clipboard selection must belong to one plan.");
    }
}

public sealed record ClipboardCutPreview(SelectionClipboardPacket Packet,DetailingPreview Deletion);
public sealed partial class ProjectWorkspace
{
    public ClipboardCutPreview PreviewClipboardCut(IEnumerable<Guid> selection,string plan)
    {
        var requested=selection.Distinct().ToImmutableArray();var ids=requested;SelectionClipboardPacket packet;DetailingPreview deletion;
        while(true)
        {
            packet=SelectionClipboard.Capture(Project,ids,plan);deletion=PreviewDeleteDrawingSelection(packet.DrawingIds,true);
            var retained=DrawingSelection.Find(deletion.Result,new(){IncludeHidden=true}).Select(x=>x.Id).ToHashSet();
            var removed=DrawingSelection.Find(Project,new(){IncludeHidden=true}).Select(x=>x.Id).Where(id=>!retained.Contains(id)).Distinct().ToImmutableArray();
            if(removed.ToHashSet().SetEquals(packet.DrawingIds))break;ids=removed;
        }
        packet=packet with {RequestedIds=requested};
        return new(packet,deletion with {Description=$"Cut {packet.DrawingIds.Length} items ({requested.Length} selected, {packet.DrawingIds.Length-requested.Length} required/dependent). This removes the complete dependency group so the clipboard can restore it independently. "+deletion.Description});
    }
    public DetailingPreview PreviewClipboardPaste(SelectionClipboardPacket packet,string plan,PlanPoint delta)
    {
        SelectionClipboard.Validate(packet);ArgumentException.ThrowIfNullOrWhiteSpace(plan);
        if(plan!=plan.Trim() || plan.Length>200 || plan.Any(char.IsControl) || plan=="All plans")throw new ArgumentException("Choose a valid destination plan.");
        var source=packet.Snapshot;var map=packet.DrawingIds.Concat(source.ReferenceSystems.Select(x=>x.Id)).ToDictionary(id=>id,_=>Guid.NewGuid());
        PlanPoint Shift(PlanPoint point)=>new(point.X+delta.X,point.Y+delta.Y);
        GridAttachment? Grid(GridAttachment? a)=>a is null?null:a with {ReferenceSystemId=map[a.ReferenceSystemId],XAxisId=map[a.XAxisId],YAxisId=map[a.YAxisId]};
        ColumnLink? Column(ColumnLink? a)=>a is null?null:a with {ColumnId=map[a.ColumnId]};
        var names=Supports.Where(x=>x.PlanId==plan).Select(x=>x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var marks=Project.Joists.Select(x=>x.PieceMark).Concat(Project.Issues.SelectMany(x=>x.Pieces).Select(x=>x.Mark)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var referenceNames=Project.ReferenceSystems.Select(x=>x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string ReferenceName(string name){var value="Paste - "+name;var n=1;while(!referenceNames.Add(value))value="Paste - "+name+" "+n++;return value;}
        var nextSystems=source.ReferenceSystems.Select(s=>s with {Id=map[s.Id],Name=ReferenceName(s.Name),OriginX=s.OriginX+delta.X,OriginY=s.OriginY+delta.Y,
            Axes=s.Axes.Select(a=>a with {Id=map[a.Id],Transform=a.Transform with {Translation=Shift(a.Transform.Translation)}}).ToImmutableArray()}).ToImmutableArray();
        var nextSupports=source.Supports.Select(s=>s with {Id=map[s.Id],PlanId=plan,Name=NextName(names,s.Kind switch{SupportKind.Column=>"C",SupportKind.ConcreteWall=>"W",SupportKind.JoistGirder=>"G",_=>"B"}),Start=Shift(s.Start),End=Shift(s.End),Curve=s.Curve?.Translate(delta),
            StartContinuation=BeamContinuations.Remap(s.StartContinuation,map,Shift,Column,Grid),EndContinuation=BeamContinuations.Remap(s.EndContinuation,map,Shift,Column,Grid),
            GirderMark=null,GirderDetail=s.GirderDetail is {} gd?gd with {LeftSection=gd.LeftSection is {} ls?ls with {Follow=false}:null,RightSection=gd.RightSection is {} rs?rs with {Follow=false}:null}:null,
            Intersection=s.Intersection is {} i?new(map[i.FirstId],map[i.SecondId]){IntersectionIndex=i.IntersectionIndex}:null,StartGrid=Grid(s.StartGrid),EndGrid=Grid(s.EndGrid),StartColumn=Column(s.StartColumn),EndColumn=Column(s.EndColumn),
            WallDetail=s.WallDetail?.DetachLevels(source),ColumnDetail=s.ColumnDetail?.DetachLevels(source),BeamDetail=s.BeamDetail is {} b?b with {LeftLevel=BeamWorkflows.Elevation(source,s,true),RightLevel=BeamWorkflows.Elevation(source,s,false),LeftLevelReference=null,RightLevelReference=null}:null}).ToImmutableArray();
        var nextJoists=source.Joists.Select(j=>j with {Id=map[j.Id],PlanId=plan,PieceMark=NextName(marks,"P"),IsTemporaryMark=true,AutomaticMark=null,NonStandardAcceptance=null,ReferenceSelection=null,FollowLeftTemplate=false,FollowRightTemplate=false,
            Placement=j.Placement is {} a?new(a.Start with {SupportId=map[a.Start.SupportId]},a.End with {SupportId=map[a.End.SupportId]}):null}).ToImmutableArray();
        var runs=source.Annotations.Where(a=>a.BridgingReference is not null).Select(a=>a.BridgingReference!.RunId).Distinct().ToDictionary(id=>id,_=>Guid.NewGuid());
        var nextAnnotations=source.Annotations.Select(a=>DetailMarkup.Remap(DimensionPreferences.PreserveCopy(Project,a),map) with {Id=map[a.Id],Plan=plan,Start=a.DraftArc?.Translate(delta).Start??Shift(a.Start),End=a.DraftArc?.Translate(delta).End??Shift(a.End),DraftArc=a.DraftArc?.Translate(delta),
            DeckLabel=a.DeckLabel is {} deck?DeckLabels.Resolve(source,deck) with {BundleId=null}:null,
            DeckZone=a.DeckZone is {} zone?DeckZones.Translate(zone with {BoundarySources=zone.BoundarySources.Select(r=>r with {ElementId=map.GetValueOrDefault(r.ElementId,r.ElementId)}).ToImmutableArray()},delta):null,
            DraftIntermediatePoints=a.DraftIntermediatePoints.Select(Shift).ToImmutableArray(),
            LeaderPoints=a.LeaderPoints.Select(Shift).ToImmutableArray(),CloudVertices=a.CloudVertices.Select(Shift).ToImmutableArray(),
            LinearDimensionFreeStart=a.LinearDimensionFreeStart is {} free?Shift(free):null,
            DetailAnchors=a.DetailAnchors.Select(t=>t with {MemberId=t.MemberId is {} id?map[id]:null,Position=t.MemberId is null?Shift(t.Position):t.Position}).ToImmutableArray(),
            BridgingReference=a.BridgingReference is {} r?r with {RunId=runs[r.RunId]}:null}).ToImmutableArray();
        var (notes,templates)=ClipboardLibraries(source);
        var result=Project with {SchemaVersion=Math.Max(Project.SchemaVersion,source.SchemaVersion),NoteLibrary=notes,EndDetailLibrary=templates,
            Supports=Supports.AddRange(nextSupports),Joists=Project.Joists.AddRange(nextJoists),Annotations=Project.Annotations.AddRange(nextAnnotations),ReferenceSystems=Project.ReferenceSystems.AddRange(nextSystems),
            ConstructionLines=Project.ConstructionLines.AddRange(source.ConstructionLines.Select(x=>x with {Id=map[x.Id],PlanId=plan,Start=x.Curve?.Translate(delta).Start??Shift(x.Start),End=x.Curve?.Translate(delta).End??Shift(x.End),Curve=x.Curve?.Translate(delta)})),
            GridDimensions=Project.GridDimensions.AddRange(source.GridDimensions.Select(d=>DimensionPreferences.PreserveCopy(Project,d) with {Id=map[d.Id],ReferenceSystemId=map[d.ReferenceSystemId],FirstAxisId=map[d.FirstAxisId],SecondAxisId=map[d.SecondAxisId]}))};
        // A target plan owns its existing reference picker. New plans use the first copied system.
        if(!DrawingPlans.Names(result).Contains(plan) || !result.Plans.Any(x=>x.Name==plan))result=result with {Plans=result.Plans.Add(new(Guid.NewGuid(),plan,plan,"",""){ReferenceSystemId=nextSystems.FirstOrDefault()?.Id})};
        result=result with {AxisLevelDisplays=result.AxisLevelDisplays.AddRange(AxisLevelDisplays.Remap(source,map,packet.Plan,plan)),ElementVisibility=result.ElementVisibility.AddRange(DrawingVisibility.Remap(source,result,map,packet.Plan,plan))};
        result=DeckZoneWorkflows.Regenerate(Project,result,nextAnnotations.Where(a=>a.Kind==AnnotationKind.DeckZone).Select(a=>a.Id));result=NormalizeGeometry(result);CheckAssemblyCollisions(result,map.Values.ToHashSet());result.Validate();
        return new(Project,result,$"Paste {packet.DrawingIds.Length} drawing items into {plan}; X {delta.X.ToArchitecturalExact()}, Y {delta.Y.ToArchitecturalExact()}. {source.Supports.Length} supports, {source.Joists.Length} joists, {source.Annotations.Length} annotations, {source.ReferenceSystems.Sum(x=>x.Axes.Length)} axes and {source.GridDimensions.Length} grid dimensions. IDs, system names and member marks are new. Links within this copy stay connected; external level references become recorded absolute elevations, template assignments stay fixed, and copied engineering acknowledgements/selection stamps are cleared. Target settings, catalog and issued history remain. Deck labels become independent snapshots of their displayed values; copied deck zones regenerate their own takeoff rows without importing manual schedule quantities. Other linked schedules recalculate from the destination plan. One Undo removes the paste.",map.Values.ToImmutableArray());
    }
    private (ImmutableArray<NoteDefinition>,ImmutableArray<EndDetailTemplate>) ClipboardLibraries(ProjectSnapshot source)
    {
        var notes=Project.NoteLibrary;var templates=Project.EndDetailLibrary;
        var assignments=source.Joists.SelectMany(j=>j.Definition.Notes).Concat(source.Supports.Where(s=>s.GirderDetail is not null).SelectMany(s=>s.GirderDetail!.Notes)).ToArray();
        var references=source.Joists.SelectMany(j=>new[]{j.Definition.LeftTemplate,j.Definition.RightTemplate}).Concat(source.Supports.SelectMany(s=>new[]{s.GirderDetail?.LeftSection?.Reference,s.GirderDetail?.RightSection?.Reference})).OfType<EndDetailTemplateReference>().ToArray();
        foreach(var n in source.NoteLibrary.Where(n=>assignments.Any(a=>a.Code.Equals(n.Code,StringComparison.OrdinalIgnoreCase)&&a.ContentRevision==n.Revision)))
        {
            var old=notes.FirstOrDefault(x=>x.Code.Equals(n.Code,StringComparison.OrdinalIgnoreCase)&&x.Revision==n.Revision);
            if(old is not null){if(old.Description!=n.Description || old.Type!=n.Type)throw new ArgumentException($"Note {n.Code} / {n.Revision} conflicts with the destination library. Reconcile the library before pasting.");continue;}
            notes=notes.Add(n with {Id=Guid.NewGuid(),IsCurrent=n.IsCurrent&&!notes.Any(x=>x.IsCurrent&&x.Code.Equals(n.Code,StringComparison.OrdinalIgnoreCase))});
        }
        foreach(var t in source.EndDetailLibrary.Where(t=>references.Any(a=>a.Name.Equals(t.Name,StringComparison.OrdinalIgnoreCase)&&a.Revision==t.Revision)))
        {
            var old=templates.FirstOrDefault(x=>x.Name.Equals(t.Name,StringComparison.OrdinalIgnoreCase)&&x.Revision==t.Revision);
            if(old is not null)
            {
                if(JsonSerializer.Serialize(old with {Id=Guid.Empty,IsCurrent=false,Name=t.Name})!=JsonSerializer.Serialize(t with {Id=Guid.Empty,IsCurrent=false}))throw new ArgumentException($"Section {t.Name} / {t.Revision} conflicts with the destination library. Reconcile the library before pasting.");continue;
            }
            templates=templates.Add(t with {Id=Guid.NewGuid(),IsCurrent=t.IsCurrent&&!templates.Any(x=>x.IsCurrent&&x.Name.Equals(t.Name,StringComparison.OrdinalIgnoreCase))});
        }
        return(notes,templates);
    }
}
