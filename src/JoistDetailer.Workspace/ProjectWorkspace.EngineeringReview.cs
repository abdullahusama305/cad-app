using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    private ProjectSnapshot? engineeringSource;
    private ImmutableArray<EngineeringReviewRow> engineeringCache;
    public ImmutableArray<EngineeringReviewRow> EngineeringStatus
    {
        get
        {
            if(!ReferenceEquals(engineeringSource,Project)){var next=EngineeringReview.Build(Project);engineeringCache=next;engineeringSource=Project;}
            return engineeringCache;
        }
    }
    public void RetainEngineeringIssues(IEnumerable<Guid> ids,string reviewer,string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewer);ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var selected=ids.ToHashSet();
        if(selected.Count==0 || !selected.IsSubsetOf(Project.Joists.Select(j=>j.Id)))throw new ArgumentException("Select existing joists to review.");
        var members=Project.Joists.Where(j=>selected.Contains(j.Id)).ToArray();
        if(members.Any(j=>EngineeringChecks.Check(j.Definition,Project.Catalog).Status is not (DesignationStatus.OutsideLimits or DesignationStatus.Unsupported)))
            throw new ArgumentException("Only failed or unsupported checks can be retained. Missing inputs/reference data must be supplied; a table pass needs no exception. No members have changed.");
        var time=DateTimeOffset.UtcNow;
        session.ApplyEdit(Project with {Joists=Project.Joists.Select(j=>selected.Contains(j.Id)?j with {
            NonStandardAcceptance=new(reviewer.Trim(),reason.Trim(),time,EngineeringChecks.Fingerprint(j,Project.Catalog))}:j).ToImmutableArray()});
    }
}
