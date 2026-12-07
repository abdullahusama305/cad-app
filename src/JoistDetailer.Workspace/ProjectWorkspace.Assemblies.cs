using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewAssemblyTransform(IEnumerable<Guid> selection,OrthogonalTransform transform,bool copy,bool includeConnected,bool detachGrids)
    {
        _=transform.Vector(default);
        var selected=selection.ToHashSet(); var known=Supports.Select(s=>s.Id).Concat(Project.Joists.Select(j=>j.Id)).ToHashSet();
        if(selected.Count==0 || !selected.IsSubsetOf(known)) throw new ArgumentException("Select existing supports or joists.");
        var expanded=selected.ToHashSet();
        var groups=Supports.Select(s=>new[] {s.Id,s.StartColumn?.ColumnId,s.EndColumn?.ColumnId,s.StartContinuation?.TargetBeamId,s.EndContinuation?.TargetBeamId,s.StartContinuation?.DatumColumn?.ColumnId,s.EndContinuation?.DatumColumn?.ColumnId}.Where(id=>id is not null).Select(id=>id!.Value).ToArray())
            .Concat(Project.Joists.Where(j=>j.Placement is not null).Select(j=>new[] {j.Id,j.Placement!.Start.SupportId,j.Placement.End.SupportId}))
            .Concat(Project.Annotations.Where(a=>a.Members.Length>0).Select(a=>a.Members.ToArray())).ToArray();
        int before;
        do {before=expanded.Count; foreach(var group in groups) if(group.Any(expanded.Contains)) expanded.UnionWith(group);} while(before!=expanded.Count);
        if(!includeConnected && !expanded.SetEquals(selected)) throw new ArgumentException($"The selection has {expanded.Count-selected.Count} connected members. Include connected members or select the complete assembly.");
        if(expanded.Count>10000) throw new ArgumentException("Limit each assembly operation to 10,000 members.");
        var supports=Supports.Where(s=>expanded.Contains(s.Id)).ToArray(); var joists=Project.Joists.Where(j=>expanded.Contains(j.Id)).ToArray();
        if(supports.Select(s=>s.PlanId).Concat(joists.Select(j=>j.PlanId)).Distinct().Count()!=1) throw new ArgumentException("Transform one plan at a time.");
        if(joists.Any(j=>j.Placement is null)) throw new ArgumentException("Place selected joists before transforming their geometry.");
        var linked=Project.Annotations.Where(a=>a.Members.Length>0 && a.Members.All(expanded.Contains)).ToArray();
        var gridCount=supports.Sum(s=>(s.StartGrid is null?0:1)+(s.EndGrid is null?0:1)+(s.StartContinuation?.DatumGrid is null?0:1)+(s.EndContinuation?.DatumGrid is null?0:1));
        if(gridCount>0 && !detachGrids) throw new ArgumentException($"{gridCount} endpoints have grid links. Enable detaching these links; the grid itself stays in place.");
        var ids=expanded.Concat(linked.Select(a=>a.Id)).ToDictionary(id=>id,id=>copy?Guid.NewGuid():id);
        var names=Supports.Select(s=>s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var marks=Project.Joists.Select(j=>j.PieceMark).Concat(Project.Issues.SelectMany(i=>i.Pieces).Select(j=>j.Mark)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        MemberLabel? Label(MemberLabel? label)=>label is null?null:label with {Offset=transform.Vector(label.Offset)};
        ColumnLink? Column(ColumnLink? link)=>link is null?null:link with {ColumnId=ids[link.ColumnId],Offset=transform.Vector(link.Offset)};
        var mirror=transform.Operation is AssemblyTransform.MirrorHorizontal or AssemblyTransform.MirrorVertical;
        EndDetail End(EndDetail end)=>mirror?end with {Connection=SeatConnections.Mirrored(end.Connection)}:end;
        JoistInstance Mirror(JoistInstance j)
        {
            var left=End(j.Definition.Left); var right=End(j.Definition.Right);
            return j with {Definition=j.Definition with {Left=left,Right=right,
                LeftTemplate=left==j.Definition.Left?j.Definition.LeftTemplate:null,RightTemplate=right==j.Definition.Right?j.Definition.RightTemplate:null},
                FollowLeftTemplate=left==j.Definition.Left && j.FollowLeftTemplate,FollowRightTemplate=right==j.Definition.Right && j.FollowRightTemplate};
        }
        GirderDetail? MirrorGirder(GirderDetail? d)
        {
            if(d is null)return null;
            var left=End(d.Left);var right=End(d.Right);
            return d with {Left=left,Right=right,
                LeftSection=left==d.Left?d.LeftSection:null,RightSection=right==d.Right?d.RightSection:null};
        }
        BeamContinuation? Continuation(BeamContinuation? c,string plan)=>c is null?null:BeamContinuations.Remap(c with {Datum=c.Resolve(Project,plan)},ids,transform.Point,Column,_=>null);
        var nextSupports=supports.Select(s=>s with {Id=ids[s.Id],Name=copy?NextName(names,s.Kind switch {SupportKind.Column=>"C",SupportKind.ConcreteWall=>"W",SupportKind.JoistGirder=>"G",_=>"B"}):s.Name,
            StartContinuation=Continuation(s.StartContinuation,s.PlanId),EndContinuation=Continuation(s.EndContinuation,s.PlanId),GirderDetail=MirrorGirder(s.GirderDetail),
            Intersection=s.Kind==SupportKind.Column?DraftingReferences.At(Project,s.PlanId,transform.Point(s.Start)):null,GirderMark=copy?null:s.GirderMark,Start=transform.Point(s.Start),End=transform.Point(s.End),Curve=s.Curve?.Transform(transform),RotationDegrees=transform.Angle(s.RotationDegrees),StartGrid=null,EndGrid=null,BeamDetail=BeamDrawing.TransformDetail(s.BeamDetail,transform),
            StartColumn=Column(s.StartColumn),EndColumn=Column(s.EndColumn),Label=Label(s.Label)}).ToArray();
        var nextJoists=joists.Select(j=>Mirror(j) with {Id=ids[j.Id],PieceMark=copy?NextName(marks,"P"):j.PieceMark,IsTemporaryMark=copy||j.IsTemporaryMark,
            AutomaticMark=copy?null:j.AutomaticMark,NonStandardAcceptance=copy?null:j.NonStandardAcceptance,
            Placement=new(j.Placement!.Start with {SupportId=ids[j.Placement.Start.SupportId],NormalOffset=j.Placement.Start.NormalOffset*(mirror?-1:1)},j.Placement.End with {SupportId=ids[j.Placement.End.SupportId],NormalOffset=j.Placement.End.NormalOffset*(mirror?-1:1)}),
            Label=Label(j.Label),LabelOffset=transform.Vector(j.LabelOffset)}).ToArray();
        var bridgingRuns=linked.Where(a=>a.BridgingReference is not null).Select(a=>a.BridgingReference!.RunId).Distinct().ToDictionary(id=>id,id=>copy?Guid.NewGuid():id);
        var nextAnnotations=linked.Select(a=>DetailMarkup.Transform(DetailMarkup.Remap(copy?DimensionPreferences.PreserveCopy(Project,a):a,ids),transform) with {Id=ids[a.Id],BridgingReference=a.BridgingReference is {} r?r with {RunId=bridgingRuns[r.RunId]}:null}).ToArray();
        var result=NormalizeGeometry(Project with {
            Supports=(copy?Supports:Supports.Where(s=>!expanded.Contains(s.Id))).Concat(nextSupports).ToImmutableArray(),
            Joists=(copy?Project.Joists:Project.Joists.Where(j=>!expanded.Contains(j.Id))).Concat(nextJoists).ToImmutableArray(),
            Annotations=(copy?Project.Annotations:Project.Annotations.Except(linked)).Concat(nextAnnotations).ToImmutableArray()});
        if(copy)result=result with {ElementVisibility=result.ElementVisibility.AddRange(Project.ElementVisibility.Where(v=>ids.ContainsKey(v.ElementId)).Select(v=>v with {ElementId=ids[v.ElementId]}))};
        CheckAssemblyCollisions(result,ids.Values.ToHashSet()); result.Validate();
        var precision=transform.Operation==AssemblyTransform.RotateArbitrary?$" Entered rotation {transform.Degrees}°; coordinates round to 0.000001 inch. Derived span/skew are recalculated; even small changes are retained for mark review.":"";
        return new(Project,result,$"{(copy?"Copy":"Transform")} {supports.Length} supports, {joists.Length} joists and {linked.Length} linked annotations; {expanded.Count-selected.Count} connected members included. {gridCount} grid links detached. Recorded end values follow their physical start/end. Free annotations and grids stay in place. Text stays readable; copies receive temporary marks.{precision}",copy?ids.Values.ToImmutableArray():[]);
    }
    private static void CheckAssemblyCollisions(ProjectSnapshot p,HashSet<Guid> changed)
    {
        var overlap=DrawingDuplicates.Find(p,includeAxes:false).FirstOrDefault(g=>g.Items.Any(i=>changed.Contains(i.Id)));
        if(overlap is not null)throw new ArgumentException($"Operation overlaps {DrawingSelection.CategoryLabel(overlap.Category).ToLowerInvariant()}: {string.Join(", ",overlap.Items.Select(i=>i.Label))}.");
    }
    public DetailingPreview PreviewReverseJoistEnds(IEnumerable<Guid> selection)
    {
        var ids=selection.ToHashSet(); if(ids.Count==0 || ids.Except(Project.Joists.Select(j=>j.Id)).Any()) throw new ArgumentException("Select existing joists.");
        if(Project.Joists.Any(j=>ids.Contains(j.Id) && j.Placement is null)) throw new ArgumentException("Place selected joists before reversing ends.");
        var joists=Project.Joists.Select(j=>!ids.Contains(j.Id)?j:j with {
            BeamSlopeLink=j.BeamSlopeLink is {} level?new(level.RightOffset,level.LeftOffset):null,Placement=new(j.Placement!.End,j.Placement.Start),Definition=j.Definition with {Left=j.Definition.Right,Right=j.Definition.Left,LeftTemplate=j.Definition.RightTemplate,RightTemplate=j.Definition.LeftTemplate,SlopeGeometry=j.Definition.SlopeGeometry?.Reversed()},
            FollowLeftTemplate=j.FollowRightTemplate,FollowRightTemplate=j.FollowLeftTemplate,
            Label=j.Label is {} l?l with {Anchor=l.Anchor switch {LabelAnchor.Start=>LabelAnchor.End,LabelAnchor.End=>LabelAnchor.Start,_=>l.Anchor}}:null }).ToImmutableArray();
        var annotations=Project.Annotations.Select(a=>!a.IsLinkedBridging?a with {EdgeOfDeck=a.EdgeOfDeck is {} edge&&a.Members.Any(ids.Contains)?edge with {StationFraction=1-edge.StationFraction,Right=!edge.Right}:a.EdgeOfDeck,ConnectionAtStart=a.Kind==AnnotationKind.SeatConnectionDiagram && a.Members.Any(ids.Contains)?!a.ConnectionAtStart:a.ConnectionAtStart,DetailAnchors=a.DetailAnchors.Select(t=>t.MemberId is {} id && ids.Contains(id)?t with {Location=t.Location switch {LabelAnchor.Start=>LabelAnchor.End,LabelAnchor.End=>LabelAnchor.Start,_=>t.Location}}:t).ToImmutableArray()}:a with {BridgingStations=a.BridgingStations.Select((d,i)=>ids.Contains(a.Members[i])?Project.Joists.Single(j=>j.Id==a.Members[i]).Definition.ReferenceLength-d:d).ToImmutableArray()}).ToImmutableArray();
        var result=JoistGeometry.Recalculate(Project with {Joists=joists,Annotations=annotations}); result.Validate();
        return new(Project,result,$"Reverse {ids.Count} joists: swap start/end bearings, recorded end details, template references and follow policies. Label anchors and bridging positions remain in place. Asymmetric definitions require re-marking; issued snapshots remain fixed.",[]);
    }
    public DetailingPreview PreviewBridgingRows(IEnumerable<Guid> selection,AnnotationKind kind,BridgingPlane plane,string tag,string material,string division,int quantity,Length first,Length spacing,int count)
    {
        var ids=selection.Distinct().ToImmutableArray();
        if(ids.Length<2 || ids.Except(Project.Joists.Select(j=>j.Id)).Any()) throw new ArgumentException("Select at least two placed joists.");
        if(kind is not (AnnotationKind.HorizontalBridging or AnnotationKind.CrossBridging or AnnotationKind.UpliftBridging)) throw new ArgumentException("Choose a bridging category.");
        if(count is <1 or >1000 || count>1 && spacing.Inches<=0) throw new ArgumentException("Use 1–1000 rows and positive repeat spacing.");
        if((long)count*ids.Length>10000) throw new ArgumentException("Limit a bridging run to 10,000 member anchors.");
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        var reference=Project.Joists.Single(j=>j.Id==ids[0]); var plan=reference.PlanId;
        if(reference.Placement is null) throw new ArgumentException("Place the selected joists first.");
        var origin=PlacementOperations.Resolve(reference.Placement,Supports,plan);var direction=DimensionGeometry.Unit(origin.Start,origin.End);
        var added=Enumerable.Range(0,count).Select(n=>
        {
            var station=first+spacing*n;
            if(station.Inches<0 || station.Inches>reference.Definition.ReferenceLength.Inches) throw new ArgumentException("Row station is outside the reference joist span.");
            var rowPoint=LinkedBridging.At(origin.Start,direction,station);
            var stations=ids.Select(id=>
            {
                var j=Project.Joists.Single(j=>j.Id==id);
                if(j.Placement is null || j.PlanId!=plan) throw new ArgumentException("Select placed joists in one plan.");
                var p=PlacementOperations.Resolve(j.Placement,Supports,plan);
                var unit=DimensionGeometry.Unit(p.Start,p.End);
                if(!LinkedBridging.Parallel(direction,unit)) throw new ArgumentException("Select parallel joists.");
                return id==reference.Id?station:LinkedBridging.Station(p.Start,unit,rowPoint);
            }).ToImmutableArray();
            return new DrawingAnnotation(Guid.NewGuid(),plan,kind,default,default,count==1?tag.Trim():$"{tag.Trim()}-{n+1}",material.Trim(),quantity,null,ids)
                {BridgingPlane=plane,Division=division.Trim(),BridgingStations=stations};
        }).ToImmutableArray();
        var result=Project with {Annotations=Project.Annotations.AddRange(added)}; result.Validate();
        var occupied=Project.Annotations.Where(a=>a.Plan==plan && a.IsLinkedBridging && a.Kind==kind && a.BridgingPlane==plane).Select(a=>LinkedBridging.Points(Project,a)).ToArray();
        foreach(var row in added) if(occupied.Any(p=>p.SequenceEqual(LinkedBridging.Points(result,row)))) throw new ArgumentException("A linked bridging row already occupies these anchors. Edit the existing row instead.");
        return new(Project,result,$"Add {count} linked bridging rows across {ids.Length} joists. Run stations are measured from {reference.PieceMark}'s start bearing; individual anchors account for reversed members. Material, plane, division and quantity per row are user-specified; no structural spacing or sizing is selected. One Undo removes the run.",added.Select(a=>a.Id).ToImmutableArray());
    }
}
