using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class BridgingDrawingSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static DrawingAnnotation Row(AnnotationKind kind,PlanPoint a,PlanPoint b)=>new(Guid.NewGuid(),"Text and bars",kind,a,b,"H2",BridgingTypes.Materials[0],1,null,[])
        {Division="01",BridgingPlane=kind==AnnotationKind.CrossBridging?BridgingPlane.Unspecified:kind==AnnotationKind.UpliftBridging?BridgingPlane.Bottom:BridgingPlane.Both,
        BridgingStyle=new(){TypeCode=kind==AnnotationKind.CrossBridging?"001":"",ShowLabel=kind!=AnnotationKind.CrossBridging}};
    internal static ProjectSnapshot Demo()
    {
        var p=TextBarSpecs.Demo() with {ProjectName="Bridging drawing study — synthetic",Information=new(){ProjectNumber="TEST-30"}};
        var rows=new[]{BridgingDrawing.Link(p,Row(AnnotationKind.HorizontalBridging,P(60,240),P(660,240))),BridgingDrawing.Link(p,Row(AnnotationKind.UpliftBridging,P(60,300),P(660,300))),
            Row(AnnotationKind.HorizontalBridging,P(0,80),P(720,80)),Row(AnnotationKind.CrossBridging,P(0,240),P(60,240)),BridgingDrawing.Link(p,Row(AnnotationKind.CrossBridging,P(60,300),P(120,300))),
            Row(AnnotationKind.HorizontalBridging,P(780,0),P(780,360)),Row(AnnotationKind.CrossBridging,P(840,0),P(900,120))};
        p=p with {Annotations=p.Annotations.AddRange(rows)};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("bridging pointer preview is transient, cancel prevents commit and repeated endpoints reject",()=>{
            var p=TextBarSpecs.Demo();var before=ProjectStorage.Serialize(p);var s=new CanvasBridgingSession(p,"Text and bars");Equal(null,s.Pick(P(0,20)));Equal(null,s.Preview(P(0,20)));Throws<ArgumentException>(()=>s.Pick(P(0,20)));Equal(P(120,20),s.Preview(P(120,20))!.End);s.Cancel();Throws<InvalidOperationException>(()=>s.Pick(P(120,20)));Equal(before,ProjectStorage.Serialize(p));
        });
        test("one bridging placement has one undo step and rejects stale project snapshots",()=>{
            var w=ProjectWorkspace.FromSample(TextBarSpecs.Demo());var source=w.Project;var before=ProjectStorage.Serialize(source);var row=Row(AnnotationKind.HorizontalBridging,P(0,200),P(720,200));var preview=w.PreviewBridgingDrawing(source,row);Equal(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Throws<InvalidOperationException>(()=>w.PreviewBridgingDrawing(source,row));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Equal(row,w.Project.Annotations.Last());
        });
        test("linked canvas rows collect all crossed joists at exact decimal stations",()=>{
            var p=TextBarSpecs.Demo();var row=BridgingDrawing.Link(p,Row(AnnotationKind.HorizontalBridging,P(60,150.125m),P(660,150.125m)));Equal(11,row.Members.Length);Equal(true,row.BridgingStations.All(s=>s.Inches==150.125m));Equal(P(60,150.125m),LinkedBridging.Points(p,row)[0]);
        });
        test("linked row ignores reversed joist orientation and retains physical location",()=>{
            var w=ProjectWorkspace.FromSample(TextBarSpecs.Demo());w.ApplyDetailing(w.PreviewReverseJoistEnds([w.Project.Joists[0].Id]));var row=BridgingDrawing.Link(w.Project,Row(AnnotationKind.HorizontalBridging,P(60,150),P(660,150)));Equal(210m,row.BridgingStations[0].Inches);Equal(150m,row.BridgingStations[1].Inches);Equal(P(60,150),LinkedBridging.Points(w.Project,row)[0]);
        });
        test("linked creation rejects unsupported endpoints and diagonal rows without silently changing extents",()=>{
            var p=TextBarSpecs.Demo();foreach(var ends in new[]{(P(0,150),P(660,150)),(P(60,150),P(120,160)),(P(60,400),P(660,400)),(P(60,150),P(60,150))})Throws<ArgumentException>(()=>BridgingDrawing.Link(p,Row(AnnotationKind.HorizontalBridging,ends.Item1,ends.Item2)));
        });
        test("X drawing symbol is a pair of solid diagonals per linked bay",()=>{
            var p=TextBarSpecs.Demo();var row=BridgingDrawing.Link(p,Row(AnnotationKind.CrossBridging,P(60,150),P(180,150)));var g=row.Geometry(p);Equal(4,g.Lines.Length);Equal(P(60,158),g.Lines[0].Start);Equal(P(120,142),g.Lines[0].End);Equal(0,g.Labels.Length);Equal("Continuous",BridgingDrawing.LineType(row));
        });
        test("horizontal and uplift keep distinct shared line patterns through zoom and scale",()=>{
            var p=Demo();var rows=p.Annotations.Where(a=>a.BridgingStyle is not null).ToArray();Equal("JD_BRIDGE_HORIZONTAL",BridgingDrawing.LineType(rows[0]));Equal("JD_BRIDGE_UPLIFT",BridgingDrawing.LineType(rows[1]));
            var a=CadLinePatterns.ScreenDashes(BridgingDrawing.LineType(rows[0]),96,2,1);var b=CadLinePatterns.ScreenDashes(BridgingDrawing.LineType(rows[0]),96,2,2);Near(a[0],b[0]*2);Near(.16*96*2,a[0]);Equal("H2",rows[0].Geometry(p).Labels[0].Text);
        });
        test("row grips move free endpoints and center while tag grips only move text",()=>{
            var p=TextBarSpecs.Demo();var row=Row(AnnotationKind.HorizontalBridging,P(0,100),P(300,100));var moved=BridgingDrawing.MoveGrip(p,row,-1,default,P(10,15));Equal(P(10,115),moved.Start);Equal(P(310,115),moved.End);
            var end=BridgingDrawing.MoveGrip(p,row,1,P(400,100),default);Equal(P(400,100),end.End);Equal(row.Start,end.Start);
            var label=BridgingDrawing.MoveGrip(p,row,-2,default,P(20,-10));Equal(row.Start,label.Start);Equal(row.End,label.End);Equal(P(20,-10),label.BridgingStyle!.LabelOffset);
        });
        test("linked center drag follows joists and out-of-span movement is rejected atomically",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var row=w.Project.Annotations.First(a=>a.IsLinkedBridging);var before=ProjectStorage.Serialize(w.Project);
            var moved=BridgingDrawing.MoveGrip(w.Project,row,-1,default,P(99,10));Equal(250m,moved.BridgingStations[0].Inches);w.ApplyDetailing(w.PreviewBridgingDrawing(w.Project,moved));Equal(250m,LinkedBridging.Points(w.Project,moved)[0].Y.Inches);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
            Throws<ArgumentException>(()=>w.PreviewBridgingDrawing(w.Project,BridgingDrawing.MoveGrip(w.Project,row,-1,default,P(0,1000))));Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("duplicate bridging rejects reversed endpoints but different category remains independent",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var row=w.Project.Annotations.First(a=>a.IsBridging && !a.IsLinkedBridging && a.Kind==AnnotationKind.HorizontalBridging);
            Throws<ArgumentException>(()=>w.PreviewBridgingDrawing(w.Project,row with {Id=Guid.NewGuid(),Start=row.End,End=row.Start}));w.ApplyDetailing(w.PreviewBridgingDrawing(w.Project,row with {Id=Guid.NewGuid(),Kind=AnnotationKind.UpliftBridging,BridgingPlane=BridgingPlane.Bottom}));
        });
        test("styled linked row remains physically fixed after end reversal and follows support changes",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var row=w.Project.Annotations.First(a=>a.IsLinkedBridging);var pts=LinkedBridging.Points(w.Project,row);w.ApplyDetailing(w.PreviewReverseJoistEnds(row.Members));var after=w.Project.Annotations.Single(a=>a.Id==row.Id);Equal(string.Join('|',pts),string.Join('|',LinkedBridging.Points(w.Project,after)));Equal(row.BridgingStyle,after.BridgingStyle);w.Undo();
            var bottom=w.Supports[0];w.ReplaceSupport(bottom with {Start=P(0,10),End=P(720,10)});var updated=LinkedBridging.Points(w.Project,w.Project.Annotations.Single(a=>a.Id==row.Id));Equal(250m,updated[0].Y.Inches);
        });
        test("styling and type records roundtrip through schema 16 while legacy rows stay legacy",()=>{
            var p=Demo() with {SchemaVersion=15};var saved=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(16,saved.SchemaVersion);Equal(p.Annotations.Last().BridgingStyle,saved.Annotations.Last().BridgingStyle);
            var old=p with {Annotations=p.Annotations.Select(a=>a with {BridgingStyle=null}).ToImmutableArray()};Equal(15,ProjectStorage.Deserialize(ProjectStorage.Serialize(old)).SchemaVersion);Equal("DASHED",BridgingDrawing.LineType(old.Annotations.Last()));
        });
        test("all nine recorded X type descriptions persist without changing joist marking or BOM",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var bom=JsonSerializer.Serialize(w.Bom);var marks=string.Join('|',w.Project.Joists.Select(j=>j.PieceMark));var row=w.Project.Annotations.First(a=>a.Kind==AnnotationKind.CrossBridging);
            Equal(9,BridgingTypes.All.Length);foreach(var t in BridgingTypes.All){w.ApplyDetailing(w.PreviewBridgingDrawing(w.Project,row with {BridgingStyle=row.BridgingStyle! with {TypeCode=t.Code}}));Equal(t.Code,w.Project.Annotations.Single(a=>a.Id==row.Id).BridgingStyle!.TypeCode);}
            Equal(bom,JsonSerializer.Serialize(w.Bom));Equal(marks,string.Join('|',w.Project.Joists.Select(j=>j.PieceMark)));
        });
        test("invalid type material and symbol dimensions fail before modifying a project",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var row=w.Project.Annotations.First(a=>a.Kind==AnnotationKind.CrossBridging);var before=ProjectStorage.Serialize(w.Project);
            foreach(var style in new BridgingDrawingStyle[]{new(){TypeCode="missing"},new(){TypeCode="001",TextHeight=new(0)},new(){TypeCode="001",SymbolHalfHeight=new(0)}})Throws<ArgumentException>(()=>w.PreviewBridgingDrawing(w.Project,row with {BridgingStyle=style}));
            Throws<ArgumentException>(()=>w.PreviewBridgingDrawing(w.Project,row with {Material=""}));Throws<ArgumentException>(()=>w.PreviewBridgingDrawing(w.Project,row with {Kind=AnnotationKind.Note}));Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("rotating an assembly rotates bridging tag offsets as vectors",()=>{
            var p=Demo();var row=p.Annotations.First(a=>a.IsLinkedBridging) with {BridgingStyle=new(){LabelOffset=P(12,24)}};var result=DetailMarkup.Transform(row,new(AssemblyTransform.Rotate90,default,P(100,100)));Equal(P(-24,12),result.BridgingStyle!.LabelOffset);Equal(row.BridgingStations,result.BridgingStations);
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())
        test("native bridging patterns X geometry white text and type metadata export "+version,()=>Folder(dir=>{
            var p=Demo();var file=Path.Combine(dir,"bridging.dwg");DwgExporter.Save(file,p,Options(p,version));var d=DwgReader.Read(file);var lines=d.ModelSpace.Entities.OfType<Line>().Where(l=>l.Layer.Name=="BRIDGING").ToArray();Equal(10,lines.Length);Equal(3,lines.Count(l=>l.LineType.Name=="JD_BRIDGE_HORIZONTAL"));Equal(1,lines.Count(l=>l.LineType.Name=="JD_BRIDGE_UPLIFT"));Equal(6,lines.Count(l=>l.LineType.Name=="Continuous"));Equal(4,d.ModelSpace.Entities.OfType<MText>().Count(t=>t.Layer.Name=="BRIDGING_LABELS" && t.Value=="H2"));
            Near(.16,d.LineTypes["JD_BRIDGE_HORIZONTAL"].Segments.First().Length);Near(.01,d.LineTypes["JD_BRIDGE_UPLIFT"].Segments.First().Length);
        }));
        test("hiding other annotations hides native bridging geometry and labels",()=>Folder(dir=>{
            var p=Demo() with {HiddenDrawingLayers=["OTHER"]};var path=Path.Combine(dir,"hidden.dwg");DwgExporter.Save(path,p,Options(p,DwgFileVersion.AutoCad2013));var d=DwgReader.Read(path);var entities=d.Entities.Where(e=>e.Layer.Name is "BRIDGING" or "BRIDGING_LABELS").ToArray();Equal(true,entities.Length>0);Equal(true,entities.All(e=>e.IsInvisible));
        }));
    }
    private static DwgExportOptions Options(ProjectSnapshot p,DwgFileVersion version)=>new("Text and bars",p.ReferenceSystems[0].Id){Version=version};
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"bridging-drawing-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"bridging-drawing.xlsx"),p);var reports=new Dictionary<string,DwgExportReport>();
        foreach(var version in Enum.GetValues<DwgFileVersion>()){var name="bridging-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,Options(p,version));}
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"jd-bridge-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(double expected,double actual){if(Math.Abs(expected-actual)>1e-6)throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
