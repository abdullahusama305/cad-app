namespace JoistDetailer.Core;
/// <summary>Recorded vertical column elevations. The top and bottom share one plan point.</summary>
public sealed record ColumnDetail(Length? TopLevel=null,Length? BottomLevel=null,BeamLevelReference? TopLevelReference=null,BeamLevelReference? BottomLevelReference=null)
{
    public Length? Top(ProjectSnapshot p)=>TopLevelReference?.Resolve(p)??TopLevel;
    public Length? Bottom(ProjectSnapshot p)=>BottomLevelReference?.Resolve(p)??BottomLevel;
    public void Validate(ProjectSnapshot p)
    {
        if(TopLevel is not null && TopLevelReference is not null || BottomLevel is not null && BottomLevelReference is not null)throw new ArgumentException("Choose an absolute elevation or a linked level with offset for each column end.");
        if(Top(p) is {} top && Bottom(p) is {} bottom && top.Inches<bottom.Inches)throw new ArgumentException("Column top elevation must not be below bottom elevation.");
    }
    public ColumnDetail RemapLevel(Guid? from,Guid to)=>this with {TopLevelReference=TopLevelReference is {} t && t.PlanId==from?t with {PlanId=to}:TopLevelReference,BottomLevelReference=BottomLevelReference is {} b && b.PlanId==from?b with {PlanId=to}:BottomLevelReference};
    public ColumnDetail DetachLevels(ProjectSnapshot p)=>new(Top(p),Bottom(p));
}
public static class SupportLevelEdits
{
    public static bool Attached(ProjectSnapshot p,Guid id)=>p.Joists.Any(j=>j.Placement?.Start.SupportId==id || j.Placement?.End.SupportId==id) || p.Supports.Any(s=>s.StartColumn?.ColumnId==id || s.EndColumn?.ColumnId==id || BeamContinuations.Ends(s).Any(e=>e.Connection.DatumColumn?.ColumnId==id));
    public static ProjectSnapshot Check(ProjectSnapshot before,ProjectSnapshot next)
    {
        var old=before.Supports.ToDictionary(s=>s.Id);
        foreach(var s in next.Supports)
        {
            if(old.GetValueOrDefault(s.Id) is not {} previous || (previous.ColumnDetail==s.ColumnDetail && previous.WallDetail==s.WallDetail))continue;
            if((Attached(before,s.Id)||Attached(next,s.Id)) && s.Kind is SupportKind.Column or SupportKind.ConcreteWall)throw new ArgumentException($"{s.Name} has attached elements. Detach them before changing its recorded top/bottom level assignments or offsets.");
        }
        return next;
    }
}
