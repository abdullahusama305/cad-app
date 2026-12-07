using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    private HashSet<Guid> ReferenceMembers(IEnumerable<Guid> ids)
    {
        var selected=ids.ToHashSet();
        if(selected.Count==0 || selected.Except(Project.Joists.Select(j=>j.Id)).Any()) throw new ArgumentException("Select existing joists.");
        return selected;
    }
    public void SetTableInputs(IEnumerable<Guid> ids,JoistTableInputs? inputs)
    {
        var selected=ReferenceMembers(ids);
        session.ApplyEdit(Project with {Joists=Project.Joists.Select(j=>selected.Contains(j.Id)?j with {Definition=j.Definition with {TableInputs=inputs}}:j).ToImmutableArray()});
    }
    public DetailingPreview PreviewTableCandidates(IEnumerable<Guid> ids,string series,Length? minimumDepth=null,Length? maximumDepth=null)
    {
        var selected=ReferenceMembers(ids); var catalog=Project.Catalog;
        if(catalog is not {Calculation:CatalogCalculation.Sji2020Asd,DemonstrationOnly:false}) throw new ArgumentException("Install the SJI ASD reference profile first.");
        var result=Project with {Joists=Project.Joists.Select(j=>
        {
            if(!selected.Contains(j.Id)) return j;
            var row=SjiReferenceChecks.Candidates(j.Definition,catalog,series,minimumDepth,maximumDepth).FirstOrDefault()
                ?? throw new ArgumentException($"{j.PlanId} / {j.PieceMark}: {SjiCandidateRequest.Parse(series).NoCandidateReason(j.Definition,catalog)} No members have changed.");
            var next=j with {Definition=j.Definition with {Designation=row.Designation}};
            return next with {ReferenceSelection=new(catalog.Id,catalog.Edition,row.SourcePage,DateTimeOffset.UtcNow,EngineeringChecks.Fingerprint(next,catalog))};
        }).ToImmutableArray()};
        result.Validate();
        return new(Project,result,$"{selected.Count} joists: choose lowest tabulated approximate weight within the selected series/depth range; ties use depth then designation. Capacities are screening results, not full design approval. Changed pieces require re-marking.",[]);
    }
    public DetailingPreview PreviewStandardSeats(IEnumerable<Guid> ids,bool left,bool right,bool replaceExisting)
    {
        if(!left && !right) throw new ArgumentException("Choose at least one end.");
        var selected=ReferenceMembers(ids); var changes=0;
        var result=Project with {Joists=Project.Joists.Select(j=>
        {
            if(!selected.Contains(j.Id)) return j;
            var standard=SjiStandardEnds.For(j.Definition,Project.Catalog); var d=j.Definition;
            var changeLeft=left && (replaceExisting || d.Left.BearingDepth is null) && d.Left.BearingDepth!=standard.Depth;
            var changeRight=right && (replaceExisting || d.Right.BearingDepth is null) && d.Right.BearingDepth!=standard.Depth;
            if(changeLeft) { d=d with {Left=d.Left with {BearingDepth=standard.Depth},LeftTemplate=null}; changes++; }
            if(changeRight) { d=d with {Right=d.Right with {BearingDepth=standard.Depth},RightTemplate=null}; changes++; }
            return j with {Definition=d,FollowLeftTemplate=changeLeft?false:j.FollowLeftTemplate,FollowRightTemplate=changeRight?false:j.FollowRightTemplate};
        }).ToImmutableArray()};
        result.Validate();
        if(changes==0) throw new ArgumentException("No seat depths need changing with this scope. Existing values are kept unless replacement is selected.");
        return new(Project,result,$"Apply standard non-sloping SJI 2020 bearing-seat depths to {changes} ends. Modified ends detach from their library templates; extensions, clearances, holes and BCX remain recorded values. Special reaction locations require separate design. Re-mark changed pieces.",[]);
    }
}
