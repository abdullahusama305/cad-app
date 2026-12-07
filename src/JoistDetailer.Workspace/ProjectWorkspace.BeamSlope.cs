using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewBeamSlopeLinks(IEnumerable<Guid> selection,BeamSlopeLink? link)
    {
        var ids=selection.ToHashSet();if(ids.Count==0 || !ids.IsSubsetOf(Project.Joists.Select(j=>j.Id).ToHashSet()))throw new ArgumentException("Select existing joists.");
        var result=Project with {Joists=Project.Joists.Select(j=>ids.Contains(j.Id)?j with {BeamSlopeLink=link}:j).ToImmutableArray()};
        result=EndDetailUpdates.Apply(JoistGeometry.UpdateSkew(result));result.Validate();
        return new(Project,result,link is null?"Detach elevation links and retain the last numeric rise.":"Follow beam elevations at each bearing station, plus the entered vertical offsets. No seat or connection capacity is selected.",[]);
    }
}
