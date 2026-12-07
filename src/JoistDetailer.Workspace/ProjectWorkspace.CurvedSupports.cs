using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewCurvedSupport(SupportElement replacement)
    {
        var existing=Project.Supports.FirstOrDefault(s=>s.Id==replacement.Id);var supports=existing is null?Project.Supports.Add(replacement):Project.Supports.Replace(existing,replacement);
        // Check entered endpoint links before recalculation can change them.
        CurvedSupports.Validate(replacement);
        if(replacement.StartGrid is {} sg && JoistGeometry.Distance(sg.Resolve(Project),replacement.Start).Inches>.00001m || replacement.EndGrid is {} eg && JoistGeometry.Distance(eg.Resolve(Project),replacement.End).Inches>.00001m || replacement.StartColumn is {} sc && JoistGeometry.Distance(sc.Resolve(supports,replacement.PlanId),replacement.Start).Inches>.00001m || replacement.EndColumn is {} ec && JoistGeometry.Distance(ec.Resolve(supports,replacement.PlanId),replacement.End).Inches>.00001m)
            throw new ArgumentException("Arc endpoints disagree with their linked bearings. Keep those endpoints fixed or explicitly detach the endpoint links before changing the arc.");
        var result=NormalizeGeometry(SupportLevelEdits.Check(Project,Project with {Supports=supports}));result.Validate();_=BomProjection.BuildDraft(result);
        var count=result.Joists.Count(j=>j.Placement?.Start.SupportId==replacement.Id || j.Placement?.End.SupportId==replacement.Id);
        return new(Project,result,$"{(existing is null?"Create":"Update")} {replacement.Name}: {(replacement.Curve is null?"straight line":"circular arc")}; {count} attached joists recalculated. Support stations and interpolated endpoint levels follow centerline arc length. Curve geometry is drafting input, not an arch capacity check. Endpoint links remain fixed; incompatible bearing moves reject atomically. One Undo restores this edit.",existing is null?[replacement.Id]:[]);
    }
}
