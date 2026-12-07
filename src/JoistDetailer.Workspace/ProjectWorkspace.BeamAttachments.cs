using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewBeamProperties(ProjectSnapshot source,SupportElement edited)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The drawing changed. Reopen beam properties.");
        var old=Project.Supports.SingleOrDefault(s=>s.Id==edited.Id)??throw new ArgumentException("Choose an existing beam.");
        if(old.Kind!=SupportKind.Beam || edited.Kind!=SupportKind.Beam || old.PlanId!=edited.PlanId)throw new ArgumentException("Beam attachment editing retains the existing plan and kind.");
        var result=EndDetailUpdates.Apply(JoistGeometry.Recalculate(GridAttachments.Recalculate(BeamContinuations.ReconcileEdits(Project,Project with {Supports=Project.Supports.Replace(old,edited)}))));result.Validate();
        return new(Project,result,"Update beam geometry and both endpoint attachments together; connected joists and their lengths recalculate.",[]);
    }
}
