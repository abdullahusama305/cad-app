using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> GroupBarSheets(ProjectSnapshot p)
    {
        if(!p.Annotations.Any(a=>a.UsePieceMarkBars || !a.GroupBarOffsets.IsEmpty))yield break;
        yield return new("Group Bars","Live adjacent runs; offsets are drawing presentation, not member geometry",
            ["Annotation ID","Plan","Mode","Run","Members","Label","Start X inches","Start Y inches","End X inches","End Y inches","Label X inches","Label Y inches","Offset X inches","Offset Y inches","Text height inches"],
            p.Annotations.Where(a=>a.UseDesignationBars).SelectMany(a=>DesignationBars.Runs(p,a).Select((r,i)=>new[]{a.Id.ToString(),a.Plan,a.UsePieceMarkBars?"Piece marks":a.UseNumericDepth?"Numeric depth":"Designation",(i+1).ToString(System.Globalization.CultureInfo.InvariantCulture),string.Join(",",r.Members),a.Geometry(p).Labels[i].Text,N(r.Start.X.Inches),N(r.Start.Y.Inches),N(r.End.X.Inches),N(r.End.Y.Inches),N(r.Label.X.Inches),N(r.Label.Y.Inches),N(r.Offset.X.Inches),N(r.Offset.Y.Inches),N((a.TextStyle??new()).Height.Inches)}))) {NumericColumns=[3,6,7,8,9,10,11,12,13,14]};
    }
}
