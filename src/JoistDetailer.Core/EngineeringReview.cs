using System.Collections.Immutable;

namespace JoistDetailer.Core;

public sealed record EngineeringReviewRow(Guid Id,string Mark,string Plan,string Designation,DesignationCheck Check,
    string ReferenceStatus,bool RetainedNonstandard,bool ExpiredAcknowledgement,bool ExpiredSelection,string Fingerprint)
{
    public bool NeedsLoadReview=>Check.Status!=DesignationStatus.Valid && !RetainedNonstandard;
    public bool NeedsNameReview=>ReferenceStatus!="VERIFIED";
    public bool NeedsAttention=>NeedsLoadReview || NeedsNameReview;
    public string State=>Check.Status==DesignationStatus.Valid?"Table pass":Check.Status.ToString();
    public string Acknowledgement=>RetainedNonstandard?"Retained nonstandard":ExpiredAcknowledgement?"Expired acknowledgement":"";
}
public static class EngineeringReview
{
    public static ImmutableArray<EngineeringReviewRow> Build(ProjectSnapshot p)=>p.Joists.Select(j=>
    {
        var check=EngineeringChecks.Check(j.Definition,p.Catalog);var current=EngineeringChecks.IsCurrentAcceptance(j,p.Catalog);
        return new EngineeringReviewRow(j.Id,j.PieceMark,j.PlanId,j.Definition.Designation,check,ApprovedDesignations.JoistStatus(j.Definition),
            current && check.Status is DesignationStatus.OutsideLimits or DesignationStatus.Unsupported,
            j.NonStandardAcceptance is not null && !current,j.ReferenceSelection is not null && !EngineeringChecks.IsCurrentSelection(j,p.Catalog),EngineeringChecks.Fingerprint(j,p.Catalog));
    }).ToImmutableArray();
    public static ImmutableArray<EngineeringReviewRow> ChangedIssues(IEnumerable<EngineeringReviewRow> before,IEnumerable<EngineeringReviewRow> after)
    {
        var old=before.ToDictionary(r=>r.Id);
        return after.Where(r=>r.NeedsAttention && (!old.TryGetValue(r.Id,out var previous) || !previous.NeedsAttention
            || previous.Fingerprint!=r.Fingerprint || previous.Check.Status!=r.Check.Status || previous.ReferenceStatus!=r.ReferenceStatus || previous.ExpiredAcknowledgement!=r.ExpiredAcknowledgement)).ToImmutableArray();
    }
    public static string Summary(IEnumerable<EngineeringReviewRow> source)
    {
        var rows=source.ToArray();var load=rows.Count(r=>r.NeedsLoadReview);var names=rows.Count(r=>r.NeedsNameReview);var kept=rows.Count(r=>r.RetainedNonstandard);
        return $"Engineering review: {load} load/span issue{(load==1?"":"s")} · {names} unverified designation{(names==1?"":"s")} · {kept} retained exception{(kept==1?"":"s")}.";
    }
}
