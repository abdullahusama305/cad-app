using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> ColumnDetailSheets(ProjectSnapshot p)
    {
        if(!p.Supports.Any(s=>s.ColumnDetail is not null))yield break;
        yield return new("Column Elevations","Recorded vertical top and bottom; linked levels follow project datums. Blank elevations remain unknown.",
            ["Plan","Column","Top elevation","Bottom elevation","Top level","Top offset","Bottom level","Bottom offset"],
            p.Supports.Where(s=>s.ColumnDetail is not null).Select(s=>{var d=s.ColumnDetail!;return new[]{s.PlanId,s.Name,L(d.Top(p)),L(d.Bottom(p)),d.TopLevelReference is {} t?p.Plans.Single(x=>x.Id==t.PlanId).Name:"",L(d.TopLevelReference?.Offset),d.BottomLevelReference is {} b?p.Plans.Single(x=>x.Id==b.PlanId).Name:"",L(d.BottomLevelReference?.Offset)};}));
    }
}
