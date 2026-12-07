using System.Collections.Immutable;
using System.IO.Compression;
using System.Xml.Linq;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class DeckBundleOverrideSpecs
{
    private static readonly DeckZoneBundleProperties Alternate=new("Entered second supplier","Entered second product","02",true,"18");
    private static ProjectWorkspace New()
    {
        var w=ProjectWorkspace.FromSample(new ProjectSnapshot(1,"Bundle override study",[]){Plans=[new(Guid.NewGuid(),"Roof","Roof","D1","")]});
        var data=DeckZoneSpecs.Rectangle() with {BundleAssignments=[new("2",["0:0","1:0"])]};
        w.ApplyDetailing(w.PreviewDeckZone(w.Project,DeckZones.Create("Roof","Zone",data)));return w;
    }
    private static DrawingAnnotation Zone(ProjectWorkspace w)=>w.Project.Annotations.Single(a=>a.Kind==AnnotationKind.DeckZone);
    private static DetailingPreview Preview(ProjectWorkspace w,DeckZoneBundleProperties? properties)
    {
        var zone=Zone(w);var data=zone.DeckZone!;
        return w.PreviewDeckZone(w.Project,zone with {DeckZone=data with {BundleAssignments=data.BundleAssignments.SetItem(0,data.BundleAssignments[0] with {Properties=properties})}});
    }
    private static DeckBundle[] Rows(ProjectSnapshot p)=>(p.DeckSchedule?.Pages??[]).SelectMany(x=>x.Bundles).ToArray();

    internal static void Run(Action<string,Action> test)
    {
        test("deck bundle overrides partition schedule pages without changing takeoff quantities or geometry",()=>
        {
            var w=New();var original=DeckZones.Layout(Zone(w).DeckZone!);var area=w.Project.DeckSchedule!.Pages.Sum(p=>p.AreaSquareFeet);
            var before=ProjectStorage.Serialize(w.Project);var preview=Preview(w,Alternate);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);
            Eq(2,w.Project.DeckSchedule!.Pages.Length);var page=w.Project.DeckSchedule.Pages.Single(p=>p.Product==Alternate.Product);
            Eq(Alternate.Supplier,page.Supplier);Eq("02",page.Division);Eq(2,page.Bundles.Single().Quantity);Eq(2,Rows(w.Project).Single(b=>b.BundleNumber=="1").Quantity);
            Eq(area,w.Project.DeckSchedule.Pages.Sum(p=>p.AreaSquareFeet));Eq(string.Join(";",original.Sheets),string.Join(";",DeckZones.Layout(Zone(w).DeckZone!).Sheets));Eq(null,page.WeightPsf);
        });
        test("deck override inheritance follows zone edits while explicit bundle properties remain fixed",()=>
        {
            var w=New();w.ApplyDetailing(Preview(w,new(Product:"Fixed product")));var z=Zone(w);var d=z.DeckZone!;
            w.ApplyDetailing(w.PreviewDeckZone(w.Project,z with {DeckZone=d with {Preferences=d.Preferences with {Supplier="Updated supplier",Product="Updated inherited product",Division="05"}}}));
            Eq(2,w.Project.DeckSchedule!.Pages.Length);Eq(true,w.Project.DeckSchedule.Pages.All(p=>p.Supplier=="Updated supplier"&&p.Division=="05"));
            Eq("Fixed product",DeckSchedules.FindBundle(w.Project,Rows(w.Project).Single(b=>b.BundleNumber=="2").Id)!.Value.Page.Product);
            Eq("Updated inherited product",DeckSchedules.FindBundle(w.Project,Rows(w.Project).Single(b=>b.BundleNumber=="1").Id)!.Value.Page.Product);
        });
        test("deck bundle page transfer preserves row links and resolves destination mark collisions",()=>
        {
            var w=New();var row=Rows(w.Project).Single(b=>b.BundleNumber=="2");var manual=new DeckBundle(Guid.NewGuid(),"Manual",row.Mark,1,new(96));
            var destination=new DeckSchedulePage(Guid.NewGuid(),Alternate.Supplier!,Alternate.Product!,Alternate.Division!,new(36),[manual],[]);
            w.ReplaceDeckSchedule(w.Project.DeckSchedule! with {Pages=w.Project.DeckSchedule!.Pages.Add(destination)});
            var label=new DrawingAnnotation(Guid.NewGuid(),"Roof",AnnotationKind.ManualDeckLabel,new(new(300),new(50)),default,"","",1,null,[]){DeckLabel=new("old",new(1),1,"",""){BundleId=row.Id}};w.AddAnnotation(label);
            var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(Preview(w,Alternate));var moved=DeckSchedules.FindBundle(w.Project,row.Id)!.Value;
            Eq(destination.Id,moved.Page.Id);Eq(manual,moved.Page.Bundles.Single(b=>b.Id==manual.Id));Eq(false,moved.Bundle.Mark==manual.Mark);Eq(2,moved.Page.Bundles.Select(b=>b.Mark).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Eq(row.Id,w.Project.Annotations.Single(a=>a.Id==label.Id).DeckLabel!.BundleId);Eq(Alternate.Product,DeckLabels.Resolve(w.Project,w.Project.Annotations.Single(a=>a.Id==label.Id).DeckLabel!).DeckType);
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(row.Id,Rows(w.Project).Single(b=>b.SourceZoneId==Zone(w).Id&&b.BundleNumber=="2").Id);
        });
        test("clearing deck bundle overrides merges matching pages and retains generated row identities",()=>
        {
            var w=New();var ids=Rows(w.Project).Select(b=>b.Id).ToHashSet();w.ApplyDetailing(Preview(w,Alternate));w.ApplyDetailing(Preview(w,null));
            Eq(1,w.Project.DeckSchedule!.Pages.Length);Eq(true,ids.SetEquals(Rows(w.Project).Select(b=>b.Id)));Eq(2,Rows(w.Project).Select(b=>b.Mark).Distinct(StringComparer.OrdinalIgnoreCase).Count());Eq(4,Rows(w.Project).Sum(b=>b.Quantity));
        });
        test("deck bundle destination material mismatch and invalid override reject atomically",()=>
        {
            var w=New();var manual=new DeckBundle(Guid.NewGuid(),"Manual","M1",1,new(96));var conflict=new DeckSchedulePage(Guid.NewGuid(),Alternate.Supplier!,Alternate.Product!,Alternate.Division!,new(24),[manual],[]);
            w.ReplaceDeckSchedule(w.Project.DeckSchedule! with {Pages=w.Project.DeckSchedule!.Pages.Add(conflict)});var before=ProjectStorage.Serialize(w.Project);
            Throws(()=>Preview(w,Alternate));Throws(()=>Preview(w,new(Product:"")));Throws(()=>Preview(w,new(ShowGauge:true,Gauge:"")));Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("deck default bundle override consistently applies to selected and remaining sheets with that number",()=>
        {
            var w=New();var z=Zone(w);var d=z.DeckZone! with {BundleAssignments=[]};
            d=DeckZoneInteractions.Assign(d,["0:0"],d.DefaultBundleNumber,true,"20",Alternate);
            w.ApplyDetailing(w.PreviewDeckZone(w.Project,z with {DeckZone=d}));Eq(1,w.Project.DeckSchedule!.Pages.Length);Eq(Alternate.Product,w.Project.DeckSchedule.Pages[0].Product);Eq(4,Rows(w.Project).Single().Quantity);
            Eq("20",DeckZoneInteractions.Properties(d,d.DefaultBundleNumber).Gauge);Eq(true,DeckZones.Geometry(w.Project,Zone(w)).Labels.Single().Text.Contains("20 GA"));
        });
        test("deck case-variant default bundle assignments retain one group and stable IDs across regeneration",()=>
        {
            var w=New();var z=Zone(w);var d=z.DeckZone! with {DefaultBundleNumber="A",BundleAssignments=[]};
            d=DeckZoneInteractions.Assign(d,["0:0"]," a ",true,"18",Alternate);Eq("A",d.BundleAssignments.Single().BundleNumber);
            // Older persisted casing is normalized at layout time as well as at interactive assignment.
            d=d with {BundleAssignments=[d.BundleAssignments[0] with {BundleNumber="a"}]};
            w.ApplyDetailing(w.PreviewDeckZone(w.Project,z with {DeckZone=d}));var row=Rows(w.Project).Single();Eq("A",row.BundleNumber);Eq(4,row.Quantity);
            for(var i=0;i<2;i++){z=Zone(w);w.ApplyDetailing(w.PreviewDeckZone(w.Project,z with {DeckZone=z.DeckZone! with {ShowGridLines=!z.DeckZone.ShowGridLines}}));Eq(row.Id,Rows(w.Project).Single().Id);}
            Throws(()=>DeckZones.Layout(d with {DefaultBundleNumber=" A "}));Throws(()=>DeckZones.Layout(d with {BundleAssignments=[d.BundleAssignments[0] with {BundleNumber=" a "}]}));
        });
        test("deck bundle overrides survive storage plan copy and cross-project clipboard with matching pages",()=>
        {
            var w=New();w.ApplyDetailing(Preview(w,Alternate));var serialized=ProjectStorage.Serialize(w.Project);Eq(serialized,ProjectStorage.Serialize(ProjectStorage.Deserialize(serialized)));
            var copy=w.PreviewCopyPlan("Roof","Copy").Result;Eq(8,Rows(copy).Sum(b=>b.Quantity));Eq(2,copy.DeckSchedule!.Pages.Length);Eq(Alternate,copy.Annotations.Single(a=>a.Plan=="Copy"&&a.DeckZone is not null).DeckZone!.BundleAssignments[0].Properties);
            var packet=SelectionClipboard.Decode(SelectionClipboard.Encode(SelectionClipboard.Capture(w.Project,[Zone(w).Id],"Roof")));var target=ProjectWorkspace.FromSample(new ProjectSnapshot(1,"Paste target",[]));
            target.ApplyDetailing(target.PreviewClipboardPaste(packet,"Pasted",new(new(500),new(200))));Eq(2,target.Project.DeckSchedule!.Pages.Length);Eq(4,Rows(target.Project).Sum(b=>b.Quantity));Eq(Alternate,target.Project.Annotations.Single().DeckZone!.BundleAssignments[0].Properties);
        });
        test("deck override labels and exported schedule contain each bundle's entered material values",()=>
        {
            var w=New();w.ApplyDetailing(Preview(w,Alternate));var labels=DeckZones.Geometry(w.Project,Zone(w)).Labels;Eq(1,labels.Count(l=>l.Text.Contains("18 GA")));Eq(2,labels.Length);
            var directory=Path.Combine(Path.GetTempPath(),"deck-override-"+Guid.NewGuid());Directory.CreateDirectory(directory);
            try
            {
                var path=Path.Combine(directory,"bundles.xlsx");ExcelDeckScheduleExporter.Save(path,w.Project);using var zip=ZipFile.OpenRead(path);
                var values=zip.Entries.Where(e=>e.FullName.StartsWith("xl/worksheets/sheet",StringComparison.Ordinal)&&e.FullName.EndsWith(".xml",StringComparison.Ordinal)).SelectMany(e=>{using var stream=e.Open();return XDocument.Load(stream).Descendants().Where(x=>x.Name.LocalName=="t").Select(x=>x.Value).ToArray();}).ToArray();
                Eq(true,values.Contains(Alternate.Supplier!));Eq(true,values.Contains(Alternate.Product!));Eq(true,values.Contains("02"));Eq(true,values.Contains(Zone(w).DeckZone!.Preferences.Product));
                var auditPath=Path.Combine(directory,"audit.xlsx");ExcelBomExporter.Save(auditPath,w.Project);using var audit=ZipFile.OpenRead(auditPath);
                XDocument Sheet(string name)
                {
                    using var bookStream=audit.GetEntry("xl/workbook.xml")!.Open();var names=XDocument.Load(bookStream).Descendants().Where(e=>e.Name.LocalName=="sheet").Select(e=>e.Attribute("name")!.Value).ToArray();
                    using var sheetStream=audit.GetEntry("xl/worksheets/sheet"+(Array.IndexOf(names,name)+1)+".xml")!.Open();return XDocument.Load(sheetStream);
                }
                var sheetRows=Sheet("Deck Zone Sheets").Descendants().Where(e=>e.Name.LocalName=="row").Skip(2).Select(r=>r.Descendants().Where(e=>e.Name.LocalName=="t").Select(e=>e.Value).ToArray()).ToArray();
                Eq(4,sheetRows.Length);Eq(2,sheetRows.Count(r=>r[4]=="2"&&r[11]==Alternate.Supplier&&r[12]==Alternate.Product&&r[13]=="02"&&r[14]=="True"&&r[15]=="18"));
                Eq(2,sheetRows.Count(r=>r[4]=="1"&&r[11]==Zone(w).DeckZone!.Preferences.Supplier&&r[14]=="False"&&r[15]==""));
                var zoneRow=Sheet("Deck Zones").Descendants().Single(e=>e.Name.LocalName=="row"&&e.Attribute("r")?.Value=="3").Descendants().Where(e=>e.Name.LocalName=="t").Select(e=>e.Value).ToArray();
                using var raw=System.Text.Json.JsonDocument.Parse(zoneRow[27]);var property=raw.RootElement[0].GetProperty("Properties");Eq(Alternate.Product,property.GetProperty("Product").GetString());Eq("18",property.GetProperty("Gauge").GetString());
            }
            finally {Directory.Delete(directory,true);}
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
}
