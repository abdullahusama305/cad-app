using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public ProjectSnapshot PreviewGridRotation(Guid systemId,Guid? axisId,decimal degrees,PlanPoint pivot)
    {
        if(degrees < -360 || degrees > 360) throw new ArgumentException("Enter an angle from 0 through 360 and select the rotation direction.");
        var system=FindReferenceSystem(systemId);
        if(axisId is {} id && !system.Axes.Any(a=>a.Id==id)) throw new ArgumentException("Select an existing axis.");
        var changed=system with { Axes=system.Axes.Select(a=>axisId is null || a.Id==axisId ? a with {Transform=a.Transform.Rotate(degrees,pivot)} : a).ToImmutableArray() };
        var p=NormalizeGeometry(Project with { ReferenceSystems=Project.ReferenceSystems.Replace(system,changed) });
        p=GridAttachments.Recalculate(p); p=JoistGeometry.UpdateSkew(p); p.Validate(); return p;
    }
    public void RotateGrid(Guid systemId,Guid? axisId,decimal degrees,PlanPoint pivot) => session.ApplyEdit(PreviewGridRotation(systemId,axisId,degrees,pivot));
    public void SetDrawingLayers(IEnumerable<string> hidden) => session.ApplyEdit(Project with { HiddenDrawingLayers=hidden.Distinct().ToImmutableArray() });
    public void AddConstructionLine(ConstructionLine line) => session.ApplyEdit(Project with { ConstructionLines=Project.ConstructionLines.Add(line) });
    public void ReplaceConstructionLine(ConstructionLine line)
    {
        var old=Project.ConstructionLines.Single(l=>l.Id==line.Id);
        session.ApplyEdit(Project with {ConstructionLines=Project.ConstructionLines.Replace(old,line)});
    }
    public void RemoveConstructionLine(Guid id) => session.ApplyEdit(Project with {ConstructionLines=Project.ConstructionLines.Where(l=>l.Id!=id).ToImmutableArray()});
    public void ConvertAxisToConstruction(Guid systemId,Guid axisId,string plan)
    {
        var system=FindReferenceSystem(systemId);var axis=system.Axes.Single(a=>a.Id==axisId);
        if(system.Axes[0].Id==axisId)throw new ArgumentException("The first reference axis defines the system and cannot be substituted.");
        if(Project.GridDimensions.Any(d=>d.FirstAxisId==axisId || d.SecondAxisId==axisId) || Supports.Any(s=>new[]{s.StartGrid,s.EndGrid}.Any(g=>g is not null && (g.XAxisId==axisId || g.YAxisId==axisId)))) throw new ArgumentException("This axis has linked grid dimensions or support endpoints. Remove those dimensions or reattach those endpoints before substituting it. Intersection-linked columns retain their links.");
        var ends=GridGeometry.Ends(axis);var line=new ConstructionLine(axis.Id,plan,axis.Name,ends.Start,ends.End,axis.State!=GridAxisDisplayState.Invisible){Curve=GridGeometry.Curve(axis)};
        session.ApplyEdit(Project with {ReferenceSystems=Project.ReferenceSystems.Replace(system,system with {Axes=system.Axes.Remove(axis)}),ConstructionLines=Project.ConstructionLines.Add(line)});
    }
}
