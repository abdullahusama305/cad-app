using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void SetAxisLevelDisplay(AxisLevelDisplay row)=>session.ApplyEdit(AxisLevelDisplays.Set(Project,row));
    public void ResetAxisLevelDisplay(Guid axisId,string plan)=>session.ApplyEdit(AxisLevelDisplays.Clear(Project,axisId,plan));
    public void SetAxisLevelDisplay(string plan,GridAxis displayed)
    {
        var original=Project.ReferenceSystems.SelectMany(s=>s.Axes).Single(a=>a.Id==displayed.Id);
        var row=new AxisLevelDisplay(displayed.Id,plan,original.Curve is null?displayed.Start:null,original.Curve is null?displayed.End:null,displayed.StartBubbleOffset,displayed.EndBubbleOffset);
        SetAxisLevelDisplay(row);
    }
}
