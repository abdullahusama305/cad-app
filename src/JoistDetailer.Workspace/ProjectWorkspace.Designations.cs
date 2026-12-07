using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public int VerifyProjectDesignations()
    {
        var count=0;
        DesignationEvidence? Verify(string name,string category,DesignationEvidence? original)
        {
            var selected=original?.RecordId is {} id ? ApprovedDesignations.Records.FirstOrDefault(r=>r.Id==id && ApprovedDesignations.SameName(r.Designation,name)) : null;
            var record=selected ?? ApprovedDesignations.Lookup(name,category).Record;
            if(record is null)return original;
            count++;return ApprovedDesignations.Verify(record,category);
        }
        var p=Project with {
            Joists=Project.Joists.Select(j=>j with {Definition=j.Definition with {DesignationEvidence=Verify(j.Definition.Designation,ApprovedDesignations.JoistCategory(j.Definition.Designation),j.Definition.DesignationEvidence)}}).ToImmutableArray(),
            Supports=Supports.Select(s=>s with {DesignationEvidence=s.Kind==SupportKind.ConcreteWall?s.DesignationEvidence:Verify(s.Section??"",ApprovedDesignations.SupportCategory(s),s.DesignationEvidence)}).ToImmutableArray()};
        session.ApplyEdit(p);return count;
    }
    public void AssignApprovedDesignation(IEnumerable<Guid> ids,PublishedMemberRecord record)
    {
        if(!ApprovedDesignations.Records.Contains(record))throw new ArgumentException("Choose a record from the approved library.");
        var selected=ids.ToHashSet();if(selected.Count==0 || selected.Except(Project.Joists.Select(j=>j.Id).Concat(Supports.Select(s=>s.Id))).Any())throw new ArgumentException("Select existing members.");
        if(Project.Joists.Any(j=>selected.Contains(j.Id)) && record.Category.StartsWith("AISC ") || Supports.Any(s=>selected.Contains(s.Id) && (s.Kind==SupportKind.JoistGirder || s.Kind==SupportKind.ConcreteWall || !record.Category.StartsWith("AISC ")))) throw new ArgumentException("The selected record category does not apply to every selected member.");
        var p=Project with {Joists=Project.Joists.Select(j=>selected.Contains(j.Id)?j with {Definition=j.Definition with {Designation=record.Designation,DesignationEvidence=ApprovedDesignations.Verify(record,record.Category)}}:j).ToImmutableArray(),
            Supports=Supports.Select(s=>selected.Contains(s.Id)?s with {Section=record.Designation,SectionWidth=null,DesignationEvidence=ApprovedDesignations.Verify(record,"STEEL")}:s).ToImmutableArray()};
        session.ApplyEdit(p);
    }
}
