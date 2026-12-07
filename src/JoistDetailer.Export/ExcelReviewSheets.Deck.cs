using System.Globalization;
using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    internal static IEnumerable<Sheet> DeckSheets(ProjectSnapshot p)
    {
        if(p.DeckSchedule is not {} deck)yield break;
        yield return new("Deck Pages","Entered deck schedule; no capacity, layout or fastener design",["Page","Supplier","Product","Division","Width","Weight psf","Ventilation","Domestic","UL","FM","Extra page","Revision","Revision date","Prefix","Squares (exact)","Weight lb (entered psf)","Last Shop Order","Screws 10","Screws 12","Washers","Sump pans","General notes"],
            deck.Pages.Select((page,i)=>new[]{(i+1).ToString(CultureInfo.InvariantCulture),page.Supplier,page.Product,page.Division,L(page.Width),N(page.WeightPsf),page.Ventilation.ToString(),page.DomesticMaterial.ToString(),page.UnderwritersLaboratories.ToString(),page.FactoryMutual.ToString(),page.IsExtra.ToString(),page.Revision,page.RevisionDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)??"",page.Prefix,N(page.Squares),N(page.WeightPounds),deck.LastShopOrder.ToString(),deck.Fasteners.Screws10.ToString(CultureInfo.InvariantCulture),deck.Fasteners.Screws12.ToString(CultureInfo.InvariantCulture),deck.Fasteners.Washers.ToString(CultureInfo.InvariantCulture),deck.Fasteners.SumpPans.ToString(CultureInfo.InvariantCulture),string.Join(" | ",page.Notes)})){NumericColumns=[0,5,14,15,17,18,19,20]};
        yield return new("Deck Bundles","Entered quantities; squares = width × length × quantity / 14,400",["Page","Supplier","Product","Division","Bundle","Mark","Quantity","Length","Length inches","Width inches","Squares (exact)","Square feet (exact)","Weight lb","Extra","Bundle ID"],
            deck.Pages.SelectMany((page,i)=>page.Bundles.Select(b=>new[]{(i+1).ToString(CultureInfo.InvariantCulture),page.Supplier,page.Product,page.Division,b.BundleNumber,b.Mark,b.Quantity.ToString(CultureInfo.InvariantCulture),L(b.Length),N(b.Length.Inches),N(page.Width.Inches),N(b.Squares(page.Width)),N(b.AreaSquareFeet(page.Width)),N(page.WeightPsf is {} weight?weight*b.AreaSquareFeet(page.Width):null),page.IsExtra.ToString(),b.Id.ToString()}))){NumericColumns=[0,6,8,9,10,11,12]};
        yield return new("Deck Accessories","Entered accessory takeoff; no automatic sizing or fastener calculation",["Page","Division","Mark","Type","Quantity","Length","A","B","C","Angle degrees","Gauge","Req #","ID"],deck.Pages.SelectMany((page,i)=>page.Accessories.Select(a=>new[]{(i+1).ToString(CultureInfo.InvariantCulture),page.Division,a.Mark,a.Type,a.Quantity.ToString(CultureInfo.InvariantCulture),L(a.Length),L(a.A),L(a.B),L(a.C),N(a.AngleDegrees),a.Gauge,a.RequisitionNumber,a.Id.ToString()}))){NumericColumns=[0,4,9]};
    }
}
