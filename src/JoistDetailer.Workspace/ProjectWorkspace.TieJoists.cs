using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void SetTieJoistPreferences(TieJoistPreferences? preferences)=>session.ApplyEdit(Project with {TieJoistPreferences=preferences});
    public DetailingPreview PreviewTieJoistPreferences(IEnumerable<Guid> selection)
    {
        if(Project.TieJoistPreferences is null)throw new ArgumentException("Set tie-joist creation preferences first.");
        var ids=selection.ToHashSet();var chosen=Project.Joists.Where(j=>ids.Contains(j.Id)).ToArray();
        if(chosen.Length==0 || chosen.Length!=ids.Count || chosen.Any(j=>!j.IsTieJoist || j.Placement is null))throw new ArgumentException("Select placed tie joists only.");
        var result=NormalizeGeometry(Project with {Joists=Project.Joists.Select(j=>ids.Contains(j.Id)?TieJoists.Apply(Project,j):j).ToImmutableArray()});result.Validate();
        var changed=result.Joists.Where(j=>chosen.Any(old=>old.Id==j.Id && old.Placement!=j.Placement)).ToArray();
        string Ends(JoistInstance j)=>j.PieceMark+": "+string.Join(" → ",new[]{j.Placement!.Start,j.Placement.End}.Select(a=>result.Supports.Single(s=>s.Id==a.SupportId).Name));
        return new(Project,result,$"Apply tie-bearing preferences: {changed.Length} of {chosen.Length} selected joists change attachments. Levels outside the preference list and non-column/girder bearings remain unchanged.\n"+string.Join("\n",changed.Take(30).Select(Ends))+"\nLengths and followed end details recalculate; review marking. One Undo restores the complete operation.",[]);
    }
}
