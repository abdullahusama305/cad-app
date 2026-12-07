using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void SetElementVisibility(Guid elementId,IEnumerable<string> hiddenPlans)=>session.ApplyEdit(DrawingVisibility.SetHidden(Project,elementId,hiddenPlans));
    public void HideOnLevel(Guid elementId,string plan)
    {
        if(!DrawingVisibility.ApplicablePlans(Project,elementId).Contains(plan,StringComparer.Ordinal))throw new ArgumentException("Choose an existing level that owns or displays this element.");
        var hidden=Project.ElementVisibility.FirstOrDefault(v=>v.ElementId==elementId)?.HiddenPlans??[];
        SetElementVisibility(elementId,hidden.Append(plan).Distinct(StringComparer.Ordinal));
    }
}
