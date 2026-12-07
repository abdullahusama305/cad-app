using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> BridgingDetailSheets(ProjectSnapshot p)
    {
        if(!p.Annotations.Any(a=>a.BridgingDetail is not null))yield break;
        yield return new("Bridging Properties","Entered detailing values; no connection sizing, cut allowance or procurement calculation",
            ["Plan","Tag","Original spacing(s)","Grouping spacing","Paint","Special paint","Entered length","Extra %","Imposed marks","Top mark","Bottom mark","Imposed attachments","Left type","Left mark","Left depth","Right type","Right mark","Right depth","Difference in top","Library mark at selection","Library material at selection"],
            p.Annotations.Where(a=>a.BridgingDetail is not null).Select(a=>{var d=a.BridgingDetail!;var r=BridgingDetails.Resolve(p,a);return new[]{a.Plan,a.Text,string.Join("; ",r.OriginalSpacings.Select(x=>L(x))),L(r.GroupingSpacing),d.Paint,d.SpecialPaint,L(d.MaterialLength),N(d.ExtraPercent),d.ImposedMarks.ToString(),r.TopMark,r.BottomMark,d.ImposedAttachments.ToString(),r.Left.Type,r.Left.Mark,L(r.Left.Depth),r.Right.Type,r.Right.Mark,L(r.Right.Depth),L(r.DifferenceInTop),d.MaterialLibraryMark,d.MaterialLibrarySection};}));
    }
    private static IEnumerable<Sheet> BridgingMaterialSheets(ProjectSnapshot p)
    {
        if(p.BridgingMaterialLibrary is not {} library)yield break;
        yield return new("Bridging Material Library","Project material list; entered stock length and extra percentage, no capacities or procurement calculation",
            ["Mark","Material","Description","Stock length","Extra %"],library.Materials.Select(m=>new[]{m.Mark,m.Material,m.Description,L(m.StockLength),N(m.ExtraPercent)}));
    }
}
