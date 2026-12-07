using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed record DetailingPreview(ProjectSnapshot Source,ProjectSnapshot Result,string Description,ImmutableArray<Guid> NewIds);
public sealed partial class ProjectWorkspace
{
    public void ApplyDetailing(DetailingPreview preview)
    {
        if (!IsCurrent(preview.Source)) throw new InvalidOperationException("The drawing changed. Preview this operation again.");
        session.ApplyEdit(CurrentPreview(preview.Source,preview.Result));
    }
    public void MoveMemberLabel(Guid id,PlanPoint delta)
    {
        var joist = Project.Joists.FirstOrDefault(j => j.Id == id);
        if (joist is not null) { Replace(joist with { LabelOffset = new(joist.LabelOffset.X+delta.X,joist.LabelOffset.Y+delta.Y) }); return; }
        var support = Supports.Single(s => s.Id == id); var label = support.Label ?? MemberLabel.Defaults;
        ReplaceSupport(support with { Label = label with { Offset = new(label.Offset.X+delta.X,label.Offset.Y+delta.Y) } });
    }
    public DetailingPreview PreviewEndRevision(Guid currentId,EndDetailTemplate revision)
    {
        var current = EndDetailLibrary.Single(t => t.Id == currentId && t.IsCurrent);
        if (!revision.IsCurrent || !string.Equals(current.Name,revision.Name,StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("A revision must retain its template name and be current.");
        var library = EndDetailLibrary.Replace(current,current with { IsCurrent = false }).Add(revision);
        var result = EndDetailUpdates.Apply(Project with { EndDetailLibrary = library }); result.Validate();
        var changed = result.Joists.Where(j => PieceIdentity.Signature(j) != PieceIdentity.Signature(Project.Joists.Single(old => old.Id == j.Id))).ToArray();
        var issued = Project.Issues.SelectMany(i => i.Pieces).Select(p => p.Id).ToHashSet();
        var girders=result.Supports.Count(s=>s.GirderDetail is not null && GirderDetailing.Signature(s)!=GirderDetailing.Signature(Project.Supports.Single(old=>old.Id==s.Id)));
        return new(Project,result,$"Revise {current.Name}: {current.Revision} → {revision.Revision}. {changed.Length+girders} following members change ({changed.Length} joists, {girders} girders); {changed.Count(j => issued.Contains(j.Id))} have issued history among the joists. Fixed assignments and issue archives retain their original revisions. Changed pieces require re-marking.",[]);
    }
    public void AttachSupportToColumn(Guid id,bool start,ColumnLink? link)
    {
        var s = Supports.Single(s => s.Id == id);
        if (s.Kind == SupportKind.Column) throw new ArgumentException("Choose a beam, wall or girder endpoint.");
        var replacement = start ? s with { StartGrid = null,StartColumn = link } : s with { EndGrid = null,EndColumn = link };
        session.ApplyEdit(Project with { Supports = Supports.Replace(s,replacement) });
    }
    public void SetMemberLabels(IEnumerable<Guid> ids,MemberLabel label)
    {
        var selected = ids.ToHashSet();
        var known = Supports.Select(s => s.Id).Concat(Project.Joists.Select(j => j.Id)).ToHashSet();
        if (selected.Count == 0 || !selected.IsSubsetOf(known)) throw new ArgumentException("Select existing supports or joists.");
        session.ApplyEdit(Project with {
            Supports = Supports.Select(s => selected.Contains(s.Id) ? s with { Label = label } : s).ToImmutableArray(),
            Joists = Project.Joists.Select(j => selected.Contains(j.Id) ? j with { Label = label,LabelOffset = default } : j).ToImmutableArray() });
    }
    public DetailingPreview PreviewEndAssignment(IEnumerable<Guid> ids,Guid templateId,bool left,bool right,bool follow,Length? leftFace=null,Length? rightFace=null)
    {
        if (!left && !right) throw new ArgumentException("Choose at least one end.");
        var selected = ids.ToHashSet();
        if (selected.Count == 0 || selected.Except(Project.Joists.Select(j => j.Id)).Any()) throw new ArgumentException("Select existing joists.");
        var template = EndDetailLibrary.Single(t => t.Id == templateId && t.IsCurrent);
        var reference = new EndDetailTemplateReference(template.Name,template.Revision);
        var joists = Project.Joists.Select(j =>
        {
            if (!selected.Contains(j.Id)) return j;
            if (left && !EndDetailUpdates.Applicable(Project,j,template,true) || right && !EndDetailUpdates.Applicable(Project,j,template,false))
                throw new ArgumentException($"{template.Name} is not applicable to every selected end of {j.PieceMark}. Place members and check support types.");
            var d = j.Definition;
            if (left) d = d with { Left = SmartSections.Resolve(template,d.Designation,leftFace),LeftTemplate = reference with {FaceDistance=leftFace} };
            if (right) d = d with { Right = SmartSections.Resolve(template,d.Designation,rightFace),RightTemplate = reference with {FaceDistance=rightFace} };
            return j with { Definition = d,FollowLeftTemplate = left ? follow : j.FollowLeftTemplate,FollowRightTemplate = right ? follow : j.FollowRightTemplate };
        }).ToImmutableArray();
        var result = Project with { Joists = joists }; result.Validate();
        var issued = Project.Issues.SelectMany(i => i.Pieces).Select(p => p.Id).ToHashSet();
        return new(Project,result,$"Assign {template.Name} / {template.Revision} to {selected.Count} members; {selected.Count(issued.Contains)} have issued history. Changed fabrication properties require re-marking. Future revisions: {(follow ? "follow current" : "keep assigned revision")}.",[]);
    }
    public DetailingPreview PreviewModelTransform(IEnumerable<Guid> ids,PlanPoint delta,bool copy,int count,bool includeContained)
    {
        if (count is < 1 or > 1000 || !copy && count != 1) throw new ArgumentException("Use one move or 1–1000 copies.");
        if (delta == default) throw new ArgumentException("Enter a nonzero X or Y translation.");
        var selected = ids.ToHashSet(); var supportIds = Supports.Where(s => selected.Contains(s.Id)).Select(s => s.Id).ToHashSet();
        var known = Supports.Select(s => s.Id).Concat(Project.Joists.Select(j => j.Id)).ToHashSet();
        if (selected.Count == 0 || !selected.IsSubsetOf(known)) throw new ArgumentException("Select existing model members.");
        var members = Project.Joists.Where(j => selected.Contains(j.Id) || includeContained && j.Placement is { } p && supportIds.Contains(p.Start.SupportId) && supportIds.Contains(p.End.SupportId)).ToArray();
        if (members.Any(j => j.Placement is null)) throw new ArgumentException("Place selected joists before moving or copying geometry.");
        if ((long)(supportIds.Count+members.Length)*count > 10000) throw new ArgumentException("Limit each operation to 10,000 objects.");
        if(copy && supportIds.Any(id=>BeamContinuations.Related(Project,id).Any(other=>!supportIds.Contains(other))))throw new ArgumentException("Copy the complete connected beam continuation group, or use the connected assembly tool.");
        var supports = Supports; var joists = Project.Joists; var newIds = ImmutableArray.CreateBuilder<Guid>();
        PlanPoint Shift(PlanPoint p,PlanPoint d) => new(p.X+d.X,p.Y+d.Y);
        var markNames = Project.Joists.Select(j => j.PieceMark).Concat(Project.Issues.SelectMany(i => i.Pieces).Select(p => p.Mark)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var run=1;run<=count;run++)
        {
            var d = new PlanPoint(delta.X*run,delta.Y*run);
            var map = supportIds.ToDictionary(id => id,id => copy ? Guid.NewGuid() : id);
            foreach (var s in Supports.Where(s => supportIds.Contains(s.Id)))
            {
                ColumnLink? Link(ColumnLink? link) => link is null ? null : copy
                    ? map.TryGetValue(link.ColumnId,out var newColumn) ? link with { ColumnId = newColumn } : null
                    : supportIds.Contains(link.ColumnId) ? link : link with { Offset = Shift(link.Offset,d) };
                GridAttachment? Grid(GridAttachment? a) => a is null || copy ? null : a with { Offset = Shift(a.Offset,d) };
                var names = supports.Where(x => x.PlanId == s.PlanId).Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var prefix = s.Kind switch { SupportKind.Column => "C",SupportKind.ConcreteWall => "W",SupportKind.JoistGirder => "G",_ => "B" };
                var continuationMap=Supports.ToDictionary(x=>x.Id,x=>map.GetValueOrDefault(x.Id,x.Id));
                BeamContinuation? Continuation(BeamContinuation? c)=>c is null?null:BeamContinuations.Remap(c with {Datum=c.Resolve(Project,s.PlanId)},continuationMap,q=>Shift(q,d),Link,Grid);
                var next = s with { StartContinuation=Continuation(s.StartContinuation),EndContinuation=Continuation(s.EndContinuation),Id = map[s.Id],GirderMark=copy?null:s.GirderMark,Name = copy ? NextName(names,prefix) : s.Name,Start = Shift(s.Start,d),End = Shift(s.End,d),Curve=s.Curve?.Translate(d),
                    Intersection=s.Kind==SupportKind.Column?DraftingReferences.At(Project,s.PlanId,Shift(s.Start,d)):null,StartGrid = s.Kind==SupportKind.Column?null:Grid(s.StartGrid),EndGrid = Grid(s.EndGrid),StartColumn = Link(s.StartColumn),EndColumn = Link(s.EndColumn) };
                supports = copy ? supports.Add(next) : supports.Replace(s,next);
                if (copy) newIds.Add(next.Id);
            }
            foreach (var j in members)
            {
                var old = PlacementOperations.Resolve(j.Placement!,Supports,j.PlanId);
                var a = supports.Single(s => s.Id == map.GetValueOrDefault(j.Placement!.Start.SupportId,j.Placement!.Start.SupportId));
                var b = supports.Single(s => s.Id == map.GetValueOrDefault(j.Placement!.End.SupportId,j.Placement!.End.SupportId));
                var placement = new JoistPlacement(AttachmentAt(a,Shift(old.Start,d),j.Placement!.Start.NormalOffset),AttachmentAt(b,Shift(old.End,d),j.Placement.End.NormalOffset));
                var next = j with { Id = copy ? Guid.NewGuid() : j.Id,Placement = placement,
                    PieceMark = copy ? NextName(markNames,"P") : j.PieceMark,IsTemporaryMark = copy || j.IsTemporaryMark,
                    AutomaticMark = copy ? null : j.AutomaticMark,NonStandardAcceptance = copy ? null : j.NonStandardAcceptance };
                joists = copy ? joists.Add(next) : joists.Replace(j,next); if (copy) newIds.Add(next.Id);
            }
        }
        var result = NormalizeGeometry(Project with { Supports = supports,Joists = joists });
        var changedIds = newIds.ToHashSet();
        var oldSupports=Project.Supports.ToDictionary(s=>s.Id);var nextSupports=result.Supports.ToDictionary(s=>s.Id);
        var oldJoists=Project.Joists.ToDictionary(j=>j.Id);
        foreach(var s in result.Supports)if(oldSupports.TryGetValue(s.Id,out var old) && (old.Start!=s.Start || old.End!=s.End || old.Curve!=s.Curve))changedIds.Add(s.Id);
        foreach(var j in result.Joists.Where(j=>j.Placement is not null))
            if(oldJoists.TryGetValue(j.Id,out var old) && old.Placement is not null && DrawingDuplicates.Resolve(old,oldSupports)!=DrawingDuplicates.Resolve(j,nextSupports))changedIds.Add(j.Id);
        CheckAssemblyCollisions(result,changedIds);
        result.Validate();
        var affected = result.Joists.Count(j => changedIds.Contains(j.Id) && oldJoists.ContainsKey(j.Id));
        return new(Project,result,$"{(copy ? "Copy" : "Move")} {supportIds.Count} supports and {members.Length} selected/contained joists × {count}. {affected} existing joists change position, length or attachment. New copies use temporary marks; copied grid links are detached. Column links within copied assemblies are retained.",newIds.ToImmutable());
    }
    public DetailingPreview PreviewBeamToJoists(Guid beamId,Guid firstSupportId,Guid secondSupportId,JoistDefinition definition,PlanPoint offset,PlanPoint step,int count,bool removeSource)
    {
        var beam = Supports.Single(s => s.Id == beamId);
        if (beam.Curve is not null || beam.Kind != SupportKind.Beam || beam.Start.X != beam.End.X && beam.Start.Y != beam.End.Y) throw new ArgumentException("Select a horizontal or vertical beam reference line.");
        if (count is < 1 or > 1000) throw new ArgumentException("Create 1–1000 joists.");
        if (count>1 && step == default) throw new ArgumentException("Repeated members need a nonzero spacing vector.");
        if (firstSupportId == beamId || secondSupportId == beamId || firstSupportId == secondSupportId) throw new ArgumentException("Choose two other bearing supports.");
        var a = Supports.Single(s => s.Id == firstSupportId && s.PlanId == beam.PlanId); var b = Supports.Single(s => s.Id == secondSupportId && s.PlanId == beam.PlanId);
        var supports = Supports;
        if (removeSource) supports = supports.Remove(beam);
        var names = Project.Joists.Select(j => j.PieceMark).Concat(Project.Issues.SelectMany(i=>i.Pieces).Select(p=>p.Mark)).ToHashSet(StringComparer.OrdinalIgnoreCase); var added = ImmutableArray.CreateBuilder<JoistInstance>();
        for (var n=0;n<count;n++)
        {
            var d = new PlanPoint(offset.X+step.X*n,offset.Y+step.Y*n);
            var placement = new JoistPlacement(AttachmentAt(a,new(beam.Start.X+d.X,beam.Start.Y+d.Y)),AttachmentAt(b,new(beam.End.X+d.X,beam.End.Y+d.Y)));
            var length = PlacementOperations.DeriveReferenceLength(placement,supports,beam.PlanId);
            var next = new JoistInstance(Guid.NewGuid(),beam.PlanId,"01",NextName(names,"P"),definition with { ReferenceLength = length }) { Placement = placement,IsTemporaryMark = true };
            var points = PlacementOperations.Resolve(placement,supports,beam.PlanId);
            if (Project.Joists.Concat(added).Where(j => j.PlanId == beam.PlanId && j.Placement is not null).Any(j => { var p = PlacementOperations.Resolve(j.Placement!,Supports,j.PlanId); return SameSegment(p.Start,p.End,points.Start,points.End); })) throw new ArgumentException("A converted joist overlaps another joist.");
            added.Add(next);
        }
        var result = NormalizeGeometry(Project with { Supports = supports,Joists = Project.Joists.AddRange(added) }); result.Validate();
        return new(Project,result,$"Create {added.Count} temporary-mark joists using {a.Name} / {b.Name}; {(removeSource ? "remove" : "keep")} source beam {beam.Name}. Recorded end values come from the supplied joist properties; no section or load conversion is inferred.",added.Select(j => j.Id).ToImmutableArray());
    }
    private static SupportAttachment AttachmentAt(SupportElement support,PlanPoint point,Length normalOffset=default)
    {
        if (support.Kind == SupportKind.Column)
        { if (support.Start != point || normalOffset!=Length.Zero) throw new ArgumentException("Translated endpoint must coincide with its column with zero normal offset."); return new(support.Id,0); }
        if(support.Curve is not null)return CurvedSupports.AttachmentAt(support,point,normalOffset);
        var horizontal = support.Start.Y == support.End.Y; var vertical = support.Start.X == support.End.X;
        if (!horizontal && !vertical) throw new NotSupportedException("Exact model translation currently requires axis-aligned bearing supports.");
        var normalOrigin=PlacementOperations.AttachmentPoint(support,new(support.Id,0){NormalOffset=normalOffset});
        if (horizontal ? point.Y != normalOrigin.Y : point.X != normalOrigin.X) throw new ArgumentException("Translated joist endpoints must remain on their entered bearing lines. Include both supports when copying an assembly.");
        var attachment = PlacementOperations.AtCoordinate(support,horizontal ? point.X : point.Y) with {NormalOffset=normalOffset}; _ = PlacementOperations.AttachmentPoint(support,attachment); return attachment;
    }
    private static ProjectSnapshot NormalizeGeometry(ProjectSnapshot project)
    {
        project = GridAttachments.Recalculate(project);
        return EndDetailUpdates.Apply(JoistGeometry.Recalculate(project));
    }
}
