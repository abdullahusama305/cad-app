using System.Collections.Immutable;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class DeliverablesSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectWorkspace W()=>ProjectWorkspace.FromSample(DetailingSpecs.Demo());
    private static DrawingAnnotation Schedule(AnnotationKind kind,string plan="Demo",decimal x=1200)=>new(Guid.NewGuid(),plan,kind,P(x,480),default,kind.ToString(),"",1,null,[]) {ScheduleWidth=new(600),ScheduleTextHeight=new(6)};
    internal static void Run(Action<string,Action> test)
    {
        test("empty plans and sheet overrides persist without altering piece geometry or identity",()=>
        {
            var w=W(); var before=w.Project.Joists[0];
            w.SetPlan(new(Guid.NewGuid(),"Future plan","Upper roof","S2","A") {Elevation=new(144),ScaleDenominator=192,SheetSize=SheetSize.Large30x42});
            Equal(true,DrawingPlans.Names(w.Project).Contains("Future plan")); Equal(before,w.Project.Joists[0]);
            var p=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(ProjectSnapshot.CurrentSchemaVersion,p.SchemaVersion); Equal(new Length(144),p.Plans[0].Elevation); Equal(192,p.Plans[0].Settings(p.Settings).DrawingScaleDenominator);
            w.Undo(); Equal(0,w.Project.Plans.Length); w.Redo(); Equal(1,w.Project.Plans.Length);
        });
        test("duplicate plan names sheet numbers and missing reference systems reject atomically",()=>
        {
            var w=W(); var first=new DrawingPlan(Guid.NewGuid(),"Demo","Demo","S1",""); w.SetPlan(first); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.SetPlan(new(Guid.NewGuid(),"Demo","Other","S2","")));
            Throws<ArgumentException>(()=>w.SetPlan(new(Guid.NewGuid(),"New","Other","s1","")));
            Throws<ArgumentException>(()=>w.SetPlan(first with {ScaleDenominator=0}));
            Throws<ArgumentException>(()=>w.SetPlan(first with {ReferenceSystemId=Guid.NewGuid()})); Equal(before,ProjectStorage.Serialize(w.Project));
            Throws<ArgumentException>(()=>w.PreviewRenamePlan("Demo","demo"));
            Throws<ArgumentException>(()=>w.PreviewRenamePlan("Demo","All plans"));
        });
        test("plan rename updates every live link while retaining issued history and marks",()=>
        {
            var w=W(); w.SetPlan(new(Guid.NewGuid(),"Demo","Roof","S1","A")); var archive=w.Project.Issues[0].SnapshotJson; var signatures=w.Project.Joists.Select(PieceIdentity.Signature).ToArray(); var before=ProjectStorage.Serialize(w.Project);
            var preview=w.PreviewRenamePlan("Demo","Lower roof"); w.ApplyDetailing(preview); w.Project.Validate();
            Equal(true,w.Project.Joists.All(j=>j.PlanId=="Lower roof")); Equal(true,w.Supports.All(s=>s.PlanId=="Lower roof")); Equal(true,w.Project.Annotations.All(a=>a.Plan=="Lower roof"));
            Equal("Lower roof",w.Project.Plans[0].Name); Equal(true,signatures.SequenceEqual(w.Project.Joists.Select(PieceIdentity.Signature))); Equal(archive,w.Project.Issues[0].SnapshotJson);
            Throws<InvalidOperationException>(()=>w.ApplyDetailing(preview)); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("complete plan copying remaps geometry dimensions column links and independent grids",()=>
        {
            var w=W(); w.SetPlan(new(Guid.NewGuid(),"Demo","Roof","S1","A") {ReferenceSystemId=w.ReferenceSystems[0].Id}); w.AddAnnotation(Schedule(AnnotationKind.NoteSchedule));
            var source=w.Project; var preview=w.PreviewCopyPlan("Demo","Upper roof"); w.ApplyDetailing(preview); var copied=w.Project.Plans.Single(p=>p.Name=="Upper roof");
            Equal(36,w.Project.Joists.Length); Equal("",copied.SheetNumber); Equal("",copied.Revision); Equal(2,w.ReferenceSystems.Length);
            Equal(18,w.Project.Joists.Count(j=>j.PlanId=="Upper roof" && j.IsTemporaryMark));
            var joist=w.Project.Joists.First(j=>j.PlanId=="Upper roof"); Equal("Upper roof",w.Supports.Single(s=>s.Id==joist.Placement!.Start.SupportId).PlanId);
            var beam=w.Supports.First(s=>s.PlanId=="Upper roof" && s.Kind==SupportKind.Beam); Equal("Upper roof",w.Supports.Single(s=>s.Id==beam.StartColumn!.ColumnId).PlanId);
            Equal(copied.ReferenceSystemId,beam.EndGrid!.ReferenceSystemId); Equal(true,w.Project.Annotations.Where(a=>a.Plan=="Upper roof").SelectMany(a=>a.Members).All(id=>w.Project.Joists.Any(j=>j.Id==id&&j.PlanId=="Upper roof")||w.Supports.Any(s=>s.Id==id&&s.PlanId=="Upper roof")));
            var grid=w.ReferenceSystems.Single(s=>s.Id==copied.ReferenceSystemId); var axis=grid.Axes.Single(a=>a.Name=="B"); w.ReplaceAxis(grid.Id,axis with {Coordinate=new(1100)});
            Equal(new Length(1000),w.Supports.First(s=>s.PlanId=="Demo" && s.Kind==SupportKind.Beam).End.X); Equal(new Length(1100),w.Supports.First(s=>s.PlanId=="Upper roof" && s.Kind==SupportKind.Beam).End.X);
            w.Undo(); w.Undo(); Equal(ProjectStorage.Serialize(source),ProjectStorage.Serialize(w.Project));
        });
        test("plan copy preserves grid dimension references and unplaced list data",()=>
        {
            var p=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"cad-interaction-demo.joist.json")); p=p with {Joists=p.Joists.Select(j=>j with {Definition=TestReferenceData.Definition(j.Definition)}).ToImmutableArray(),Supports=p.Supports.Select(TestReferenceData.Support).ToImmutableArray()}; var w=ProjectWorkspace.FromSample(p); var plan=DrawingPlans.Names(p).First();
            w.SetPlan(new(Guid.NewGuid(),plan,plan,"","") {ReferenceSystemId=p.ReferenceSystems[0].Id}); var dims=w.GridDimensions.Length; TestReferenceData.GuidePoints(w,plan,w.Supports.Where(s=>s.Kind==SupportKind.Column && s.PlanId==plan).Select(s=>s.Start));
            w.ApplyDetailing(w.PreviewCopyPlan(plan,"Copied")); Equal(dims*2,w.GridDimensions.Length); w.Project.Validate();
            var list=ProjectWorkspace.FromSample(MarkingSpecs.Demo() with {Joists=MarkingSpecs.Demo().Joists.Select(j=>j with {Placement=null}).ToImmutableArray(),Supports=[]});
            list.ApplyDetailing(list.PreviewCopyPlan("Demo","List copy")); Equal(36,list.Project.Joists.Count(j=>j.Placement is null));
        });
        test("plan reference prevents deleting a grid until the sheet is detached",()=>
        {
            var w=ProjectWorkspace.New("Plans"); var system=new ReferenceSystem(Guid.NewGuid(),"Grid",new(0),new(0),[]); w.AddReferenceSystem(system);
            var plan=new DrawingPlan(Guid.NewGuid(),"Roof","Roof","","") {ReferenceSystemId=system.Id}; w.SetPlan(plan);
            Throws<ArgumentException>(()=>w.RemoveReferenceSystem(system.Id)); w.SetPlan(plan with {ReferenceSystemId=null}); w.RemoveReferenceSystem(system.Id); Equal(0,w.ReferenceSystems.Length);
        });
        test("bulk deletion previews dependencies and restores them with one undo",()=>
        {
            var w=W(); w.AddAnnotation(Schedule(AnnotationKind.JoistSchedule)); var column=w.Supports.First(s=>s.Kind==SupportKind.Column); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewDeleteMembers([column.Id],false)); Equal(before,ProjectStorage.Serialize(w.Project));
            var p=w.PreviewDeleteMembers([column.Id],true); Equal(18,w.Project.Joists.Length); w.ApplyDetailing(p); Equal(0,w.Project.Joists.Length); Equal(true,w.Project.Annotations.Any(a=>a.IsSchedule));
            Equal(true,w.Project.Annotations.All(a=>a.Members.IsEmpty)); Equal(1,w.Project.Issues.Length); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("deleting a plan keeps unrelated plans reference systems and immutable issue history",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo()); var before=ProjectStorage.Serialize(w.Project); var archived=w.Project.Issues[0].SnapshotJson;
            w.ApplyDetailing(w.PreviewDeletePlan("Upper roof")); Equal(18,w.Project.Joists.Length); Equal(1,w.Project.Plans.Length); Equal(2,w.ReferenceSystems.Length); Equal(archived,w.Project.Issues[0].SnapshotJson);
            Equal(false,DrawingPlans.Names(w.Project).Contains("Upper roof")); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("note schedules use assigned historical revisions and opt-in current typical notes",()=>
        {
            var w=W(); var assignment=w.Project.Joists.First(j=>!j.Definition.Notes.IsEmpty).Definition.Notes[0]; var note=w.Project.NoteLibrary.Single(n=>n.Code==assignment.Code); w.ReviseNoteDefinition(note.Id,note with {Id=Guid.NewGuid(),Revision="later",Description="NEW UNASSIGNED DESCRIPTION"});
            w.AddNoteDefinition(new(Guid.NewGuid(),"TYP","Typical joist text",ProjectNoteType.TypicalJoist,"r1",true));
            w.AddNoteDefinition(new(Guid.NewGuid(),"G-TYP","Girder-only text",ProjectNoteType.TypicalGirder,"r1",true));
            var a=Schedule(AnnotationKind.NoteSchedule); var table=DrawingSchedules.Build(w.Project,a);
            Equal(true,table.Rows.Any(r=>r[0]==note.Code && r[1]==note.Revision && r[2]==note.Description)); Equal(false,table.Rows.Any(r=>r[2]=="NEW UNASSIGNED DESCRIPTION")); Equal(true,table.Rows.Any(r=>r[2]=="Typical joist text")); Equal(false,table.Rows.Any(r=>r[2]=="Girder-only text"));
            Equal(false,DrawingSchedules.Build(w.Project,a with {IncludeTypicalNotes=false}).Rows.Any(r=>r[0]=="TYP"));
        });
        test("drawing joist schedules match per-plan BOM counts and update after remarking",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo()); var a=w.Project.Annotations.First(a=>a.Plan=="Upper roof" && a.Kind==AnnotationKind.JoistSchedule); var rows=DrawingSchedules.Build(w.Project,a).Rows;
            Equal(18,rows.Sum(r=>int.Parse(r[1]))); Equal(true,rows.All(r=>!r[0].EndsWith('*')));
            var j=w.Project.Joists.First(j=>j.PlanId=="Upper roof"); w.Replace(j with {Definition=TestReferenceData.Definition(j.Definition with {Designation="CHANGED TEST"})});
            Equal(true,DrawingSchedules.Build(w.Project,a).Rows.Any(r=>r[0].EndsWith('*') && r[2]=="CHANGED TEST"));
            w.ApplyMarks(w.PreviewMarks(new())); Equal(false,DrawingSchedules.Build(w.Project,a).Rows.Any(r=>r[0].EndsWith('*')));
        });
        test("unresolved schedule references block normal DWG but remain visible in draft",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; w.Replace(j with {Definition=j.Definition with {Notes=[new("MISSING","r0")]}}); w.ApplyMarks(w.PreviewMarks(new()));
            w.AddAnnotation(Schedule(AnnotationKind.NoteSchedule)); var options=new DwgExportOptions("Demo",w.ReferenceSystems[0].Id);
            var normal=DwgExporter.Preview(w.Project,options); Equal(false,normal.CanExport); Equal(true,normal.Warnings.Any(x=>x.Contains("Unresolved note MISSING")));
            Equal(true,DwgExporter.Preview(w.Project,options with {AllowDraft=true}).CanExport); Equal(false,DeliverablePackage.Preview(w.Project).CanExport);
        });
        test("schedule table geometry wraps descriptions within cells using exact row positions",()=>
        {
            var w=W(); w.AddNoteDefinition(new(Guid.NewGuid(),"LONG","First line\n"+new string('X',180)+" 🏗 final words",ProjectNoteType.TypicalJoist,"r1",true));
            var a=Schedule(AnnotationKind.NoteSchedule) with {ScheduleWidth=new(240),ScheduleTextHeight=new(6)}; w.AddAnnotation(a); var g=a.Geometry(w.Project);
            Equal(true,g.Labels.Length>DrawingSchedules.Build(w.Project,a).Rows.Length*3); Equal(true,g.Labels.Any(t=>t.Text.Contains("🏗"))); Equal(true,g.Labels.All(t=>t.TextHeight==new Length(6)));
            Equal(true,g.Labels.All(t=>t.At.X.Inches>=a.Start.X.Inches && t.At.X.Inches<(a.Start.X+a.ScheduleWidth).Inches));
            Equal(true,g.Lines.All(l=>l.Start.Y.Inches<=a.Start.Y.Inches));
            Throws<ArgumentException>(()=>w.AddAnnotation(a with {Id=Guid.NewGuid(),ScheduleWidth=new(20)}));
            Throws<ArgumentException>(()=>w.AddAnnotation(a with {Id=Guid.NewGuid(),TextRotationDegrees=90}));
        });
        test("end schedules use recorded values and do not imply derived fabrication rules",()=>
        {
            var w=W(); var a=Schedule(AnnotationKind.EndDetailSchedule); var rows=DrawingSchedules.Build(w.Project,a).Rows;
            Equal(true,rows.Any(r=>r[0]=="TEST CONDITION" && r[1]=="r1" && r[3]=="2\"")); Equal(true,rows.Any(r=>r[0].StartsWith("Manual")));
            var t=w.EndDetailLibrary.Single(); w.ApplyDetailing(w.PreviewEndRevision(t.Id,t with {Id=Guid.NewGuid(),Revision="r2",Detail=t.Detail with {TopExtension=new(-1)}}));
            rows=DrawingSchedules.Build(w.Project,a).Rows; Equal(true,rows.Any(r=>r[0]=="TEST CONDITION"&&r[1]=="r2"&&r[3]=="-1\""));
        });
        test("plan sheets and live schedules survive schema four persistence and issued snapshots",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo()); var text=ProjectStorage.Serialize(w.Project); var p=ProjectStorage.Deserialize(text); Equal(ProjectSnapshot.CurrentSchemaVersion,p.SchemaVersion); Equal(2,p.Plans.Length); Equal(6,p.Annotations.Count(a=>a.IsSchedule));
            w.RecordIssue("V14","Test","Sheet snapshot"); var issue=w.Project.Issues.Last(); var plan=w.Project.Plans[0]; w.SetPlan(plan with {Revision="B"});
            Equal(true,IssueHistory.Compare(w.Project,issue).Any(d=>d.ObjectType=="Plan")); Equal("A",IssueHistory.ReadSnapshot(issue).Plans[0].Revision);
            foreach(var version in new[] {1,2,3}) {var old=ProjectStorage.Deserialize($"{{\"SchemaVersion\":{version},\"ProjectName\":\"Old\",\"Joists\":[]}}"); Equal(version,old.SchemaVersion);}
        });
        test("plan-specific native DWG retains schedule text sheet title and scale",()=>WithFolder(folder=>
        {
            var p=Demo(); foreach(var plan in p.Plans)
            {
                var path=Path.Combine(folder,plan.Name+".dwg"); var r=DwgExporter.Save(path,p,new(plan.Name,plan.ReferenceSystemId)); var read=DwgReader.Read(path);
                Equal(plan.ScaleDenominator!.Value,r.ScaleDenominator); Equal(18,r.PlacedJoists); Equal(true,read.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("TYP-1")));
                Equal(true,read.Entities.OfType<TextEntity>().Any(t=>t.Style.Name=="JD_SCHEDULE"&&Math.Abs(t.Height-6)<1e-9));
                Equal(true,read.PaperSpace.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("Sheet "+plan.SheetNumber+" | Rev A")));
            }
            ExcelBomExporter.Save(Path.Combine(folder,"all.xlsx"),p); using var zip=ZipFile.OpenRead(Path.Combine(folder,"all.xlsx")); XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            using var stream=zip.GetEntry("xl/workbook.xml")!.Open(); Equal(11,XDocument.Load(stream).Descendants(ns+"sheet").Count());
            using var register=zip.GetEntry("xl/worksheets/sheet10.xml")!.Open(); Equal(true,XDocument.Load(register).ToString().Contains("Upper roof"));
        }));
        test("complete drawing package hashes reconcile with source workbook and separate plan DWGs",()=>WithFolder(folder=>
        {
            var p=Demo(); var preview=DeliverablePackage.Preview(p); Equal(true,preview.CanExport); var target=Path.Combine(folder,"Package"); var manifest=DeliverablePackage.Save(target,preview);
            Equal(2,manifest.Sheets.Length); Equal(5,manifest.Files.Length);
            foreach(var file in manifest.Files) {var data=File.ReadAllBytes(Path.Combine(target,file.Name)); Equal(file.Bytes,(long)data.Length); Equal(file.Sha256,Convert.ToHexString(SHA256.HashData(data)));}
            var source=ProjectStorage.Load(Path.Combine(target,"Source.joist.json")); Equal(36,source.Joists.Length); Equal(ProjectStorage.Serialize(p),ProjectStorage.Serialize(source));
            Throws<IOException>(()=>DeliverablePackage.Save(target,preview)); Equal(1,Directory.GetDirectories(folder).Length);
        }));
        test("canceling after the first DWG removes staging and leaves no partial package",()=>WithFolder(folder=>
        {
            var c=new CancellationTokenSource(); var target=Path.Combine(folder,"Canceled");
            Throws<OperationCanceledException>(()=>DeliverablePackage.Save(target,DeliverablePackage.Preview(Demo()),c.Token,new Callback(_=>c.Cancel())));
            Equal(false,Directory.Exists(target)); Equal(0,Directory.GetDirectories(folder).Length); Equal(0,Directory.GetFiles(folder).Length);
        }));
        test("package preflight blocks stale marks unplaced plans and sheet clipping before writing",()=>WithFolder(folder=>
        {
            var p=Demo(); var w=ProjectWorkspace.FromSample(p); var j=w.Project.Joists[0]; w.Replace(j with {Definition=TestReferenceData.Definition(j.Definition with {Designation="Changed"})});
            Equal(false,DeliverablePackage.Preview(w.Project).CanExport); Throws<InvalidOperationException>(()=>DeliverablePackage.Save(Path.Combine(folder,"Bad"),DeliverablePackage.Preview(w.Project))); Equal(0,Directory.GetDirectories(folder).Length);
            var clipped=p with {Plans=p.Plans.SetItem(0,p.Plans[0] with {ScaleDenominator=1})}; Equal(false,DeliverablePackage.Preview(clipped).CanExport);
            var unplaced=p with {Joists=p.Joists.SetItem(5,p.Joists[5] with {Placement=null})}; Equal(false,DeliverablePackage.Preview(unplaced).CanExport);
        }));
        test("package requires explicit sheet scope and rejects forged ready previews",()=>WithFolder(folder=>
        {
            var unconfigured=W().Project; var initial=DeliverablePackage.Preview(unconfigured); Equal(false,initial.CanExport); Equal(true,initial.Sheets[0].Error.Contains("Configure this plan"));
            var valid=DeliverablePackage.Preview(Demo()); var changed=valid.Project with {Joists=valid.Project.Joists.SetItem(0,valid.Project.Joists[0] with {IsTemporaryMark=true,AutomaticMark=null})};
            Throws<InvalidOperationException>(()=>DeliverablePackage.Save(Path.Combine(folder,"Forged"),valid with {Project=changed})); Equal(0,Directory.GetDirectories(folder).Length);
        }));
        test("package filenames are safe and distinct for Windows even when plan names normalize equally",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo()); w.ApplyDetailing(w.PreviewRenamePlan("Lower roof","CON:A")); w.ApplyDetailing(w.PreviewRenamePlan("Upper roof","CON?A"));
            var preview=DeliverablePackage.Preview(w.Project); Equal(true,preview.CanExport); Equal("001-CON_A.dwg",preview.Sheets[0].FileName); Equal("002-CON_A.dwg",preview.Sheets[1].FileName);
        });
    }
    internal static ProjectSnapshot Demo()
    {
        var w=W(); w.ApplyDetailing(w.PreviewRenamePlan("Demo","Lower roof"));
        w.SetPlan(new(Guid.NewGuid(),"Lower roof","LOWER ROOF JOIST PLAN","J-101","A") {ReferenceSystemId=w.ReferenceSystems[0].Id,Elevation=new(144),ScaleDenominator=96});
        w.AddNoteDefinition(new(Guid.NewGuid(),"TYP-1","SYNTHETIC REVIEW ONLY. Verify every dimension, end condition and schedule with the project engineer before fabrication.",ProjectNoteType.TypicalJoist,"demo-1",true));
        w.AddAnnotation(Schedule(AnnotationKind.NoteSchedule,"Lower roof",1200) with {Text="JOIST NOTES"});
        w.AddAnnotation(Schedule(AnnotationKind.EndDetailSchedule,"Lower roof",1850) with {Text="RECORDED END DETAILS"});
        w.AddAnnotation(Schedule(AnnotationKind.JoistSchedule,"Lower roof",2500) with {Text="JOIST SCHEDULE"});
        w.ApplyDetailing(w.PreviewCopyPlan("Lower roof","Upper roof")); var upper=w.Project.Plans.Single(p=>p.Name=="Upper roof");
        w.SetPlan(upper with {Title="UPPER ROOF JOIST PLAN",SheetNumber="J-102",Revision="A",Elevation=new(240),ScaleDenominator=192,SheetSize=SheetSize.AnsiD22x34});
        w.ApplyMarks(w.PreviewMarks(new())); return w.Project with {ProjectName="V14 deliverables demo — synthetic"};
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); Directory.CreateDirectory(directory); ProjectStorage.Save(Path.Combine(directory,"deliverables-workflow-demo.joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,"deliverables-workflow-demo.xlsx"),p);
        var reportPath=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(reportPath))!;
        foreach(var plan in p.Plans) {var name="deliverables-"+plan.Name.ToLowerInvariant().Replace(' ','-'); reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,new(plan.Name,plan.ReferenceSystemId));}
        File.WriteAllText(reportPath,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
        var package=Path.Combine(directory,"Complete-Package");
        if(Directory.Exists(package))
        {
            var existing=JsonSerializer.Deserialize<PackageManifest>(File.ReadAllText(Path.Combine(package,"manifest.json")))!;
            if(existing.ProjectName!=p.ProjectName || Directory.GetDirectories(package).Length>0 || Directory.GetFiles(package).Any(f=>Path.GetFileName(f)!="manifest.json" && !existing.Files.Any(e=>e.Name==Path.GetFileName(f)))) throw new IOException("Unexpected files in generated package; use a different sample output directory.");
            foreach(var file in Directory.GetFiles(package)) File.Delete(file); Directory.Delete(package);
        }
        DeliverablePackage.Save(package,DeliverablePackage.Preview(p));
    }
    private sealed class Callback(Action<string> action):IProgress<string> {public void Report(string value)=>action(value);}
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try {action();} catch(T) {return;} throw new Exception("Expected "+typeof(T).Name);}
    private static void WithFolder(Action<string> action) {var p=Path.Combine(Path.GetTempPath(),"jd-deliverables-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); try {action(p);} finally {Directory.Delete(p,true);} }
}
