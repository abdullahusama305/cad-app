using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.IO;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class BridgingMaterialLibrarySpecs
{
    internal static ProjectSnapshot Demo()
    {
        var p=VideoDetailingSpecs.Demo();var library=BridgingMaterials.ObservedDefaults;var row=BridgingMaterials.Apply(p.Annotations[0],library.Materials[0]);
        var w=ProjectWorkspace.FromSample(p with {BridgingMaterialLibrary=library,Annotations=p.Annotations.Replace(p.Annotations[0],row)});w.ApplyMarks(w.PreviewMarks(new()));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("bridging library records five observed material marks stock lengths and extra values",()=>
        {
            var p=new ProjectSnapshot(1,"Materials",[]);var library=BridgingMaterials.For(p);library.Validate();Eq("H2,H3,H4,H6,H5",string.Join(',',library.Materials.Select(m=>m.Mark)));
            Eq(true,library.Materials.All(m=>m.StockLength.Inches==300 && m.ExtraPercent==4));Eq("L 1.25 x .109",library.Materials[0].Material);Eq(true,BridgingMaterials.PlantMaterials.Contains("L 2.50 x .188"));Eq(true,BridgingMaterials.PlantMaterials.Length>100);
        });
        test("bridging library buffered edits and cancellation cannot change saved source",()=>
        {
            var p=Demo();var before=ProjectStorage.Serialize(p);var draft=BridgingMaterialLibraryDraft.From(p);draft.Materials[0].Description="Different entered material";draft.Materials[0].StockLength="24'-6 1/2\"";draft.Materials[0].ExtraPercent="2.5";
            var result=draft.ToLibrary();Eq(new Length(294.5m),result.Materials[0].StockLength);Eq(2.5m,result.Materials[0].ExtraPercent);Eq(before,ProjectStorage.Serialize(p));
            var added=draft.Add(draft.Materials[0].Material);Eq("H2-1",added.Mark);Eq(6,draft.ToLibrary().Materials.Length);
        });
        test("bridging library empty list remains explicit through save with atomic undo redo",()=>
        {
            var w=ProjectWorkspace.FromSample(new ProjectSnapshot(1,"Materials",[]));var before=ProjectStorage.Serialize(w.Project);w.SetBridgingMaterialLibrary(new([]));Eq(0,BridgingMaterials.For(w.Project).Materials.Length);
            var saved=ProjectStorage.Serialize(w.Project);var reopened=ProjectStorage.Deserialize(saved);Eq(25,reopened.SchemaVersion);Eq(0,reopened.BridgingMaterialLibrary!.Materials.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(saved,ProjectStorage.Serialize(w.Project));
        });
        test("bridging library invalid marks lengths and percentages reject without partial edits",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var m=w.Project.BridgingMaterialLibrary!.Materials[0];
            foreach(var bad in new[]{m with {Mark=""},m with {Material="bad\nvalue"},m with {Description=""},m with {StockLength=new(0)},m with {ExtraPercent=-1},m with {ExtraPercent=101}})Throws(()=>w.SetBridgingMaterialLibrary(new([bad])));
            Throws(()=>w.SetBridgingMaterialLibrary(new([m,m with {Mark="h2"}])));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);
        });
        test("bridging material selection copies fixed fabrication inputs without geometry or quantity changes",()=>
        {
            var p=VideoDetailingSpecs.Demo();var row=p.Annotations[0];var material=new BridgingMaterialDefinition("CUSTOM","L custom","Entered fabrication angle",new(288),3.5m);var next=BridgingMaterials.Apply(row,material);
            Eq(row.Start,next.Start);Eq(row.End,next.End);Eq(row.Quantity,next.Quantity);Eq(row.BridgingStations,next.BridgingStations);Eq(row.BridgingDetail!.Paint,next.BridgingDetail!.Paint);Eq(material.Description,next.Material);Eq("CUSTOM",next.BridgingDetail.MaterialLibraryMark);Eq(material.Material,next.BridgingDetail.MaterialLibrarySection);Eq<Length?>(material.StockLength,next.BridgingDetail.MaterialLength);Eq<decimal?>(3.5m,next.BridgingDetail.ExtraPercent);
            Throws(()=>BridgingMaterials.Apply(row with {Kind=AnnotationKind.Note},material));
        });
        test("bridging selected section distinguishes equal descriptions while library marks and stock do not",()=>
        {
            var p=Demo();var row=p.Annotations[0];var detail=row.BridgingDetail!;var a=BridgingPieceIdentity.Fingerprint(p,p.Joists[0].Id);
            var changed=p with {Annotations=[row with {BridgingDetail=detail with {MaterialLibrarySection="Different angle"}}]};Eq(false,a==BridgingPieceIdentity.Fingerprint(changed,p.Joists[0].Id));
            var renamed=p with {Annotations=[row with {BridgingDetail=detail with {MaterialLibraryMark="H99",MaterialLength=new(360),ExtraPercent=6}}]};Eq(a,BridgingPieceIdentity.Fingerprint(renamed,p.Joists[0].Id));
        });
        test("bridging material library edits do not rewrite existing rows or copied target library",()=>
        {
            var p=Demo();var w=ProjectWorkspace.FromSample(p);var row=p.Annotations[0];w.SetBridgingMaterialLibrary(new([p.BridgingMaterialLibrary!.Materials[0] with {Description="New material",ExtraPercent=10}]));Eq(row,w.Project.Annotations[0]);
            var packet=SelectionClipboard.Capture(p,[row.Id],"Demo");var target=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Target",[]){BridgingMaterialLibrary=new([])});var pasted=target.PreviewClipboardPaste(packet,"New",default).Result;
            Eq(0,pasted.BridgingMaterialLibrary!.Materials.Length);Eq(row.BridgingDetail,pasted.Annotations[0].BridgingDetail);Eq(row.Material,pasted.Annotations[0].Material);
        });
        test("bridging library storage retains exact definitions and optional old documents stay unchanged",()=>
        {
            var p=Demo();var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,reopened.SchemaVersion);Eq(JsonSerializer.Serialize(p.BridgingMaterialLibrary),JsonSerializer.Serialize(reopened.BridgingMaterialLibrary));Eq(p.Annotations[0].BridgingDetail,reopened.Annotations[0].BridgingDetail);
            var old=new ProjectSnapshot(1,"Old",[]);var json=ProjectStorage.Serialize(old);Eq(false,json.Contains("bridgingMaterialLibrary",StringComparison.OrdinalIgnoreCase));Eq(1,ProjectStorage.Deserialize(json).SchemaVersion);
        });
        test("bridging material workbook and native DWG retain chosen library provenance",()=>Temp(folder=>
        {
            var p=Demo();var book=Path.Combine(folder,"materials.xlsx");ExcelBomExporter.Save(book,p);using var zip=ZipFile.OpenRead(book);using var stream=zip.GetEntry("xl/workbook.xml")!.Open();var xml=XDocument.Load(stream);Eq(true,xml.Descendants().Any(e=>e.Name.LocalName=="sheet" && e.Attribute("name")?.Value=="Bridging Material Library"));
            var path=Path.Combine(folder,"materials.dwg");DwgExporter.Save(path,p,new("Demo",null));var doc=DwgReader.Read(path);
            var data=doc.Entities.SelectMany(e=>e.ExtendedData).SelectMany(d=>d.Value.Records.OfType<ExtendedDataString>()).Select(x=>x.Value).ToArray();Eq(true,data.Contains("JD_BRIDGING_PROPERTIES"));Eq(true,string.Concat(data).Contains("MaterialLibraryMark"));Eq(true,string.Concat(data).Contains("H2"));
        }));
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"bridging-material-library-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"bridging-material-library-demo.xlsx"),p);
        var report=DwgExporter.Save(Path.Combine(folder,"bridging-material-library-demo.dwg"),p,new("Demo",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"bridging-material-library-demo",report}},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Temp(Action<string> action){var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(folder);try{action(folder);}finally{Directory.Delete(folder,true);}}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
