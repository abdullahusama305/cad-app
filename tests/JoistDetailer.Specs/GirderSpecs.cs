using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class GirderSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectWorkspace W()
    {
        var p=MarkingSpecs.Demo(); p=p with {Supports=p.Supports.Select(s=>TestReferenceData.Support(s with {Kind=SupportKind.JoistGirder,Section="TEST GIRDER"})).ToImmutableArray()};
        var w=ProjectWorkspace.FromSample(p);
        foreach(var s in w.Supports.ToArray()) w.ApplyDetailing(w.PreviewGirderDetails(s.Id,s.Section!,new(new(36),new(new(2),"TEST",new(1),new(5),null,new(3)),new(new(2),"TEST",new(1),new(5),null,new(3)),w.GirderPanelsFromJoists(s.Id),[])));
        w.ApplyMarks(w.PreviewMarks(new())); return w;
    }
    private static ProjectWorkspace Marked() {var w=W(); w.ApplyGirderMarks(w.PreviewGirderMarks(new())); return w;}
    private static void Change(ProjectWorkspace w,Func<GirderDetail,GirderDetail> change)
    {var s=w.Supports[0]; w.ApplyDetailing(w.PreviewGirderDetails(s.Id,s.Section!,change(s.GirderDetail!)));}
    internal static void Run(Action<string,Action> test)
    {
        test("girder panels derive exact bearing stations without calculating loads",()=>
        {
            var w=W(); var panels=w.GirderPanelsFromJoists(w.Supports[0].Id); Equal(18,panels.Length); Equal(new Length(50),panels[0].Station); Equal(new Length(900),panels[^1].Station);
            Equal(true,panels.All(p=>p.TotalKips is null && p.LiveKips is null));
            Change(w,d=>d with {Panels=d.Panels.SetItem(0,d.Panels[0] with {TotalKips=12.125m})}); Equal(12.125m,w.GirderPanelsFromJoists(w.Supports[0].Id)[0].TotalKips);
        });
        test("girder invalid station depth loads tags and geometry reject atomically",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var d=w.Supports[0].GirderDetail!;
            foreach(var bad in new[] {d with {Depth=Length.Zero},d with {Panels=default},d with {Panels=d.Panels.Add(d.Panels[0])},d with {Panels=[new("X",new(1001),null,null)]},d with {Panels=[new("X",new(-1),null,null)]},d with {Panels=[new("X",new(1),2,3)]},d with {Panels=[new("X",new(1),-1,null)]},d with {Left=new(new(-2000))}})
                Throws<ArgumentException>(()=>w.PreviewGirderDetails(w.Supports[0].Id,"TEST",bad));
            Throws<NotSupportedException>(()=>w.ReplaceSupport(w.Supports[0] with {End=P(1000,1)}));
            Throws<ArgumentException>(()=>w.ReplaceSupport(w.Supports[0] with {Kind=SupportKind.Beam})); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("girder fingerprint canonicalizes numeric scales and panel order but preserves unknowns",()=>
        {
            var s=W().Supports[0]; var d=s.GirderDetail!; var sig=GirderDetailing.Signature(s);
            Equal(sig,GirderDetailing.Signature(s with {GirderDetail=d with {Depth=new(36.00m),Panels=d.Panels.Reverse().ToImmutableArray()}}));
            Equal(false,sig==GirderDetailing.Signature(s with {GirderDetail=d with {Panels=d.Panels.SetItem(0,d.Panels[0] with {TotalKips=0})}}));
            Equal(false,sig==GirderDetailing.Signature(s with {GirderDetail=d with {Left=d.Left with {SeatHole=Length.Zero}}}));
            Equal(false,sig==GirderDetailing.Signature(s with {SectionWidth=new(6)}));
        });
        test("girder piece groups combine identical records and split changed end values",()=>
        {
            var w=Marked(); Equal(1,GirderDetailing.Rows(w.Project).Length); Equal(2,GirderDetailing.Rows(w.Project)[0].Quantity); Equal(false,GirderDetailing.Rows(w.Project)[0].NeedsRemark);
            Change(w,d=>d with {Right=d.Right with {TopExtension=new(3)}}); Equal(true,GirderDetailing.NeedsRemark(w.Project,w.Supports[0]));
            w.ApplyGirderMarks(w.PreviewGirderMarks(new())); Equal(2,GirderDetailing.Rows(w.Project).Length); Equal(false,GirderDetailing.Rows(w.Project).Any(r=>r.NeedsRemark));
        });
        test("girder marking preview undo redo and stale preview guard preserve transactions",()=>
        {
            var w=W(); var old=ProjectStorage.Serialize(w.Project); var preview=w.PreviewGirderMarks(new()); Equal(old,ProjectStorage.Serialize(w.Project));
            w.ApplyGirderMarks(preview); Equal("G1",w.Supports[0].GirderMark!.PieceMark); w.Undo(); Equal(old,ProjectStorage.Serialize(w.Project)); w.Redo();
            Throws<InvalidOperationException>(()=>w.ApplyGirderMarks(preview));
        });
        test("girder scoped marking reuses only valid retained properties and reserves names",()=>
        {
            var w=Marked(); var second=w.Supports[1]; w.ReplaceSupport(second with {GirderMark=null});
            w.ApplyGirderMarks(w.PreviewGirderMarks(new(Selected:[second.Id]))); Equal("G1",w.Supports[1].GirderMark!.PieceMark);
            w.ReplaceSupport(w.Supports[1] with {GirderMark=null}); w.ApplyGirderMarks(w.PreviewGirderMarks(new(Selected:[second.Id],ReuseRetained:false))); Equal("G2",w.Supports[1].GirderMark!.PieceMark);
            Throws<ArgumentException>(()=>w.PreviewGirderMarks(new(Selected:[Guid.NewGuid()]))); Throws<ArgumentException>(()=>w.PreviewGirderMarks(new(Plan:"missing")));
            Throws<ArgumentException>(()=>w.PreviewGirderMarks(new(Prefix:"1G"))); Throws<ArgumentException>(()=>w.PreviewGirderMarks(new(Start:0)));
        });
        test("joists and girders reserve one mark namespace during automatic allocation",()=>
        {
            var w=Marked(); w.ApplyMarks(w.PreviewMarks(new() {JoistPrefix="G",TiePrefix="GT"})); Equal(false,w.Project.Joists.Any(j=>j.PieceMark=="G1"));
            w.ApplyGirderMarks(w.PreviewGirderMarks(new(Prefix:"GT"))); Equal(false,w.Project.Joists.Any(j=>j.PieceMark==w.Supports[0].GirderMark!.PieceMark));
        });
        test("manual cross-type mark collisions require repair on both BOMs",()=>
        {
            var w=Marked(); var j=w.Project.Joists[0]; w.Replace(j with {PieceMark="G1",AutomaticMark=null});
            Equal(true,w.Bom.Any(r=>r.PieceMark=="G1" && r.NeedsRemark)); Equal(true,GirderDetailing.Rows(w.Project).All(r=>r.NeedsRemark));
            w.ApplyMarks(w.PreviewMarks(new())); Equal(false,GirderDetailing.Rows(w.Project).Any(r=>r.NeedsRemark));
        });
        test("unchanged issued girders preserve own marks and changed girders reserve old labels",()=>
        {
            var w=Marked(); w.RecordIssue("A","Test","Synthetic"); var archive=w.Project.Issues[0].SnapshotJson;
            w.ApplyGirderMarks(w.PreviewGirderMarks(new())); Equal("G1",w.Supports[0].GirderMark!.PieceMark);
            Change(w,d=>d with {Depth=new(40)}); w.ApplyGirderMarks(w.PreviewGirderMarks(new())); Equal("G2",w.Supports[0].GirderMark!.PieceMark); Equal("G1",w.Supports[1].GirderMark!.PieceMark);
            Equal(archive,w.Project.Issues[0].SnapshotJson); Equal(new Length(36),IssueHistory.ReadSnapshot(w.Project.Issues[0]).Supports[0].GirderDetail!.Depth);
            Equal(true,IssueHistory.Compare(w.Project,w.Project.Issues[0]).Any(d=>d.ObjectType=="Support"));
        });
        test("two unchanged issued girder groups with identical properties keep separate labels",()=>
        {
            var w=Marked(); var second=w.Supports[1]; w.ApplyGirderMarks(w.PreviewGirderMarks(new(Selected:[second.Id],ReuseRetained:false))); w.RecordIssue("A","Test","Synthetic");
            w.ApplyGirderMarks(w.PreviewGirderMarks(new())); Equal("G1",w.Supports[0].GirderMark!.PieceMark); Equal("G2",w.Supports[1].GirderMark!.PieceMark);
        });
        test("girder-only projects can record and reload a drawing issue",()=>
        {
            var p=Marked().Project with {Joists=[]}; var w=ProjectWorkspace.FromSample(p); w.RecordIssue("A","Test","Girders only");
            Equal(0,w.Project.Issues[0].Pieces.Length); var loaded=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(2,IssueHistory.ReadSnapshot(loaded.Issues[0]).Supports.Length);
        });
        test("malformed archived girder properties and colliding issue labels are rejected",()=>
        {
            var w=Marked(); w.RecordIssue("A","Test","Synthetic"); var issue=w.Project.Issues[0]; var p=IssueHistory.ReadSnapshot(issue); var s=p.Supports[0];
            var changed=p with {Supports=p.Supports.Replace(s,s with {GirderDetail=s.GirderDetail! with {Depth=new(40)}})};
            Throws<ArgumentException>(()=>(w.Project with {Issues=[issue with {SnapshotJson=ProjectStorage.Serialize(changed)}]}).Validate());
        });
        test("girder notes support fixed revisions and incompatible types are rejected",()=>
        {
            var w=Marked(); var n=new NoteDefinition(Guid.NewGuid(),"GN","Synthetic girder note",ProjectNoteType.GirderOnly,"r1",true); w.AddNoteDefinition(n);
            Change(w,d=>d with {Notes=[new("GN","r1")]}); Throws<InvalidOperationException>(()=>w.RemoveNoteDefinition(n.Id));
            Throws<ArgumentException>(()=>Change(w,d=>d with {Notes=[new("P1","demo-1")]}));
            var unresolved=new PieceNote("GN","missing"); Equal(NoteAssignmentStatus.Unresolved,GirderDetailing.NoteStatus(unresolved,w.Project));
            Change(w,d=>d with {Notes=[unresolved]}); w.ApplyGirderMarks(w.PreviewGirderMarks(new())); Equal(true,GirderDetailing.OutputIssues(w.Project).Any(s=>s.Contains("unresolved note")));
        });
        test("detailed girder persistence upgrades old schemas and preserves exact quantities",()=>
        {
            var w=Marked(); Change(w,d=>d with {Depth=new(36.0001m),Panels=d.Panels.SetItem(0,d.Panels[0] with {TotalKips=12.125m})});
            var loaded=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project with {SchemaVersion=1})); Equal(11,loaded.SchemaVersion); Equal(new Length(36.0001m),loaded.Supports[0].GirderDetail!.Depth); Equal(12.125m,loaded.Supports[0].GirderDetail!.Panels[0].TotalKips);
            Equal(true,GirderDetailing.NeedsRemark(loaded,loaded.Supports[0]));
        });
        test("support editor retains girder details and marks without losing decimal stations",()=>
        {
            var s=Marked().Supports[0]; var copy=SupportDraft.From(s).ToSupport(s.Id); Equal(s.GirderDetail,copy.GirderDetail); Equal(s.GirderMark,copy.GirderMark);
        });
        test("changing support span invalidates marking and too-short span rejects atomically",()=>
        {
            var w=Marked(); var s=w.Supports[0]; w.ReplaceSupport(s with {End=P(1001,0)}); Equal(true,GirderDetailing.NeedsRemark(w.Project,w.Supports[0]));
            var before=ProjectStorage.Serialize(w.Project); Throws<ArgumentException>(()=>w.ReplaceSupport(w.Supports[0] with {End=P(100,0)})); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("girder panel positions preserve fractions in either axis direction",()=>
        {
            var s=Marked().Supports[0]; Equal(P(12.125m,0),GirderDetailing.PanelPosition(s,new(12.125m)));
            var v=s with {Start=P(7,1000),End=P(7,0)}; Equal(P(7,987.875m),GirderDetailing.PanelPosition(v,new(12.125m)));
        });
        test("plan and rotated assembly copies remap girder diagrams and require fresh marks",()=>
        {
            var w=Marked(); w.AddGirderDiagram(w.Supports[0].Id,P(0,-120)); w.ApplyDetailing(w.PreviewCopyPlan("Demo","Copy"));
            var copied=w.Supports.Where(s=>s.PlanId=="Copy").ToArray(); Equal(true,copied.All(s=>s.GirderMark is null)); Equal(true,w.Project.Annotations.Where(a=>a.Plan=="Copy").All(a=>copied.Any(s=>a.Members.Contains(s.Id))));
            w.Undo(); w.ApplyDetailing(w.PreviewAssemblyTransform([w.Supports[0].Id],new(AssemblyTransform.Rotate90,default,P(2000,0)),true,true,true));
            Equal(4,w.Supports.Length); Equal(true,w.Supports.Skip(2).All(s=>s.GirderMark is null)); Equal(2,w.Project.Annotations.Length); w.Project.Validate();
        });
        test("translated girder copies require marks while moving preserves fabrication identity",()=>
        {
            var w=Marked(); var ids=w.Supports.Select(s=>s.Id).ToArray(); w.ApplyDetailing(w.PreviewModelTransform(ids,P(2000,0),true,1,true)); Equal(true,w.Supports.Skip(2).All(s=>s.GirderMark is null));
            w.Undo(); w.ApplyDetailing(w.PreviewModelTransform(ids,P(2000,0),false,1,true)); Equal(false,GirderDetailing.Rows(w.Project).Any(r=>r.NeedsRemark));
        });
        test("live girder diagram follows depth and deletion requires dependency review",()=>
        {
            var w=Marked(); var a=w.AddGirderDiagram(w.Supports[0].Id,P(0,-100)); Equal(new Length(1000),a.Geometry(w.Project).Dimensions.Single().Measurement);
            Change(w,d=>d with {Depth=new(42)}); Equal(true,a.Geometry(w.Project).Lines.Any(l=>l.Start.Y==new Length(-142)));
            Throws<ArgumentException>(()=>w.PreviewDeleteMembers([w.Supports[0].Id],false)); w.ApplyDetailing(w.PreviewDeleteMembers([w.Supports[0].Id],true)); Equal(0,w.Project.Annotations.Length);
        });
        test("girder schedule groups current plan quantities and notes include girder assignments",()=>
        {
            var p=Demo(); var a=p.Annotations.Single(a=>a.Kind==AnnotationKind.GirderSchedule); var table=DrawingSchedules.Build(p,a); Equal(2,table.Rows.Length); Equal(2,table.Rows.Sum(r=>int.Parse(r[1]))); Equal(0,table.Warnings.Length);
            var notes=DrawingSchedules.Build(p,p.Annotations.Single(a=>a.Kind==AnnotationKind.NoteSchedule)); Equal(true,notes.Rows.Any(r=>r[0]=="GN1" && r[1]=="r1"));
        });
        test("missing girder marks block normal DWG Excel package and issue but permit explicit draft",()=>WithFolder(folder=>
        {
            var p=Demo(); var s=p.Supports[0]; p=p with {Supports=p.Supports.Replace(s,s with {GirderMark=null})}; var report=DwgExporter.Preview(p,new("Girder study",null)); Equal(false,report.CanExport); Equal(1,report.PendingMarks);
            Equal(true,DwgExporter.Preview(p,new("Girder study",null) {AllowDraft=true}).CanExport); Equal(false,DeliverablePackage.Preview(p).CanExport);
            Throws<InvalidOperationException>(()=>ExcelBomExporter.Save(Path.Combine(folder,"bad.xlsx"),p)); Equal(false,File.Exists(Path.Combine(folder,"bad.xlsx")));
            Throws<InvalidOperationException>(()=>IssueHistory.Record(p,"B","Test","Synthetic"));
        }));
        test("girder DWG carries panel tags and live reference diagram dimensions",()=>WithFolder(folder=>
        {
            var p=Demo(); var path=Path.Combine(folder,"girder.dwg"); var report=DwgExporter.Save(path,p,new("Girder study",null)); Equal(2,report.Dimensions); Equal(0,report.PendingMarks);
            var doc=DwgReader.Read(path); Equal(true,doc.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("REFERENCE DIAGRAM"))); Equal(true,doc.Entities.OfType<TextEntity>().Any(t=>t.Value=="P18"));
            Equal(true,doc.Entities.OfType<TextEntity>().Any(t=>t.Value=="G2"));
        }));
        test("girder workbook includes end values panel loads and archived girder records",()=>WithFolder(folder=>
        {
            var path=Path.Combine(folder,"girders.xlsx"); ExcelBomExporter.Save(path,Demo()); using var zip=ZipFile.OpenRead(path);
            string Xml(string name) {using var stream=zip.GetEntry(name)!.Open(); return XDocument.Load(stream).ToString();}
            Equal(true,Xml("xl/workbook.xml").Contains("Girder Panels")); Equal(true,Xml("xl/worksheets/sheet10.xml").Contains("Left BCX")); Equal(true,Xml("xl/worksheets/sheet11.xml").Contains("30.125"));
            Equal(true,Xml("xl/worksheets/sheet6.xml").Contains("TEST GIRDER")); Equal(true,Xml("xl/worksheets/sheet12.xml").Contains("Plan quantities")==false);
        }));
    }
    internal static ProjectSnapshot Demo()
    {
        var w=W(); w.ApplyDetailing(w.PreviewRenamePlan("Demo","Girder study"));
        w.SetPlan(new(Guid.NewGuid(),"Girder study","GIRDER RECORDS — SYNTHETIC STUDY","J-161","B") {ScaleDenominator=96});
        w.AddNoteDefinition(new(Guid.NewGuid(),"GN1","Synthetic test note; all girder dimensions and loads require engineer input.",ProjectNoteType.GirderOnly,"r1",true));
        foreach(var s in w.Supports.ToArray()) w.ApplyDetailing(w.PreviewGirderDetails(s.Id,s.Section!,s.GirderDetail! with {Notes=[new("GN1","r1")],Panels=s.GirderDetail.Panels.SetItem(0,s.GirderDetail.Panels[0] with {TotalKips=25,LiveKips=10})}));
        w.ApplyGirderMarks(w.PreviewGirderMarks(new()));
        w.AddAnnotation(new(Guid.NewGuid(),"Girder study",AnnotationKind.GirderSchedule,P(1200,500),default,"GIRDER SCHEDULE","",1,null,[]) {ScheduleWidth=new(800)});
        w.AddAnnotation(new(Guid.NewGuid(),"Girder study",AnnotationKind.NoteSchedule,P(1200,200),default,"GIRDER AND JOIST NOTES","",1,null,[]) {ScheduleWidth=new(800)});
        w.AddGirderDiagram(w.Supports[0].Id,P(0,-150)); w.AddGirderDiagram(w.Supports[1].Id,P(0,-360));
        w.RecordIssue("A","Software demo","Synthetic values — not structural approval");
        Change(w,d=>d with {Panels=d.Panels.SetItem(0,d.Panels[0] with {TotalKips=30.125m})}); w.ApplyGirderMarks(w.PreviewGirderMarks(new()));
        return w.Project with {ProjectName="V16 girder detailing demo — synthetic"};
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); Directory.CreateDirectory(directory); ProjectStorage.Save(Path.Combine(directory,"girder-workflow-demo.joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,"girder-workflow-demo.xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports["girder-workflow-demo"]=DwgExporter.Save(Path.Combine(directory,"girder-workflow-demo.dwg"),p,new("Girder study",null)); File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try {action();} catch(T) {return;} throw new Exception("Expected "+typeof(T).Name);}
    private static void WithFolder(Action<string> action) {var p=Path.Combine(Path.GetTempPath(),"jd-girder-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); try {action(p);} finally {Directory.Delete(p,true);} }
}
