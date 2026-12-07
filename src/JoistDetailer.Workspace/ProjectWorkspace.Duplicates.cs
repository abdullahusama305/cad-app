using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed record DuplicateRemoval(Guid RemoveId,Guid KeepId);
public sealed record DuplicateCleanupReview(DuplicateDrawingGroup Group,Guid KeepId,ImmutableArray<Guid> RemovableIds,ImmutableArray<string> Blockers);

public sealed partial class ProjectWorkspace
{
    public ImmutableArray<DuplicateCleanupReview> DuplicateReview(string? plan=null)
    {
        var issued=IssuedDuplicateIds(Project);
        return DrawingDuplicates.Find(Project,plan).Select(group=>
    {
        var keep=group.Items.FirstOrDefault(i=>issued.Contains(i.Id))?.Id??group.Items[0].Id;var removable=ImmutableArray.CreateBuilder<Guid>();var blockers=ImmutableArray.CreateBuilder<string>();
        foreach(var item in group.Items.Where(i=>i.Id!=keep))
        {var reason=DuplicateRemovalBlocker(Project,new(item.Id,keep),issued);if(reason is null)removable.Add(item.Id);else blockers.Add(item.Label+": "+reason);}
        return new DuplicateCleanupReview(group,keep,removable.ToImmutable(),blockers.ToImmutable());
    }).ToImmutableArray();
    }

    public DetailingPreview PreviewRemoveDuplicates(IEnumerable<DuplicateRemoval> choices)
    {
        var removals=choices.ToArray();if(removals.Length==0)throw new ArgumentException("Choose the duplicate members to remove and their survivors.");
        if(removals.Select(r=>r.RemoveId).Distinct().Count()!=removals.Length)throw new ArgumentException("Choose each removed member only once.");
        var removed=removals.Select(r=>r.RemoveId).ToHashSet();
        if(removals.Any(r=>removed.Contains(r.KeepId)))throw new ArgumentException("A surviving member cannot also be removed.");
        var groups=DrawingDuplicates.Find(Project,includeAxes:false);var issued=IssuedDuplicateIds(Project);
        foreach(var r in removals)
        {
            if(!groups.Any(g=>g.Items.Any(i=>i.Id==r.RemoveId)&&g.Items.Any(i=>i.Id==r.KeepId)))throw new ArgumentException("Cleanup needs two members of the same kind with exactly matching geometry on one plan.");
            if(DuplicateRemovalBlocker(Project,r,issued) is {} reason)throw new ArgumentException(reason);
        }
        var map=Project.Supports.Select(s=>s.Id).Concat(Project.Joists.Select(j=>j.Id)).Concat(Project.Annotations.Select(a=>a.Id)).Concat(Project.ConstructionLines.Select(c=>c.Id)).Concat(Project.ReferenceSystems.SelectMany(r=>r.Axes.Select(a=>a.Id))).Distinct().ToDictionary(id=>id,id=>id);
        foreach(var r in removals)map[r.RemoveId]=r.KeepId;
        ColumnLink? Column(ColumnLink? c)=>c is null?null:c with {ColumnId=map[c.ColumnId]};
        BeamContinuation? Continuation(BeamContinuation? c)=>c is null?null:c with {TargetBeamId=map[c.TargetBeamId],DatumColumn=Column(c.DatumColumn)};
        var annotations=Project.Annotations.Select(a=>
        {
            var next=DetailMarkup.Remap(a,map);
            if(next.Members.Distinct().Count()!=next.Members.Length)throw new ArgumentException($"Drawing item '{a.Text}' refers to both duplicates. Edit its anchors before consolidating those members.");
            return next;
        }).ToImmutableArray();
        var result=NormalizeGeometry(Project with {
            Supports=Supports.Where(s=>!removed.Contains(s.Id)).Select(s=>s with {StartColumn=Column(s.StartColumn),EndColumn=Column(s.EndColumn),StartContinuation=Continuation(s.StartContinuation),EndContinuation=Continuation(s.EndContinuation)}).ToImmutableArray(),
            Joists=Project.Joists.Where(j=>!removed.Contains(j.Id)).Select(j=>j.Placement is not {} at?j:j with {Placement=new(at.Start with {SupportId=map[at.Start.SupportId]},at.End with {SupportId=map[at.End.SupportId]})}).ToImmutableArray(),
            Annotations=annotations,ElementVisibility=Project.ElementVisibility.Where(v=>!removed.Contains(v.ElementId)).ToImmutableArray()});
        var beforeSupports=Supports.ToDictionary(s=>s.Id);var afterSupports=result.Supports.ToDictionary(s=>s.Id);var beforeJoists=Project.Joists.ToDictionary(j=>j.Id);
        foreach(var j in result.Joists.Where(j=>j.Placement is not null))if(DrawingDuplicates.Resolve(j,afterSupports)!=DrawingDuplicates.Resolve(beforeJoists[j.Id],beforeSupports))throw new ArgumentException("Consolidation would move a retained joist. No members were changed.");
        result.Validate();
        return new(Project,result,$"Remove {removals.Length} exact duplicate members. Retained members keep their identities and saved properties; bearing and drawing references follow the chosen survivors. Existing issued snapshots remain unchanged. One Undo restores all removed identities and references.",[]);
    }

    private static HashSet<Guid> IssuedDuplicateIds(ProjectSnapshot p)=>p.Issues.SelectMany(i=>i.Pieces.Select(j=>j.Id)
        .Concat(i.SnapshotJson.Length==0?[]:IssueHistory.ReadSnapshot(i).Supports.Select(s=>s.Id))).ToHashSet();

    private static string? DuplicateRemovalBlocker(ProjectSnapshot p,DuplicateRemoval r,HashSet<Guid> issued)
    {
        if(r.RemoveId==r.KeepId)return "Choose a different surviving member.";
        if(issued.Contains(r.RemoveId))return "This identity occurs in an issued drawing. Retain it and choose an unissued duplicate for removal.";
        var hidden=p.ElementVisibility.FirstOrDefault(v=>v.ElementId==r.RemoveId)?.HiddenPlans??[];
        var keepHidden=p.ElementVisibility.FirstOrDefault(v=>v.ElementId==r.KeepId)?.HiddenPlans??[];
        if(!hidden.Order().SequenceEqual(keepHidden.Order()))return "The members have different per-level visibility.";
        var joist=p.Joists.FirstOrDefault(j=>j.Id==r.RemoveId);var otherJoist=p.Joists.FirstOrDefault(j=>j.Id==r.KeepId);
        if(joist is not null && otherJoist is not null)
        {
            var normalized=joist with {Id=otherJoist.Id,PieceMark=otherJoist.PieceMark,IsTemporaryMark=otherJoist.IsTemporaryMark,AutomaticMark=otherJoist.AutomaticMark};
            return JsonSerializer.Serialize(normalized)==JsonSerializer.Serialize(otherJoist)?null:"Joist properties, bearing direction, attachments or review data differ. Overlap alone does not make members interchangeable.";
        }
        var support=p.Supports.FirstOrDefault(s=>s.Id==r.RemoveId);var other=p.Supports.FirstOrDefault(s=>s.Id==r.KeepId);
        if(support is not null && other is not null)
        {
            var normalized=support with {Id=other.Id,Name=other.Name,GirderMark=other.GirderMark};
            return JsonSerializer.Serialize(normalized)==JsonSerializer.Serialize(other)?null:"Support properties, direction, connections or levels differ. Edit those differences explicitly before consolidation.";
        }
        return "Named grid aliases need explicit grid editing; cleanup does not renumber axes or change dimension references.";
    }
}
