using System.Collections.Immutable;
using System.Text.Json;
using System.IO.Compression;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class CurvedSupportSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo();var b=p.Supports[0];var curved=CurvedSupports.ConvertThrough(b,P(60,-24));var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCurvedSupport(curved));w.ApplyMarks(w.PreviewMarks(new()));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("curved beam conversion uses the third point and preserves endpoints properties and identity",()=>
        {var p=Demo();var b=p.Supports[0];Eq(P(0,0),b.Start);Eq(P(120,0),b.End);Near(P(60,-24),b.Curve!.Point(.5m));Eq("W14x22",b.Section);Eq(80m,b.BeamDetail!.DrawnLengthPercent);Eq(true,CurvedSupports.Length(b).Inches>120);Eq(BeamWorkflowSpecs.Demo().Supports[0].BeamDetail!.StudLayout,b.BeamDetail.StudLayout);Eq(b.Curve,SupportDraft.From(b).ToSupport(b.Id).Curve);});
        test("curved support percentage and exact stations follow circle with local normal offsets",()=>
        {var p=Demo();var b=p.Supports[0];var a=new SupportAttachment(b.Id,.5m);Near(P(60,-24),PlacementOperations.AttachmentPoint(b,a));Near(P(60,-18),PlacementOperations.AttachmentPoint(b,a with {NormalOffset=new(6)}));Near(P(60,-24),PlacementOperations.AttachmentPoint(b,new(b.Id,0){DistanceFromStart=CurvedSupports.Length(b)*.5m}));Throws(()=>PlacementOperations.AttachmentPoint(b,new(b.Id,0){DistanceFromStart=CurvedSupports.Length(b)+new Length(1)}));Throws(()=>PlacementOperations.AtCoordinate(b,new(60)));});
        test("curved bearing changes derive actual joist length and tangent skew with one undo",()=>
        {var source=BeamWorkflowSpecs.Demo();var w=ProjectWorkspace.FromSample(source);var before=ProjectStorage.Serialize(w.Project);var next=CurvedSupports.ConvertThrough(w.Supports[0],P(60,-24));var preview=w.PreviewCurvedSupport(next);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(new Length(384),w.Project.Joists[1].Definition.ReferenceLength);Eq(true,w.Project.Joists[0].Definition.EndSkew!.LeftRatio!=0);Eq(0m,w.Project.Joists[1].Definition.EndSkew?.LeftRatio??0);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("curved beam studs drawn length and midpoint labels follow actual arc",()=>
        {var p=Demo();var b=p.Supports[0];var studs=BeamWorkflows.Studs(b);Eq(true,studs.Length>10);foreach(var s in studs)Eq(true,b.Curve!.Contains(s.Position));Eq(true,BeamWorkflows.VisibleStuds(b).All(s=>s.Station.Inches>=CurvedSupports.Length(b).Inches*.1m));Near(P(60,-24),CurvedSupports.LabelPosition(b));Near(P(60,-24),new DrawingAnchor(b.Id,LabelAnchor.Midpoint,default).Resolve(p,b.PlanId));Eq(2,BeamDrawing.WidthArcs(b).Length);Eq(0,BeamDrawing.WidthLines(b).Length);});
        test("curved interpolation of recorded endpoint levels uses arc fraction",()=>
        {var p=Demo();var b=p.Supports[0];Eq(new Length(159),BeamSlopeLinks.Elevation(p,new(b.Id,0){DistanceFromStart=CurvedSupports.Length(b)*.5m}));});
        test("curved support linked column movement rejects atomically instead of replacing arc by chord",()=>
        {var p=Demo();var b=p.Supports[0];var c=new SupportElement(Guid.NewGuid(),b.PlanId,"C1",SupportKind.Column,b.Start,b.Start,"01",null,null,0);p=p with {Supports=p.Supports.Add(c).Replace(b,b with {StartColumn=new(c.Id,default)})};p.Validate();var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(p);Throws(()=>w.ReplaceSupport(c with {Start=P(-12,0),End=P(-12,0)}));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);});
        test("curved conversion rejects degenerate arcs and retains line dimension constraints",()=>
        {var p=BeamWorkflowSpecs.Demo();var b=p.Supports[0];Throws(()=>CurvedSupports.ConvertThrough(b,P(60,0)));Throws(()=>CurvedSupports.SetArc(b,new(default,new(120),0,360)));var a=PersonalizedDimensions.Create(p,b.PlanId,new(b.Id),P(60,0),new("Top","Bottom",new(12),false));var w=ProjectWorkspace.FromSample(p with {Annotations=[a]});Throws(()=>w.PreviewCurvedSupport(CurvedSupports.ConvertThrough(b,P(60,-24))));Eq(false,w.CanUndo);});
        test("curved member copies translate center and preserve connected attachment stations",()=>
        {var p=Demo();var packet=SelectionClipboard.Capture(p,[p.Joists[1].Id],"Beam study");var w=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Target",[]));var result=w.PreviewClipboardPaste(packet,"Copied",P(1000,200)).Result;var b=result.Supports.Single(s=>s.Curve is not null);Eq(new PlanPoint(p.Supports[0].Curve!.Center.X+new Length(1000),p.Supports[0].Curve!.Center.Y+new Length(200)),b.Curve!.Center);Near(P(1060,176),PlacementOperations.Resolve(result.Joists[0].Placement!,result.Supports,"Copied").Start);result.Validate();});
        test("curved assembly mirrors preserve sweep direction and linked joist normal offsets",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var result=w.PreviewAssemblyTransform([p.Supports[0].Id],new(AssemblyTransform.MirrorVertical,default,P(500,0)),true,true,true).Result;var b=result.Supports.Last(s=>s.Curve is not null);Eq(-p.Supports[0].Curve!.SweepDegrees,b.Curve!.SweepDegrees);Near(P(440,-24),b.Curve.Point(.5m));result.Validate();});
        test("curved walls retain thickness as concentric outlines and no invented beam properties",()=>
        {var beam=Demo().Supports[0];var wall=beam with {Kind=SupportKind.ConcreteWall,Name="W1",Section=null,DesignationEvidence=null,Thickness=new(8),BeamDetail=null};var p=new ProjectSnapshot(25,"Wall",[]){Supports=[wall]};p.Validate();var widths=BeamDrawing.WidthArcs(wall);Eq(new Length(8),widths[0].Radius-widths[1].Radius);Throws(()=>(p with {Supports=[wall with {Thickness=wall.Curve!.Radius*2}]}).Validate());});
        test("curved native export preserves editable arcs centered labels and raw schema geometry",()=>Temp(folder=>
        {var p=Demo();var path=Path.Combine(folder,"curved.dwg");DwgExporter.Save(path,p,new("Beam study",null));var doc=DwgReader.Read(path);Eq(true,doc.Entities.OfType<Arc>().Count()>=3);Eq(true,doc.Entities.SelectMany(e=>e.ExtendedData).SelectMany(x=>x.Value.Records.OfType<ExtendedDataString>()).Any(x=>x.Value=="JD_CURVED_SUPPORT"));var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,reopened.SchemaVersion);Eq(p.Supports[0].Curve,reopened.Supports[0].Curve);ExcelBomExporter.Save(Path.Combine(folder,"curved.xlsx"),p);using var zip=ZipFile.OpenRead(Path.Combine(folder,"curved.xlsx"));using var sr=new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());Eq(true,sr.ReadToEnd().Contains("Curved Supports"));}));
        test("curved conversion back to line retains endpoints and recalculates dependent lengths",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCurvedSupport(CurvedSupports.ToLine(p.Supports[0])));Eq<CircularArc?>(null,w.Supports[0].Curve);Eq(new Length(360),w.Project.Joists[1].Definition.ReferenceLength);w.Undo();Eq(p.Supports[0].Curve,w.Supports[0].Curve);});
    }
    internal static void WriteSamples(string folder)
    {Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"curved-support-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"curved-support-demo.xlsx"),p);var report=DwgExporter.Save(Path.Combine(folder,"curved-support-demo.dwg"),p,new("Beam study",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"curved-support-demo",report}},new JsonSerializerOptions{WriteIndented=true}));}
    private static void Near(PlanPoint a,PlanPoint b){if(JoistGeometry.Distance(a,b).Inches>.00001m)throw new Exception($"Expected {a}; got {b}");}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
    private static void Temp(Action<string> action){var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(folder);try{action(folder);}finally{Directory.Delete(folder,true);}}
}
