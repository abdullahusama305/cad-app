using System.Globalization;
using System.Xml.Linq;
using JoistDetailer.Core;

namespace JoistDetailer.Export;

/// <summary>Entered deck lists can be exported independently of joist marking.</summary>
public static class ExcelDeckScheduleExporter
{
    private static readonly XNamespace S="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    public static void Save(string path,ProjectSnapshot project)
    {
        project.Validate();var schedule=project.DeckSchedule??throw new ArgumentException("Enter a deck schedule before exporting.");
        var styles=XDocument.Parse(ExcelPrintBom.Styles(ExcelBomExporter.BaseStyles));
        var fonts=styles.Root!.Element(S+"fonts")!;var fontId=fonts.Elements().Count();
        var redFont=new XElement(fonts.Elements().First());redFont.Elements(S+"color").Remove();redFont.Add(new XElement(S+"color",new XAttribute("rgb","FFB91C1C")));fonts.Add(redFont);fonts.SetAttributeValue("count",fontId+1);
        var formats=styles.Root.Element(S+"cellXfs")!;var redStyle=formats.Elements().Count();var red=new XElement(formats.Elements().ElementAt(4));red.SetAttributeValue("fontId",fontId);red.SetAttributeValue("applyFont",1);formats.Add(red);formats.SetAttributeValue("count",redStyle+1);
        var sheets=schedule.Pages.Select((page,i)=>(Name:"Deck "+(i+1)+(page.IsExtra?" Extra":""),Xml:PageXml(project,schedule,page,i,redStyle))).ToList();
        sheets.AddRange(ExcelReviewSheets.DeckSheets(project).Select(s=>(s.Name,ExcelReviewSheets.Xml(s))));
        ExcelListExporter.SaveSheets(path,sheets,schedule.Pages.Length,8,styles.ToString());
    }
    private static string PageXml(ProjectSnapshot project,DeckSchedule schedule,DeckSchedulePage page,int index,int redStyle)
    {
        var data=new XElement(S+"sheetData");var row=0;var ordinary=page.IsExtra?redStyle:4;
        string N(decimal v)=>v.ToString(CultureInfo.InvariantCulture);
        void Row(int style,params object?[] values)
        {
            var number=++row;var cells=new XElement(S+"row",new XAttribute("r",number),new XAttribute("ht",30),new XAttribute("customHeight",1));
            for(var i=0;i<values.Length;i++)
            {
                var value=values[i];var text=value switch {decimal d=>N(d),int n=>n.ToString(CultureInfo.InvariantCulture),_=>value?.ToString()??""};
                var cell=new XElement(S+"c",new XAttribute("r",((char)('A'+i)).ToString()+number),new XAttribute("s",style));
                if(value is int or decimal && text.Where(char.IsDigit).SkipWhile(c=>c=='0').Count()<=15)cell.Add(new XElement(S+"v",text));
                else{cell.SetAttributeValue("t","inlineStr");cell.Add(new XElement(S+"is",new XElement(S+"t",text)));}cells.Add(cell);
            }
            data.Add(cells);
        }
        Row(3,project.ProjectName+" — DECK BUNDLE LIST"+(page.IsExtra?" — EXTRA BUNDLES":""));
        Row(ordinary,"Supplier",page.Supplier,"Product",page.Product,"Division",page.Division,"Page "+(index+1)+" of "+schedule.Pages.Length);
        Row(ordinary,"Width (in)",page.Width.Inches,"Weight (psf)",page.WeightPsf is {} weight?weight:"Unknown","Ventilation",page.Ventilation);
        Row(ordinary,"Domestic",page.DomesticMaterial,"UL",page.UnderwritersLaboratories,"FM",page.FactoryMutual,"Last Shop Order: "+schedule.LastShopOrder);
        Row(ordinary,"Revision",page.Revision,"Date",page.RevisionDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),"Prefix",page.Prefix);
        Row(ordinary,"Screws 10",schedule.Fasteners.Screws10,"Screws 12",schedule.Fasteners.Screws12,"Washers",schedule.Fasteners.Washers,"Sump pans",schedule.Fasteners.SumpPans);
        Row(ordinary,"Entered material schedule. Squares = width × length × quantity / 14,400. No layout, capacity or fastener design.");
        Row(3,"Bundle","Mark","Qty","Length (ft/in)","Length (in)","Squares (exact)","Square feet (exact)","Weight (lb)");
        foreach(var b in page.Bundles)Row(ordinary,b.BundleNumber,b.Mark,b.Quantity,b.Length.ToArchitecturalExact(),b.Length.Inches,b.Squares(page.Width),b.AreaSquareFeet(page.Width),page.WeightPsf is {} w?w*b.AreaSquareFeet(page.Width):"Unknown");
        Row(ordinary,"TOTAL","",page.Bundles.Sum(b=>b.Quantity),"","",page.Squares,page.AreaSquareFeet,page.WeightPounds is {} pounds?pounds:"Unknown");
        Row(ordinary);Row(3,"ACCESSORIES — entered dimensions; blank means unknown");var accessoriesHeadingRow=row;
        Row(3,"Mark","Type","Qty","Length","A","B","C","Angle °","Gauge","Req #");
        foreach(var a in page.Accessories)Row(ordinary,a.Mark,a.Type,a.Quantity,a.Length?.ToArchitecturalExact(),a.A?.ToArchitecturalExact(),a.B?.ToArchitecturalExact(),a.C?.ToArchitecturalExact(),a.AngleDegrees,a.Gauge,a.RequisitionNumber);
        foreach(var (note,n) in page.Notes.Select((text,i)=>(text,i+1)))Row(ordinary,"General note "+n,note);
        var sheet=new XElement(S+"worksheet",new XElement(S+"sheetViews",new XElement(S+"sheetView",new XAttribute("workbookViewId",0),new XElement(S+"pane",new XAttribute("ySplit",8),new XAttribute("topLeftCell","A9"),new XAttribute("state","frozen")))),
            new XElement(S+"cols",Enumerable.Range(1,10).Select(i=>new XElement(S+"col",new XAttribute("min",i),new XAttribute("max",i),new XAttribute("width",i is 2 or 4?28:19),new XAttribute("customWidth",1)))),data,
            new XElement(S+"mergeCells",new XAttribute("count",3),new XElement(S+"mergeCell",new XAttribute("ref","A1:J1")),new XElement(S+"mergeCell",new XAttribute("ref","A7:J7")),new XElement(S+"mergeCell",new XAttribute("ref",$"A{accessoriesHeadingRow}:J{accessoriesHeadingRow}"))),
            new XElement(S+"pageMargins",new XAttribute("left",.25),new XAttribute("right",.25),new XAttribute("top",.35),new XAttribute("bottom",.35),new XAttribute("header",.1),new XAttribute("footer",.1)),
            new XElement(S+"pageSetup",new XAttribute("orientation","landscape"),new XAttribute("paperSize",5),new XAttribute("fitToWidth",1),new XAttribute("fitToHeight",0)));
        return sheet.ToString();
    }
}
