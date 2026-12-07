using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class DrawnLengthSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo();var original=p.Supports[0];
        var girder=TestReferenceData.Support(original with {Kind=SupportKind.JoistGirder,Name="G1",Section="TEST GIRDER",BeamDetail=null,DrawnLengthPercent=50,
            GirderDetail=new(new(36),new(new(0)),new(new(0)),[new("P1",new(0),null,null),new("P2",new(60),null,null),new("P3",new(120),null,null)],[])});
        p=p with {SchemaVersion=25,ProjectName="Joist and girder drawing length study",Supports=p.Supports.Replace(original,girder),Joists=p.Joists.Select(j=>j with {DrawnLengthPercent=80}).ToImmutableArray()};p.Validate();var w=ProjectWorkspace.FromSample(p);w.ApplyMarks(w.PreviewMarks(new()));w.ApplyGirderMarks(w.PreviewGirderMarks(new()));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("joist and girder drawn percent trims line symmetrically without moving bearings",()=>
        {var p=Demo();var j=p.Joists[1];var line=MemberDrawing.Joist(j,p.Supports);Eq(P(60,36),line.Start);Eq(P(60,324),line.End);var s=p.Supports[0];Eq((P(30,0),P(90,0)),BeamWorkflows.DrawnSegment(s));Eq(P(0,0),s.Start);Eq(P(120,0),s.End);Eq(new Length(360),j.Definition.ReferenceLength);Eq(true,MemberDrawing.VisibleStation(s,new(60)));Eq(false,MemberDrawing.VisibleStation(s,new(0)));Eq(false,MemberDrawing.VisibleStation(s,new(120)));});
        test("drawn percent handles reversed diagonal legacy and boundary values",()=>
        {Eq((P(24,32),P(6,8)),MemberDrawing.Trim(P(30,40),P(0,0),60));Eq((P(0,0),P(100,0)),MemberDrawing.Trim(P(0,0),P(100,0),null));Eq(P(49.9995m,0),MemberDrawing.Trim(P(0,0),P(100,0),.001m).Start);Eq<decimal?>(null,MemberDrawing.Parse("100 %"));Eq(12.125m,MemberDrawing.Parse("12.125%"));});
        test("invalid joist and girder drawn percentages reject atomically",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(p);foreach(var v in new[]{0m,-1m,100.001m,50.0001m}){Throws(()=>w.Replace(w.Project.Joists[0] with {DrawnLengthPercent=v}));Throws(()=>w.ReplaceSupport(w.Supports[0] with {DrawnLengthPercent=v}));}Throws(()=>w.ReplaceSupport(w.Supports[1] with {DrawnLengthPercent=50}));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);});
        test("drawn percent is excluded from fabrication marks reference checks and quantities",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);w.ApplyMarks(w.PreviewMarks(new()));w.ApplyGirderMarks(w.PreviewGirderMarks(new()));var j=w.Project.Joists[0];var g=w.Supports[0];var jSig=PieceIdentity.Signature(j,w.Project);var gSig=GirderDetailing.Signature(g);var quantities=w.Bom.Sum(r=>r.Quantity);w.Replace(j with {DrawnLengthPercent=25});w.ReplaceSupport(g with {DrawnLengthPercent=75});Eq(jSig,PieceIdentity.Signature(w.Project.Joists[0],w.Project));Eq(gSig,GirderDetailing.Signature(w.Supports[0]));Eq(false,GirderDetailing.NeedsRemark(w.Project,w.Supports[0]));Eq(quantities,w.Bom.Sum(r=>r.Quantity));Eq(false,w.Bom.Any(r=>r.NeedsRemark));});
        test("drawn percent edit undo persistence and text drafts retain presentation fields",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var d=JoistDraft.From(w.Project.Joists[0]);Eq("80",d.DrawnLengthPercent);d.DrawnLengthPercent="35 %";w.Replace(d.ToInstance(p.Joists[0].Id));Eq(35m,w.Project.Joists[0].DrawnLengthPercent);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));var q=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,q.SchemaVersion);Eq(80m,q.Joists[0].DrawnLengthPercent);Eq(50m,SupportDraft.From(q.Supports[0]).ToSupport(q.Supports[0].Id).DrawnLengthPercent);});
        test("drawing length survives independent plan and clipboard copy",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var q=w.PreviewCopyPlan("Beam study","Copied").Result;Eq(true,q.Joists.Where(j=>j.PlanId=="Copied").All(j=>j.DrawnLengthPercent==80));Eq(50m,q.Supports.Single(s=>s.PlanId=="Copied" && s.Kind==SupportKind.JoistGirder).DrawnLengthPercent);var packet=SelectionClipboard.Capture(p,[p.Joists[0].Id],"Beam study");var pasted=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Target",[])).PreviewClipboardPaste(packet,"Pasted",P(1000,0)).Result;Eq(80m,pasted.Joists[0].DrawnLengthPercent);Eq(50m,pasted.Supports.Single(s=>s.Kind==SupportKind.JoistGirder).DrawnLengthPercent);});
        test("repeated joist creation inherits template drawing percent and permits explicit reset",()=>
        {var p=Demo();var draft=new JoistRunDraft{StartSupportId=p.Supports[0].Id,EndSupportId=p.Supports[1].Id,TemplateJoistId=p.Joists[0].Id,FirstCoordinate="20\"",Spacing="20\"",Count="2"};var w=ProjectWorkspace.FromSample(p);var additions=w.PreviewJoistRun(draft.ToRequest(p));Eq(true,additions.All(j=>j.DrawnLengthPercent==80));Eq(true,additions.All(j=>j.Definition.ReferenceLength==new Length(360)));draft.DrawnLengthPercent="100";Eq<decimal?>(null,w.PreviewJoistRun(draft.ToRequest(p))[0].DrawnLengthPercent);draft.DrawnLengthPercent="0";Throws(()=>draft.ToRequest(p));});
        test("native drawing and workbook preserve display length without truncating physical schedules",()=>Temp(folder=>
        {var p=Demo();var file=Path.Combine(folder,"length.dwg");DwgExporter.Save(file,p,new("Beam study",null){AllowDraft=true});var doc=DwgReader.Read(file);var joistLines=doc.Entities.OfType<Line>().Where(l=>l.Layer.Name=="JOISTS").ToArray();Eq(3,joistLines.Length);Eq(true,joistLines.All(l=>Math.Abs(Math.Abs(l.EndPoint.Y-l.StartPoint.Y)-288)<.00001));var xdata=doc.Entities.SelectMany(e=>e.ExtendedData).SelectMany(x=>x.Value.Records.OfType<ExtendedDataString>()).Select(x=>x.Value).ToArray();Eq(true,xdata.Contains("JD_DRAWN_LENGTH_PERCENT"));Eq(true,xdata.Contains("80"));Eq(true,xdata.Contains("50"));var ticks=doc.Entities.OfType<Line>().Where(l=>l.ExtendedData.SelectMany(x=>x.Value.Records.OfType<ExtendedDataString>()).Any(x=>x.Value=="GirderPanel")).ToArray();Eq(1,ticks.Length);ExcelBomExporter.Save(Path.Combine(folder,"length.xlsx"),p);using var zip=ZipFile.OpenRead(Path.Combine(folder,"length.xlsx"));using var sr=new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());Eq(true,sr.ReadToEnd().Contains("Member Drawing Length"));}));
    }
    internal static void WriteSamples(string folder)
    {Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"drawn-length-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"drawn-length-demo.xlsx"),p);var report=DwgExporter.Save(Path.Combine(folder,"drawn-length-demo.dwg"),p,new("Beam study",null){AllowDraft=true});File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"drawn-length-demo",report}},new JsonSerializerOptions{WriteIndented=true}));}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
    private static void Temp(Action<string> action){var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
}
