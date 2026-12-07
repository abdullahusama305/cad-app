using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewAutomaticMarking(AutomaticMarkingPolicy? policy)
    {
        policy?.Validate();var result=AutomaticMarking.Update(Project,Project with {AutomaticMarking=policy});result.Validate();
        var changed=result.Joists.Count(j=>Project.Joists.Single(old=>old.Id==j.Id).PieceMark!=j.PieceMark)+result.Supports.Count(s=>Project.Supports.Single(old=>old.Id==s.Id).GirderMark?.PieceMark!=s.GirderMark?.PieceMark);
        return new(Project,result,policy is null?"Turn off automatic re-marking. Existing marks stay in place; future edits flag changed pieces for manual review.":
            $"Enable automatic re-marking throughout this project. {changed} labels change now. New or changed modeled pieces receive a new unused number or join an identical retained group. Unchanged members keep their marks. Issued labels remain reserved. Every edit and its re-marking form one Undo step.\n\nUses numbered J/TJ/G prefixes; entered design labels remain stored but do not drive this mode. Tie classification remains explicit. This setting does not approve geometry or engineering data.",[]);
    }
}
