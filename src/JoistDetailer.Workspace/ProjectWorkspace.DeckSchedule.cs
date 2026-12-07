using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void ReplaceDeckSchedule(DeckSchedule? schedule)
    {
        DeckSchedules.Validate(schedule);
        session.ApplyEdit(Project with {DeckSchedule=schedule});
    }
}
