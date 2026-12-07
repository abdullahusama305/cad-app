namespace JoistDetailer.Core;

/// <summary>Interaction policy requested by the detailers; not an engineering rule.</summary>
public sealed record DrawingDeletionImpact(int Selected,int Removed,int StructuralDependents,int OtherDependents,int SharedDependents)
{
    public const int LargeSelectionThreshold=20;
    public bool RequiresConfirmation=>Removed>=LargeSelectionThreshold || StructuralDependents>0 || SharedDependents>0;
    public string Prompt=>$"Delete {Removed} drawing item{(Removed==1?"":"s")}?"
        +(Removed>Selected?$"\n\n{Selected} selected; {StructuralDependents} attached members and {OtherDependents} dependent annotations/references will also be removed.":"")
        +(SharedDependents>0?$"\n{SharedDependents} shared annotation/bridging rows also refer to members that will remain.":"")
        +"\n\nUndo restores this deletion.";
    public static DrawingDeletionImpact Between(ProjectSnapshot before,ProjectSnapshot after,IEnumerable<Guid> selected)
    {
        var ids=selected.ToHashSet();
        HashSet<Guid> Structural(ProjectSnapshot p)=>p.Joists.Select(x=>x.Id).Concat(p.Supports.Select(x=>x.Id)).ToHashSet();
        HashSet<Guid> All(ProjectSnapshot p)=>Structural(p).Concat(p.Annotations.Select(x=>x.Id)).Concat(p.ConstructionLines.Select(x=>x.Id))
            .Concat(p.GridDimensions.Select(x=>x.Id)).Concat(p.ReferenceSystems.SelectMany(x=>x.Axes).Select(x=>x.Id)).ToHashSet();
        var removed=All(before);removed.ExceptWith(All(after));
        var structure=Structural(before);structure.IntersectWith(removed);structure.ExceptWith(ids);
        var dependents=removed.Count(x=>!ids.Contains(x));
        var surviving=Structural(after);
        var shared=before.Annotations.Count(a=>removed.Contains(a.Id) && a.Members.Any(surviving.Contains));
        return new(ids.Count,removed.Count,structure.Count,dependents-structure.Count,shared);
    }
}
