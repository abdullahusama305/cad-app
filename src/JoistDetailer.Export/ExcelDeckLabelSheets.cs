using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> DeckLabelSheets(ProjectSnapshot p)
    {
        if(!p.Annotations.Any(a=>a.Kind==AnnotationKind.ManualDeckLabel))yield break;
        yield return new("Manual Deck Labels","Labels are drafting instances; quantities come from the deck schedule only",["ID","Plan","Bundle link ID","Deck type","Length","Quantity","Bundle","Mark","Abbreviation","Show gage","Gage","Visible","Rotation","Text height","Current text"],p.Annotations.Where(a=>a.Kind==AnnotationKind.ManualDeckLabel).Select(a=>{var d=DeckLabels.Resolve(p,a.DeckLabel!);return new[]{a.Id.ToString(),a.Plan,d.BundleId?.ToString()??"",d.DeckType,L(d.Length),d.Quantity.ToString(),d.BundleNumber,d.Mark,d.UseAtAbbreviation?"@":"PCS",d.ShowGauge.ToString(),d.Gauge,d.Visible.ToString(),N(a.TextRotationDegrees),L(a.DetailTextHeight),DeckLabels.Text(p,d)};}));
    }
}
