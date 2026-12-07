using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;
namespace JoistDetailer.Export;

/// <summary>Editable native table geometry for entered deck schedules, separate from roof layout/design.</summary>
public static class DwgDeckScheduleExporter
{
    public static ProjectSnapshot Drawing(ProjectSnapshot project,Guid pageId)
    {
        project.Validate();var schedule=project.DeckSchedule??throw new ArgumentException("The project has no entered deck schedule.");var page=schedule.Pages.Single(p=>p.Id==pageId);var number=schedule.Pages.IndexOf(page)+1;var plan="Deck schedule "+number;var annotations=ImmutableArray.CreateBuilder<DrawingAnnotation>();var y=0m;const decimal width=1900m;
        void Text(string text,decimal x,decimal yy,decimal height=12)=>annotations.Add(new(Guid.NewGuid(),plan,AnnotationKind.Note,new(new(x),new(yy)),default,text,"",1,null,[]){TextStyle=new(){Height=new(height)}});
        void Line(decimal x1,decimal y1,decimal x2,decimal y2)=>annotations.Add(DraftPrimitives.Create(plan,AnnotationKind.DraftLine,new(new(x1),new(y1)),new(new(x2),new(y2))));
        void Row(string[] fields,decimal[] widths)
        {
            var max=fields.Max(s=>(int)Math.Ceiling(s.Length/40d));var height=Math.Max(34,Math.Min(130,max*19+12));var x=0m;Line(0,y,width,y);
            for(var i=0;i<fields.Length;i++){Text(fields[i].Length==0?"—":fields[i],x+5,y-8);Line(x,y,x,y-height);x+=widths[i];}Line(width,y,width,y-height);y-=height;Line(0,y,width,y);
        }
        Text(project.ProjectName+" — DECK BUNDLE LIST"+(page.IsExtra?" — EXTRA BUNDLES":""),0,y,18);y-=35;
        Text($"{page.Supplier} | {page.Product} | Division {page.Division} | Page {number} of {schedule.Pages.Length}",0,y);y-=28;
        Text($"Width {page.Width.ToArchitecturalExact()} | Weight {(page.WeightPsf?.ToString(CultureInfo.InvariantCulture)??"unknown")} psf | {page.Ventilation} | Domestic {page.DomesticMaterial} | UL {page.UnderwritersLaboratories} | FM {page.FactoryMutual}",0,y);y-=28;
        Text($"Revision {page.Revision} | {page.RevisionDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)??"undated"} | Prefix {page.Prefix} | Last Shop Order {schedule.LastShopOrder}",0,y);y-=28;
        Text("ENTERED MATERIAL SCHEDULE — no deck layout, capacity, fabrication or fastener design is implied.",0,y);y-=40;
        decimal[] sizes=[200,260,150,440,350,500];Row(["Bundle","Mark","Qty","Length","Squares","Weight lb"],sizes);
        foreach(var b in page.Bundles)Row([b.BundleNumber,b.Mark,b.Quantity.ToString(CultureInfo.InvariantCulture),b.Length.ToArchitecturalExact(),b.Squares(page.Width).ToString("0.00",CultureInfo.InvariantCulture),page.WeightPsf is {} weight?(weight*b.AreaSquareFeet(page.Width)).ToString("0.00",CultureInfo.InvariantCulture):"unknown"],sizes);
        Row(["TOTAL","",page.Bundles.Sum(b=>b.Quantity).ToString(CultureInfo.InvariantCulture),"",page.Squares.ToString("0.00",CultureInfo.InvariantCulture),page.WeightPounds?.ToString("0.00",CultureInfo.InvariantCulture)??"unknown"],sizes);y-=35;
        if(!page.Accessories.IsEmpty)
        {
            Text("ACCESSORIES",0,y);y-=30;decimal[] accessories=[130,400,100,250,180,180,180,160,160,160];Row(["Mark","Type","Qty","Length","A","B","C","Angle","Gauge","Req #"],accessories);
            string L(Length? v)=>v?.ToArchitecturalExact()??"unknown";
            foreach(var a in page.Accessories)Row([a.Mark,a.Type,a.Quantity.ToString(CultureInfo.InvariantCulture),L(a.Length),L(a.A),L(a.B),L(a.C),a.AngleDegrees?.ToString(CultureInfo.InvariantCulture)??"",a.Gauge,a.RequisitionNumber],accessories);y-=30;
        }
        Text($"Screws 10: {schedule.Fasteners.Screws10} | Screws 12: {schedule.Fasteners.Screws12} | Washers: {schedule.Fasteners.Washers} | Sump pans: {schedule.Fasteners.SumpPans}",0,y);y-=30;
        foreach(var note in page.Notes.Where(n=>n.Length>0)){Text(note,0,y);y-=Math.Max(30,19*(note.Count(c=>c=='\n')+1));}
        return new(ProjectSnapshot.CurrentSchemaVersion,project.ProjectName,[]){Settings=project.Settings,Information=project.Information,Annotations=annotations.ToImmutable(),Plans=[new(Guid.NewGuid(),plan,"ENTERED DECK BUNDLE LIST",page.Prefix+number,page.Revision)]};
    }
    public static DwgExportReport Save(string path,ProjectSnapshot project,Guid pageId,DwgFileVersion version=DwgFileVersion.AutoCad2018)
    {
        var drawing=Drawing(project,pageId);return DwgExporter.Save(path,drawing,new(drawing.Plans[0].Name,null){Version=version,AllowDraft=true});
    }
}
