using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> SectionParameterSheets(ProjectSnapshot p)
    {
        var ends=SeatConnections.Ends(p).Where(e=>e.End.SectionParameters is not null).ToArray();
        if(ends.Length>0)yield return new("Section Parameters","Recorded fields only; no inferred cut-length or connection calculation",
            ["Plan","Mark","Member kind","End","Edge","Offset","TH","TH Type","Side","TH2"],
            ends.Select(e=>{var q=e.End.SectionParameters!;return new[]{e.Plan,e.Mark,e.Member,e.Left?"Left":"Right",L(q.Edge),L(q.Offset),L(q.TH),q.THType??"",q.Side??"",L(q.TH2)};}));
        var girders=p.Supports.Where(s=>s.GirderDetail is {} d && (d.LeftSection is not null || d.RightSection is not null)).ToArray();
        if(girders.Length==0)yield break;
        yield return new("Girder Section Assignments","Resolved girder ends; recorded bearing kinds and explicit face distances",
            ["Plan","Support","Mark","End","Library","Revision","Picture","Bearing","Face distance","EXT resolved","BD","Min Clear","SH resolved","BCX resolved","Follow updates","Status"],
            girders.SelectMany(s=>new[]{true,false}.Select(left=>(s,left,a:left?s.GirderDetail!.LeftSection:s.GirderDetail!.RightSection,e:left?s.GirderDetail!.Left:s.GirderDetail!.Right)))
            .Where(row=>row.a is not null).Select(row=>{var a=row.a!;var t=GirderSections.Find(p,a);return new[]{row.s.PlanId,row.s.Name,GirderDetailing.Label(row.s),row.left?"Left":"Right",a.Reference.Name,a.Reference.Revision,t?.ConditionCode??"",a.Bearing.ToString(),L(a.Reference.FaceDistance),L(row.e.TopExtension),L(row.e.BearingDepth),L(row.e.Clearance),L(row.e.SeatHole),L(row.e.BottomChordExtension),a.Follow.ToString(),t is null?"Unresolved":"Resolved"};}));
    }
}
