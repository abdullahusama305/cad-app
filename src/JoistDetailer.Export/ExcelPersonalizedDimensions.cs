using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> PersonalizedDimensionSheets(ProjectSnapshot p)
    {
        if(!p.Annotations.Any(a=>a.PersonalizedOffset is not null))yield break;
        yield return new("Personalized Dimensions","Entered dimensions; text is a literal annotation and does not calculate spacing or member quantities",
            ["Plan","Reference","Top text","Bottom text","Entered distance","Side","Station X","Station Y"],
            p.Annotations.Where(a=>a.PersonalizedOffset is not null).Select(a=>new[]{a.Plan,LinkedDimensions.Resolve(p,a.Plan,a.DimensionLineReferences.Single()).Name,a.PersonalizedOffset!.TopText,a.PersonalizedOffset.BottomText,L(a.PersonalizedOffset.Distance),a.PersonalizedOffset.Right?"Right (clockwise)":"Left (counterclockwise)",L(a.Start.X),L(a.Start.Y)}));
    }
}
