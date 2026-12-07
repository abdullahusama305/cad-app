using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class VideoDetailingSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var p=MarkingSpecs.Demo();var d=p.Joists[0].Definition;
        p=p with {ProjectName="V40 bridging properties — synthetic study",Joists=p.Joists.Take(3).Select(j=>j with {Definition=d,DesignMark="D"+j.PieceMark}).ToImmutableArray()};
        var row=new DrawingAnnotation(Guid.NewGuid(),"Demo",AnnotationKind.HorizontalBridging,new(new(50),new(160)),new(new(150),new(160)),"BR1","L 1 1/2 x 0.109 (25')",4,null,p.Joists.Select(j=>j.Id).ToImmutableArray())
        {BridgingStations=[new(160),new(160),new(160)],BridgingPlane=BridgingPlane.Both,Division="01",BridgingStyle=new(){AffectsPieceMarks=true},BridgingDetail=new(){GroupingSpacing=new(48),MaterialLength=new(300),ExtraPercent=2,Paint="Special Paint",SpecialPaint="Project coating",ImposedMarks=true,TopErectionMark="H1",BottomErectionMark="H2"}};
        var w=ProjectWorkspace.FromSample(p with {Annotations=[row]});w.ApplyMarks(w.PreviewMarks(new()));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("automatic bridging reference dots match recorded two-row LH example and do not create annotations",()=>
        {
            var p=Demo();var before=ProjectStorage.Serialize(p);var guides=BridgingGuides.For(p);Eq(3,guides.Count);
            foreach(var j in p.Joists){var g=guides[j.Id];Eq(2,g.MinimumRows);Eq(new Length(160),g.Stations[0]);Eq(new Length(320),g.Stations[1]);Eq(new Length(160),g.Points[0].Y);}
            Eq(before,ProjectStorage.Serialize(p));Eq(true,ReferenceEquals(guides,BridgingGuides.For(p)));
        });
        test("reference dots disappear for unrecognized special and out of table designations",()=>
        {
            var p=Demo();var j=p.Joists[0];
            foreach(var d in new[]{j.Definition with {Designation="48LS09"},j.Definition with {Slope="1/12"},j.Definition with {TableInputs=new(new(1),true,360,"Different span")},j.Definition with {Designation="10K1"}})
            {var q=p with {Joists=p.Joists.SetItem(0,j with {Definition=d})};Eq(false,BridgingGuides.For(q).ContainsKey(j.Id));}
        });
        test("KCS reference rows use published equivalent section rather than the KCS suffix",()=>
        {
            Eq(2,BridgingReferences.MinimumRows("14KCS3",new(300)));Eq(3,BridgingReferences.MinimumRows("24KCS3",new(480)));
            Eq(2,BridgingReferences.MinimumRows("24KCS4",new(480)));Throws(()=>BridgingReferences.MinimumRows("14KCS3",new(337)));
            foreach(var r in BuiltInReferenceCatalog.Sji2020ExtendedAsd.KcsRows!.Value)Eq(true,BridgingReferences.MinimumRows(r.Designation,new(120))>=1);
            Eq(true,BridgingReferences.SourceFor("24KCS3").Contains("equivalent K-section"));
        });
        test("reference dots follow support edits and undo without saving a stale dot cache",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var j=w.Project.Joists[0];var old=BridgingGuides.For(w.Project)[j.Id];var s=w.Supports[1];
            w.ReplaceSupport(s with {Start=s.Start with {Y=new(516)},End=s.End with {Y=new(516)}});Eq(new Length(172),BridgingGuides.For(w.Project)[j.Id].Stations[0]);
            w.Undo();Eq(old,BridgingGuides.For(w.Project)[j.Id]);
        });
        test("bridging properties preserve raw spacing and grouping override independently",()=>
        {
            var p=Demo();var row=p.Annotations[0];var r=BridgingDetails.Resolve(p,row);Eq(new Length(50),r.OriginalSpacings[0]);Eq(new Length(48),r.GroupingSpacing);Eq("H1",r.TopMark);Eq("H2",r.BottomMark);
            Eq(new Length(24),r.Left.Depth);Eq(p.Joists[0].PieceMark,r.Left.Mark);Eq<Length?>(null,r.DifferenceInTop);
            Eq(2,row.Geometry(p).Labels.Length);Eq(true,row.Geometry(p).Labels.Select(l=>l.Text).SequenceEqual(new[]{"H1","H2"}));
            var d=row.BridgingDetail!;Eq(new Length(300),d.MaterialLength);Eq(2m,d.ExtraPercent);Eq("Project coating",d.SpecialPaint);
        });
        test("imposed attachment types depths and difference in top are retained and affect optional piece identity",()=>
        {
            var p=Demo();var row=p.Annotations[0];var replacement=row with {BridgingDetail=row.BridgingDetail! with {ImposedAttachments=true,Left=new("Bolted on angle","LEFT",new(30)),Right=new("Welded on chord","RIGHT",new(24)),DifferenceInTop=new(-6)}};
            var q=p with {Annotations=[replacement]};q.Validate();var r=BridgingDetails.Resolve(q,replacement);Eq(new Length(-6),r.DifferenceInTop);Eq("LEFT",r.Left.Mark);Eq(new Length(30),r.Left.Depth);
            Eq(false,BridgingPieceIdentity.Fingerprint(p,p.Joists[0].Id)==BridgingPieceIdentity.Fingerprint(q,q.Joists[0].Id));
            var displayOnly=q with {Annotations=[replacement with {BridgingDetail=replacement.BridgingDetail! with {Paint="None",SpecialPaint="",TopErectionMark="H999"}}]};
            Eq(BridgingPieceIdentity.Fingerprint(q,q.Joists[0].Id),BridgingPieceIdentity.Fingerprint(displayOnly,q.Joists[0].Id));
        });
        test("bridging malformed metadata is rejected without changing drawing or undo history",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var row=w.Project.Annotations[0];
            foreach(var d in new[]{row.BridgingDetail! with {GroupingSpacing=new(0)},row.BridgingDetail! with {ExtraPercent=-1},row.BridgingDetail! with {ExtraPercent=101},row.BridgingDetail! with {MaterialLength=new(-2)},row.BridgingDetail! with {SpecialPaint=""},row.BridgingDetail! with {Left=new(Depth:new(0))}})
                Throws(()=>w.ApplyDetailing(w.PreviewBridgingDrawing(w.Project,row with {BridgingDetail=d})));
            Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);
        });
        test("bridging detail property edits roundtrip with one atomic undo",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var a=w.Project.Annotations[0];var next=a with {BridgingDetail=a.BridgingDetail! with {GroupingSpacing=new(60)}};
            w.ApplyDetailing(w.PreviewBridgingDrawing(w.Project,next));var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project));Eq(25,reopened.SchemaVersion);Eq(new Length(60),reopened.Annotations[0].BridgingDetail!.GroupingSpacing);
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("drawing mark display changes labels while preserving fabrication identity and missing design labels",()=>
        {
            var p=Demo();var j=p.Joists[0];var original=PieceIdentity.Signature(j,p);Eq(j.PieceMark,DrawingMarks.Joist(p,j));
            var design=p with {Information=p.Information with {MarkDisplay=ProjectMarkDisplay.Design}};Eq(j.DesignMark,DrawingMarks.Joist(design,j));Eq("[No design mark]",DrawingMarks.Joist(design,j with {DesignMark=null}));
            var system=p with {Information=p.Information with {MarkDisplay=ProjectMarkDisplay.System}};Eq("P-"+j.Id.ToString("N"),DrawingMarks.Joist(system,j));Eq(original,PieceIdentity.Signature(j,system));
            Eq(j.PieceMark,BomProjection.BuildDraft(system).First().PieceMark);Eq(25,ProjectStorage.Deserialize(ProjectStorage.Serialize(system)).SchemaVersion);
        });
        test("native DWG and workbook retain bridging properties and design display without changing BOM marks",()=>Folder(folder=>
        {
            var p=Demo();p=p with {Information=p.Information with {MarkDisplay=ProjectMarkDisplay.Design}};var dwg=Path.Combine(folder,"details.dwg");DwgExporter.Save(dwg,p,new("Demo",null));
            var doc=DwgReader.Read(dwg);var strings=doc.Entities.SelectMany(e=>e.ExtendedData).SelectMany(x=>x.Value.Records.OfType<ExtendedDataString>()).Select(x=>x.Value).ToArray();
            Eq(true,strings.Contains("JD_BRIDGING_PROPERTIES"));Eq(true,string.Join("",strings).Contains("Project coating"));Eq(true,doc.Entities.Any(t=>t switch {TextEntity plain=>plain.Value.Contains("DP1"),MText formatted=>formatted.PlainText.Contains("DP1"),_=>false}));
            var xlsx=Path.Combine(folder,"details.xlsx");ExcelBomExporter.Save(xlsx,p);using var zip=ZipFile.OpenRead(xlsx);XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            using var ws=zip.GetEntry("xl/workbook.xml")!.Open();var sheet=XDocument.Load(ws).Descendants(ns+"sheet").Single(x=>(string?)x.Attribute("name")=="Bridging Properties");var index=int.Parse((string)sheet.Attribute("sheetId")!);
            using var stream=zip.GetEntry($"xl/worksheets/sheet{index}.xml")!.Open();var text=XDocument.Load(stream).ToString();Eq(true,text.Contains("Project coating") && text.Contains("H1") && text.Contains("H2"));
        }));
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"video-detailing-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"video-detailing-demo.xlsx"),p);
        var report=DwgExporter.Save(Path.Combine(folder,"video-detailing-demo.dwg"),p,new("Demo",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"video-detailing-demo",report}},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action a){try{a();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
