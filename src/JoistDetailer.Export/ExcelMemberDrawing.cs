using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> MemberDrawingSheets(ProjectSnapshot p)
    {
        if(!p.Joists.Any(j=>j.DrawnLengthPercent is not null) && !p.Supports.Any(s=>s.DrawnLengthPercent is not null))yield break;
        string[] Row(string plan,string mark,string kind,decimal? percent,Length physical,(PlanPoint Start,PlanPoint End)? visible)=>[plan,mark,kind,N(percent??100),L(physical),L(visible?.Start.X),L(visible?.Start.Y),L(visible?.End.X),L(visible?.End.Y)];
        yield return new("Member Drawing Length","Centered line display only. Physical spans, bearings, material quantities and piece identities are unchanged.",
            ["Plan","Mark","Kind","Drawn percent","Physical reference length","Visible start X","Visible start Y","Visible end X","Visible end Y"],
            p.Joists.Where(j=>j.DrawnLengthPercent is not null).Select(j=>Row(j.PlanId,j.PieceMark,"Joist",j.DrawnLengthPercent,j.Definition.ReferenceLength,j.Placement is null?null:MemberDrawing.Joist(j,p.Supports)))
            .Concat(p.Supports.Where(s=>s.DrawnLengthPercent is not null).Select(s=>Row(s.PlanId,s.Name,"Joist girder",s.DrawnLengthPercent,GirderDetailing.Span(s),BeamWorkflows.DrawnSegment(s))))){NumericColumns=[3]};
    }
}
