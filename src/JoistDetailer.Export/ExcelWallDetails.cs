using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> WallSheets(ProjectSnapshot p)
    {
        var walls=p.Supports.Where(s=>s.WallDetail is not null).ToArray();if(walls.Length==0)yield break;
        yield return new("Wall Elevations","Entered top and bottom elevations; blanks are unknown. No wall sizing or strength check.",
            ["Plan","Wall","Thickness","Centerline length","Top absolute","Bottom absolute","Top level","Top offset","Bottom level","Bottom offset","Independent top ends","Right top elevation","Right top level","Right top offset"],
            walls.Select(s=>{var d=s.WallDetail!;return new[]{s.PlanId,s.Name,L(s.Thickness),L(CurvedSupports.Length(s)),L(d.Top(p)),L(d.Bottom(p)),d.TopLevelReference is {} t?p.Plans.Single(x=>x.Id==t.PlanId).Name:"",L(d.TopLevelReference?.Offset),d.BottomLevelReference is {} b?p.Plans.Single(x=>x.Id==b.PlanId).Name:"",L(d.BottomLevelReference?.Offset),d.IndependentTopEnds.ToString(),L(d.Top(p,true)),d.RightTopLevelReference is {} r?p.Plans.Single(x=>x.Id==r.PlanId).Name:"",L(d.RightTopLevelReference?.Offset)};}));
    }
}
