using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum DeckVentilation { Unspecified, Vented, NonVented }
public sealed record DeckBundle(Guid Id,string BundleNumber,string Mark,int Quantity,Length Length)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SourceZoneId {get;init;}
    public decimal AreaSquareFeet(Length width)=>width.Inches*Length.Inches*Quantity/144m;
    public decimal Squares(Length width)=>AreaSquareFeet(width)/100m;
}
public sealed record DeckAccessory(Guid Id,string Mark,string Type,int Quantity)
{
    public Length? Length {get;init;}
    public Length? A {get;init;}
    public Length? B {get;init;}
    public Length? C {get;init;}
    public decimal? AngleDegrees {get;init;}
    public string Gauge {get;init;}="";
    public string RequisitionNumber {get;init;}="";
}
public sealed record DeckFasteners(int Screws10=0,int Screws12=0,int Washers=0,int SumpPans=0);
public sealed record DeckSchedulePage(Guid Id,string Supplier,string Product,string Division,Length Width,
    ImmutableArray<DeckBundle> Bundles,ImmutableArray<DeckAccessory> Accessories)
{
    public decimal? WeightPsf {get;init;}
    public DeckVentilation Ventilation {get;init;}
    public bool DomesticMaterial {get;init;}
    public bool UnderwritersLaboratories {get;init;}
    public bool FactoryMutual {get;init;}
    public ImmutableArray<string> Notes {get;init;}=[];
    public bool IsExtra {get;init;}
    public string Revision {get;init;}="";
    public DateOnly? RevisionDate {get;init;}
    public string Prefix {get;init;}="";
    public decimal AreaSquareFeet=>Bundles.Sum(b=>b.AreaSquareFeet(Width));
    public decimal Squares=>AreaSquareFeet/100m;
    public decimal? WeightPounds=>WeightPsf is {} weight?weight*AreaSquareFeet:null;
}
public sealed record DeckSchedule(ImmutableArray<DeckSchedulePage> Pages)
{
    public DeckFasteners Fasteners {get;init;}=new();
    public bool LastShopOrder {get;init;}
}
public static class DeckSchedules
{
    public static (DeckSchedulePage Page,DeckBundle Bundle)? FindBundle(ProjectSnapshot p,Guid id)
    {
        foreach(var page in p.DeckSchedule?.Pages??[])foreach(var bundle in page.Bundles)if(bundle.Id==id)return(page,bundle);return null;
    }
    public static void Validate(DeckSchedule? schedule,HashSet<Guid>? occupiedIds=null)
    {
        if(schedule is null)return;var ids=occupiedIds??[];
        if(schedule.Pages.IsDefaultOrEmpty||schedule.Pages.Length>200)throw new ArgumentException("A deck schedule needs 1–200 supplier/product/division pages.");
        ArgumentNullException.ThrowIfNull(schedule.Fasteners);
        if(new[]{schedule.Fasteners.Screws10,schedule.Fasteners.Screws12,schedule.Fasteners.Washers,schedule.Fasteners.SumpPans}.Any(q=>q is <0 or >100000000))throw new ArgumentException("Deck fastener counts must be nonnegative whole numbers up to 100,000,000.");
        var groups=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Id(Guid id){if(id==Guid.Empty||!ids.Add(id))throw new ArgumentException("Deck pages, bundles and accessories need unique nonempty IDs.");}
        void Text(string value,string label,bool required=false,int max=200){if(value is null||value.Length>max||value.Any(c=>char.IsControl(c)&&c is not ('\r' or '\n' or '\t'))||required&&string.IsNullOrWhiteSpace(value))throw new ArgumentException($"Enter a valid {label} ({max} characters maximum).");}
        foreach(var page in schedule.Pages)
        {
            ArgumentNullException.ThrowIfNull(page);Id(page.Id);Text(page.Supplier,"supplier",true);Text(page.Product,"product",true);Text(page.Division,"division",true);Text(page.Revision,"revision");Text(page.Prefix,"prefix");
            if(!groups.Add(page.Supplier.Trim()+"\0"+page.Product.Trim()+"\0"+page.Division.Trim()+"\0"+page.IsExtra))throw new ArgumentException("Use one regular and one extra page for each supplier/product/division group.");
            if(page.Width.Inches is <=0 or >1000||page.WeightPsf is <0 or >1000||!Enum.IsDefined(page.Ventilation))throw new ArgumentException("Deck width must be positive (up to 1,000 inches); entered weight must be 0–1,000 psf or unknown.");
            if(page.Bundles.IsDefault||page.Accessories.IsDefault||page.Bundles.Length>2000||page.Accessories.Length>20||page.Bundles.IsEmpty&&page.Accessories.IsEmpty)throw new ArgumentException("A deck page needs bundle/accessory rows, at most 2,000 bundles and 20 accessories.");
            if(page.Notes.IsDefault||page.Notes.Length>5)throw new ArgumentException("Use up to five deck general notes.");foreach(var note in page.Notes)Text(note,"deck note",false,2000);
            var marks=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var row in page.Bundles)
            {ArgumentNullException.ThrowIfNull(row);Id(row.Id);Text(row.BundleNumber,"bundle number",true);Text(row.Mark,"deck mark",true);if(!marks.Add(row.Mark.Trim()))throw new ArgumentException("Deck marks must be distinct within a page.");if(row.Quantity is <=0 or >1000000||row.Length.Inches is <=0 or >100000)throw new ArgumentException("Deck bundle quantity and length must be positive and within the supported limits.");}
            var accessories=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var row in page.Accessories)
            {ArgumentNullException.ThrowIfNull(row);Id(row.Id);Text(row.Mark,"accessory mark",true);Text(row.Type,"accessory type",true);Text(row.Gauge,"accessory gauge");Text(row.RequisitionNumber,"requisition number");if(!accessories.Add(row.Mark.Trim()))throw new ArgumentException("Accessory marks must be distinct within a page.");if(row.Quantity is <=0 or >1000000||new[]{row.Length,row.A,row.B,row.C}.Any(v=>v is {Inches:<0 or >100000})||row.AngleDegrees is <-360 or >360)throw new ArgumentException("Accessory quantities must be positive; entered dimensions nonnegative; angle within ±360°.");}
        }
    }
}
