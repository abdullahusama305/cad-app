using System.Collections.Immutable;
using ACadSharp.IO;
using ACadSharp.Entities;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class LeaderPathSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var bare=LeaderPaths.Create("Leaders",[P(0,0),P(40,40),P(100,40)]);
        var styled=LeaderPaths.Create("Leaders",[P(0,100),P(40,140),P(100,140)]) with {Text="Field coordination\nSee detail 3",TextRotationDegrees=15,TextStyle=new(){Height=new(8),Italic=true,Underline=true}};
        return new(25,"Continuous leader study",[]){Annotations=[bare,styled]};
    }
    internal static void Run(Action<string,Action> test)
    {
        test("leader picks remain transient until finish and text cancellation preserves bare path",()=>
        {
            var p=new ProjectSnapshot(25,"Leader",[]);var session=new LeaderPathSession(p,"P");session.Pick(P(0,0));session.Pick(P(40,40));session.Pick(P(100,40));var preview=session.Preview(P(120,50))!;Eq(4,preview.LeaderPoints.Length);Eq(0,p.Annotations.Length);
            var bare=session.Finish()!;Eq(3,bare.LeaderPoints.Length);Eq("",bare.Text);Eq(0,bare.Geometry(p).Labels.Length);Eq(4,bare.Geometry(p).Lines.Length);var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCanvasDetail(p,bare));Eq(1,w.Project.Annotations.Length);w.Undo();Eq(0,w.Project.Annotations.Length);
        });
        test("leader one-point finish and cancelled multi-point session do not create geometry",()=>
        {
            var p=new ProjectSnapshot(25,"Leader",[]);var one=new LeaderPathSession(p,"P");one.Pick(default);Eq<DrawingAnnotation?>(null,one.Finish());var cancel=new LeaderPathSession(p,"P");cancel.Pick(default);cancel.Pick(P(20,20));cancel.Cancel();Throws(()=>cancel.Pick(P(30,40)));Eq(0,p.Annotations.Length);
        });
        test("leader styled text preserves rotation formatting and label at final vertex",()=>
        {
            var p=Demo();p.Validate();var a=p.Annotations[1];var label=a.Geometry(p).Labels.Single();Eq(a.LeaderPoints[^1],label.At);Eq(a.Text,label.Text);Eq(15m,label.RotationDegrees);Eq(true,label.Style!.Italic);Eq(true,label.Style.Underline);
            var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,reopened.SchemaVersion);Eq(true,a.LeaderPoints.SequenceEqual(reopened.Annotations[1].LeaderPoints));Eq(a.TextStyle,reopened.Annotations[1].TextStyle);
        });
        test("leader vertices and label edit independently with atomic validation and undo",()=>
        {
            var p=Demo();var w=ProjectWorkspace.FromSample(p);var a=p.Annotations[0];var before=ProjectStorage.Serialize(p);var moved=LeaderPaths.SetPoint(a,1,P(50,60));w.ApplyDetailing(w.PreviewCanvasDetail(p,moved));Eq(P(50,60),w.Project.Annotations[0].LeaderPoints[1]);Eq(a.Start,w.Project.Annotations[0].Start);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
            var bad=LeaderPaths.SetPoint(a,1,a.LeaderPoints[0]);Throws(()=>w.PreviewCanvasDetail(w.Project,bad));Eq(before,ProjectStorage.Serialize(w.Project));
            var endpoint=CanvasDetailing.MoveLabel(a,P(200,60));Eq(P(200,60),endpoint.LeaderPoints[^1]);Eq(a.LeaderPoints[0],endpoint.LeaderPoints[0]);
        });
        test("leader copy translation and mirror preserve every vertex and arrow endpoint",()=>
        {
            var p=Demo();var w=ProjectWorkspace.FromSample(p);var a=p.Annotations[1];var copied=w.CopyAnnotation(a.Id,P(300,400));Eq(P(300,500),copied.LeaderPoints[0]);Eq(P(400,540),copied.Start);Eq(a.Text,copied.Text);
            var packet=SelectionClipboard.Capture(p,[a.Id],"Leaders");var target=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Target",[]));var result=target.PreviewClipboardPaste(packet,"Other",P(500,600)).Result;Eq(P(500,700),result.Annotations[0].LeaderPoints[0]);Eq(P(600,740),result.Annotations[0].Start);
            var mirrored=DetailMarkup.Transform(a,new(AssemblyTransform.MirrorVertical,default,default));Eq(P(-40,140),mirrored.LeaderPoints[1]);Eq(mirrored.LeaderPoints[^1],mirrored.Start);
        });
        test("leader native DWG and workbook retain bare geometry styled text and point metadata",()=>
        {
            var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(folder);try
            {
                var p=Demo();var path=Path.Combine(folder,"leader.dwg");DwgExporter.Save(path,p,new("Leaders",null));var doc=DwgReader.Read(path);Eq(true,doc.Entities.OfType<Line>().Any(l=>l.StartPoint.X==0 && l.EndPoint.X==40));
                Eq(true,doc.Entities.SelectMany(e=>e.ExtendedData).SelectMany(x=>x.Value.Records.OfType<ExtendedDataString>()).Any(x=>x.Value=="JD_LEADER_PATH"));ExcelBomExporter.Save(Path.Combine(folder,"leader.xlsx"),p);
            }finally{Directory.Delete(folder,true);}
        });
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"continuous-leader-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"continuous-leader-demo.xlsx"),p);
        var report=DwgExporter.Save(Path.Combine(folder,"continuous-leader-demo.dwg"),p,new("Leaders",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),System.Text.Json.JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"continuous-leader-demo",report}},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected validation failure.");}
}
