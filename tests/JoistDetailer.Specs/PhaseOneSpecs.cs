using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
using JoistDetailer.Setup;
using System.Security.Cryptography;
internal static class PhaseOneSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(GirderSectionSpecs.Demo());var t=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");
        var rules=new SectionRules(new("EXT + OFFSET",SectionRounding.Down,new(.125m)));
        w.ApplyDetailing(w.PreviewEndRevision(t.Id,t with {Id=Guid.NewGuid(),Revision="r2",SmartSection=t.SmartSection! with {Rules=rules}}));
        var beam=w.Supports.First(s=>s.Kind==SupportKind.Beam);w.ApplyDetailing(w.PreviewBeamProperties(w.Project,beam with {BeamDetail=new(new(3.5m),12,BeamOrientation.Near,new(144),new(150),false,new(12),"S1")}));
        w.ApplyMarks(w.PreviewMarks(new()));w.ApplyGirderMarks(w.PreviewGirderMarks(new()));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        foreach(var (text,expected) in new[]{("1 + 2 * 3",7m),("-(2 + 3)/2",-2.5m),("EXT + OFFSET",1.5m),("FACE / 2 + SH",4.5m),(".5 * 2",1m)})test("section arithmetic "+text,()=>Equal(expected,SectionFormula.Evaluate(text,new Dictionary<string,decimal?>{{"EXT",2},{"OFFSET",-.5m},{"FACE",6},{"SH",1.5m}})));
        foreach(var text in new[]{"1/0","1/3","FACE + 1","SH + 1","System.IO.File()","EXT.Length","1 +","(2 + 3","2 ** 3","1e3",new string('(',40)+"1"+new string(')',40)})test("section arithmetic rejects unsafe missing or inexact "+text[..Math.Min(20,text.Length)],()=>Throws(()=>SectionFormula.Evaluate(text,new Dictionary<string,decimal?>{{"SH",null}})));
        foreach(var (mode,n,want) in new[]{(SectionRounding.Nearest,1.0625m,1.125m),(SectionRounding.Nearest,-1.0625m,-1.125m),(SectionRounding.Up,-1.07m,-1m),(SectionRounding.Down,-1.07m,-1.125m),(SectionRounding.Up,1.07m,1.125m),(SectionRounding.Down,1.07m,1m),(SectionRounding.Nearest,0m,0m)})test("signed rounding "+mode+" "+n,()=>Equal(new Length(want),new SectionValueRule(null,mode,new(.125m)).Round(new(n))!.Value));
        test("rounding preserves unknown versus zero and rejects invalid increment",()=>{Equal(null,new SectionValueRule(null,SectionRounding.Down,new(.125m)).Round(null));Throws(()=>new SectionValueRule(null,SectionRounding.Up,new(0)).Validate());Throws(()=>new SectionValueRule(null,SectionRounding.Exact,new(1)).Validate());});
        test("formula rejects decimal literal precision loss",()=>Throws(()=>SectionFormula.Evaluate("0.10000000000000000000000000001",new Dictionary<string,decimal?>())));
        test("rounding retains exact halfway comparison at decimal scale limit",()=>Equal(new Length(0),new SectionValueRule(null,SectionRounding.Nearest,new(.0000000000000000000000000005m)).Round(new(.0000000000000000000000000002m))!.Value));
        test("section formulas read raw values simultaneously before face rounding",()=>{
            var p=GirderSectionSpecs.Fixture();var t=p.EndDetailLibrary.Single(t=>t.Name=="G-COLUMN");
            t=t with {SmartSection=t.SmartSection! with {Rules=new(new("EXT + OFFSET",SectionRounding.Down,new(.25m)),SH:new("EXT / 2"),BCX:new("SH + 1"))}};
            var d=SmartSections.ResolveGirder(t,new(3));Equal(new Length(-4.5m),d.TopExtension);Equal(new Length(4),d.SeatHole!.Value);Equal(new Length(5.5m),d.BottomChordExtension!.Value);
        });
        test("rules revision affects followers and marks but retains fixed ends",()=>{var p=Demo();Equal(new Length(990.5m),GirderDetailing.Overall(p.Supports.Single(s=>s.Name=="G1")));Equal(new Length(991),GirderDetailing.Overall(p.Supports.Single(s=>s.Name=="G2")));Equal(2,GirderDetailing.Rows(p).Length);});
        test("missing formula variable rejects revision without changing library or undo",()=>{
            var w=ProjectWorkspace.FromSample(GirderSectionSpecs.Demo());var t=w.EndDetailLibrary.Single(t=>t.Name=="EDGE");var before=ProjectStorage.Serialize(w.Project);
            Throws(()=>w.PreviewEndRevision(t.Id,t with {Id=Guid.NewGuid(),Revision="r2",SmartSection=t.SmartSection! with {Rules=new(new("TH + EXT"))}}));Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("schema 20 retains rules beam fields and old schema 19",()=>{var p=Demo() with {SchemaVersion=19};var round=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(20,round.SchemaVersion);Equal(p.Supports.First(s=>s.BeamDetail is not null).BeamDetail,round.Supports.First(s=>s.BeamDetail is not null).BeamDetail);Equal(p.EndDetailLibrary.Last(t=>t.Name=="G-WALL").SmartSection!.Rules,round.EndDetailLibrary.Last(t=>t.Name=="G-WALL").SmartSection!.Rules);Equal(19,ProjectStorage.Deserialize(ProjectStorage.Serialize(GirderSectionSpecs.Demo() with {SchemaVersion=19})).SchemaVersion);});
        test("beam draft preserves properties and malformed values reject",()=>{var p=Demo();var s=p.Supports.First(s=>s.BeamDetail is not null);Equal(s.BeamDetail,SupportDraft.From(s).ToSupport(s.Id).BeamDetail);foreach(var d in new[]{new BeamDetail(Studs:-1),new BeamDetail(Gauge:new(-1)),new BeamDetail(Orientation:(BeamOrientation)99),new BeamDetail(StudSpacing:new(0))})Throws(d.Validate);});
        test("beam property edit undo and copy preserve attached joist geometry",()=>{var w=ProjectWorkspace.FromSample(Demo());var s=w.Supports.First(s=>s.BeamDetail is not null);var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(w.PreviewBeamProperties(w.Project,s with {BeamDetail=s.BeamDetail! with {Studs=20}}));Equal(20,w.Supports.Single(x=>x.Id==s.Id).BeamDetail!.Studs);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));});
        test("sample BOM repeats sequence blocks without losing or double counting pieces",()=>Folder(dir=>{
            var p=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"charlotte-observed.joist.json"));p=p with {Joists=p.Joists.Select((j,i)=>j with {SequenceId="S"+(i%6+1)}).ToImmutableArray()};
            var file=Path.Combine(dir,"sample.xlsx");ExcelBomExporter.Save(file,p,ExcelBomLayout.SampleSchedule);
            using var zip=ZipFile.OpenRead(file);XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var sheets=zip.Entries.Where(e=>e.FullName.StartsWith("xl/worksheets/")).Select(e=>XDocument.Load(e.Open())).ToArray();
            var print=sheets.Single(x=>x.Descendants(ns+"t").Any(t=>t.Value.Contains("JOIST BILL OF MATERIAL")));
            Equal(91,print.Descendants(ns+"c").Where(c=>c.Attribute("r")!.Value.StartsWith("E") && c.Element(ns+"f") is not null).Sum(c=>int.Parse(c.Element(ns+"v")!.Value)));
            Equal(2,print.Descendants(ns+"t").Count(t=>t.Value=="SEQUENCE"));
        }));
        foreach(var path in new[]{"../escape","a/../escape","C:/escape","a\\escape","/absolute","a.","CON.txt","a/COM1"})test("installer rejects unsafe path "+path,()=>Throws(()=>PackageInstaller.SafePath(Path.GetTempPath(),path)));
        test("installer verifies payload and preserves projects on repeat install",()=>Folder(dir=>{
            using var payload=Payload();var exe=PackageInstaller.Install(payload,dir,"0.34.0");Equal("test exe",File.ReadAllText(exe));
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(exe)!,"my-project.joist.json"),"keep me");payload.Position=0;Equal(exe,PackageInstaller.Install(payload,dir,"0.34.0"));
            Equal("keep me",File.ReadAllText(Path.Combine(Path.GetDirectoryName(exe)!,"my-project.joist.json")));
            File.WriteAllText(exe,"changed");payload.Position=0;Throws(()=>PackageInstaller.Install(payload,dir,"0.34.0"));Equal("changed",File.ReadAllText(exe));
        }));
        test("installer rejects corrupt payload and cleans staging directory",()=>Folder(dir=>{
            using var payload=Payload(true);Throws(()=>PackageInstaller.Install(payload,dir,"0.34.0"));Equal(false,Directory.Exists(Path.Combine(dir,"JoistDetailer","0.34.0")));Equal(0,Directory.GetDirectories(Path.Combine(dir,"JoistDetailer")).Length);
        }));
        test("sample print export includes negative and zero end values",()=>Folder(dir=>{
            var p=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"charlotte-observed.joist.json"));var file=Path.Combine(dir,"sample.xlsx");ExcelBomExporter.Save(file,p,ExcelBomLayout.SampleSchedule);using var zip=ZipFile.OpenRead(file);
            Equal(true,zip.Entries.Where(e=>e.FullName.StartsWith("xl/worksheets/")).Any(e=>{using var r=new StreamReader(e.Open());var s=r.ReadToEnd();return s.Contains("JOIST BILL OF MATERIAL") && s.Contains("EXTR") && s.Contains("BCXR") && s.Contains("-1\"") && s.Contains("0\"");}));
        }));
    }
    internal static void WriteSamples(string path)
    {
        Directory.CreateDirectory(path);var p=Demo();ProjectStorage.Save(Path.Combine(path,"phase1-workflows-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(path,"phase1-workflows.xlsx"),p,ExcelBomLayout.SampleSchedule);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["phase1-workflows-"+v]=DwgExporter.Save(Path.Combine(path,"phase1-workflows-"+v+".dwg"),p,new("Demo",null){Version=v,AllowDraft=true});
        File.WriteAllText(Path.Combine(path,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
        var clt=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"charlotte-observed.joist.json"));ExcelBomExporter.Save(Path.Combine(path,"charlotte-sample-bom.xlsx"),clt,ExcelBomLayout.SampleSchedule);
    }
    private static MemoryStream Payload(bool corrupt=false)
    {
        var stream=new MemoryStream();using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true))
        {
            var bytes=System.Text.Encoding.UTF8.GetBytes("test exe");using(var output=zip.CreateEntry("JoistDetailer.exe").Open())output.Write(bytes);
            var manifest=new{version="0.34.0",platform="win-x64",files=new[]{new{path="JoistDetailer.exe",bytes=bytes.Length,sha256=corrupt?"bad":Convert.ToHexString(SHA256.HashData(bytes))}}};
            using var writer=new StreamWriter(zip.CreateEntry("package-manifest.json").Open());writer.Write(JsonSerializer.Serialize(manifest));
        }
        stream.Position=0;return stream;
    }
    private static void Equal<T>(T e,T a){if(!EqualityComparer<T>.Default.Equals(e,a))throw new Exception($"Expected {e}; got {a}");}
    private static void Throws(Action a){try{a();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException or OverflowException or IOException or InvalidDataException){return;}throw new Exception("Expected validation error.");}
    private static void Folder(Action<string> a){var p=Path.Combine(Path.GetTempPath(),"jd-phase1-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);try{a(p);}finally{Directory.Delete(p,true);}}
}
