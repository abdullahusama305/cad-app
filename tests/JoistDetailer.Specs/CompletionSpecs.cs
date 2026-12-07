using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class CompletionSpecs
{
    // Synthetic software fixtures only; these capacities are not SJI design data.
    private static EngineeringCatalog Catalog() => new(1,"SYNTHETIC TEST ONLY","test-1","Invented unit-test values; not an engineering source","Test fixture",new(2026,1,1),
        [new("TEST-A","TEST",new(480),ReferenceLengthBasis.GridCenterToCenter,300,150,"synthetic row 1",2),
         new("TEST-B","TEST",new(480),ReferenceLengthBasis.GridCenterToCenter,400,200,"synthetic row 2",1),
         new("TEST-A","TEST",new(600),ReferenceLengthBasis.GridCenterToCenter,200,100,"synthetic row 3",2)],
        [new("TEST-SHAPE",new(12),new(6),"synthetic shape")]);
    private static JoistDefinition Definition() => MarkingSpecs.Demo().Joists[0].Definition with { Designation = "TEST-A",DesignationEvidence=ApprovedDesignations.Retain("TEST-A","JOIST","Explicit synthetic test"),Loads = new(300,150) };
    private static ProjectWorkspace Marked() => ProjectWorkspace.FromSample(PieceMarker.Preview(MarkingSpecs.Demo(),new()).Result);
    internal static void Run(Action<string,Action> test)
    {
        test("reference checks distinguish missing inputs unknown rows boundaries and supported passes",() =>
        {
            var c = Catalog(); c.Validate(); var d = Definition();
            Equal(DesignationStatus.ReferenceDataUnavailable,EngineeringChecks.Check(d,null).Status);
            Equal(DesignationStatus.IncompleteInputs,EngineeringChecks.Check(d with { Loads = null },c).Status);
            Equal(DesignationStatus.IncompleteInputs,EngineeringChecks.Check(d with { ReferenceBasis = ReferenceLengthBasis.Unspecified },c).Status);
            Equal(DesignationStatus.Valid,EngineeringChecks.Check(d,c).Status);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(d with { Loads = new(300.001m,150) },c).Status);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(d with { Loads = new(300,150.001m) },c).Status);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(d with { ReferenceLength = new(601) },c).Status);
            Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(d with { ReferenceLength = new(500) },c).Status);
            Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(d with { Designation = "UNKNOWN" },c).Status);
            Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(d with { Slope = "1/12" },c).Status);
            Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(d,c with { DemonstrationOnly = true }).Status);
            Equal("TEST-B,TEST-A",string.Join(",",EngineeringChecks.Candidates(d,c,"TEST").Select(r => r.Designation)));
        });
        test("reference import rejects duplicate rows invalid capacities and missing provenance transactionally",() =>
        {
            var w = Marked(); var before = ProjectStorage.Serialize(w.Project); var c = Catalog();
            Throws<ArgumentException>(() => w.ImportCatalog(c with { Rows = c.Rows.Add(c.Rows[0]) }));
            Throws<ArgumentException>(() => w.ImportCatalog(c with { ReviewedBy = "" }));
            Throws<ArgumentException>(() => w.ImportCatalog(c with { Rows = [c.Rows[0] with { LiveCapacityPlf = 301 }] }));
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.CanUndo);
            w.ImportCatalog(c); Equal(c,w.Project.Catalog); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("candidate selection rejects invented imported names without creating provenance",() =>
        {
            var w=Marked();var j=w.Project.Joists[0];w.ImportCatalog(Catalog());w.Replace(j with {Definition=Definition()});
            var before=ProjectStorage.Serialize(w.Project);Throws<ArgumentException>(()=>w.SelectCandidate(j.Id,Catalog().Rows[1]));
            Equal(before,ProjectStorage.Serialize(w.Project));Equal(null,w.Project.Joists[0].ReferenceSelection);
        });
        test("issued labels survive new matching pieces earlier in scan order and distinct identical issued groups",() =>
        {
            var w = Marked(); var j = w.Project.Joists[0]; var second = w.Project.Joists[1];
            w.Replace(second with { PieceMark = "J100",AutomaticMark = null }); w.RecordIssue("A","Tester","Review");
            w.Add(j with { Id = Guid.NewGuid(),PieceMark = "TEMP",IsTemporaryMark = true,AutomaticMark = null,
                Placement = new(new(j.Placement!.Start.SupportId,0) { DistanceFromStart = new(1) },new(j.Placement.End.SupportId,0) { DistanceFromStart = new(1) }) });
            w.ApplyMarks(w.PreviewMarks(new())); Equal(j.PieceMark,w.Project.Joists[0].PieceMark); Equal("J100",w.Project.Joists[1].PieceMark);
            Equal(0,w.Bom.Count(r => r.NeedsRemark));
        });
        test("issue comparison includes support annotation catalog and label edits while archived project stays intact",() =>
        {
            var w = Marked(); var a = Annotation(AnnotationKind.Note); w.AddAnnotation(a); w.RecordIssue("A","Tester","Review"); var issue = w.Project.Issues[0];
            w.ReplaceAnnotation(a with { Text = "Revised note" }); w.ReplaceSupport(TestReferenceData.Support(w.Supports[0] with { Section = "Edited section" }));
            w.ImportCatalog(Catalog()); w.OffsetJoistLabels([w.Project.Joists[0].Id],new(new(1),new(2)));
            var changes = IssueHistory.Compare(w.Project,issue); Equal(4,changes.Length);
            Equal("Annotation,Joist,Reference catalog,Support",string.Join(",",changes.Select(d => d.ObjectType).Order()));
            Equal(a.Text,IssueHistory.ReadSnapshot(issue).Annotations[0].Text);
            var bad = issue with { Pieces = issue.Pieces.SetItem(0,issue.Pieces[0] with { Plan = "WRONG" }) };
            Throws<ArgumentException>(() => (w.Project with { Issues = [bad] }).Validate());
        });
        test("property drafts parse paired loads and retain explicit nonstandard decisions",() =>
        {
            var j = Marked().Project.Joists[0] with { Definition = Definition() };
            var draft = JoistDraft.From(j); Equal(new JoistLoads(300,150),draft.ToInstance(j.Id).Definition.Loads);
            draft.LiveLoad = ""; Throws<FormatException>(() => draft.ToInstance(j.Id));
            draft.TotalLoad = ""; Equal(null,draft.ToInstance(j.Id).Definition.Loads);
            draft.TotalLoad = "301"; draft.LiveLoad = "150";
            draft.AcknowledgeNonStandard(Catalog(),"Reviewer","Reviewed exception");
            Equal(true,EngineeringChecks.IsCurrentAcceptance(draft.ToInstance(j.Id),Catalog()));
            draft.TotalLoad = "302"; Equal(false,EngineeringChecks.IsCurrentAcceptance(draft.ToInstance(j.Id),Catalog()));
            Throws<InvalidOperationException>(() => draft.AcknowledgeNonStandard(null,"Reviewer","Missing source"));
        });
        test("load edits invalidate marks and nonstandard acknowledgement expires after inputs or catalog change",() =>
        {
            var w = Marked(); var j = w.Project.Joists[0]; w.ImportCatalog(Catalog());
            w.Replace(j with { Definition = Definition() with { Loads = new(301,150) } });
            Equal(true,PieceIdentity.IsStale(w.Project.Joists[0])); w.AcceptNonStandard(j.Id,"Tester","Deliberate special case");
            Equal(true,EngineeringChecks.IsCurrentAcceptance(w.Project.Joists[0],w.Project.Catalog));
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(w.Project.Joists[0].Definition,w.Project.Catalog).Status);
            w.SetJoistLoads([j.Id],new(302,150)); Equal(false,EngineeringChecks.IsCurrentAcceptance(w.Project.Joists[0],w.Project.Catalog));
            w.Undo(); Equal(true,EngineeringChecks.IsCurrentAcceptance(w.Project.Joists[0],w.Project.Catalog));
            w.ImportCatalog(Catalog() with { Edition = "test-2" }); Equal(false,EngineeringChecks.IsCurrentAcceptance(w.Project.Joists[0],w.Project.Catalog));
            var old = JoistDraft.From(w.Project.Joists[0]).ToInstance(j.Id); Equal(w.Project.Joists[0].Definition.Loads,old.Definition.Loads); Equal(w.Project.Joists[0].NonStandardAcceptance,old.NonStandardAcceptance);
        });
        test("missing reference data and invalid service loads cannot be acknowledged as reviewed",() =>
        {
            var w = Marked(); var id = w.Project.Joists[0].Id;
            Throws<InvalidOperationException>(() => w.AcceptNonStandard(id,"Reviewer","No data"));
            foreach (var loads in new[] { new JoistLoads(0,0),new(-1,0),new(100,101),new(100,-1) }) Throws<ArgumentException>(() => w.SetJoistLoads([id],loads));
            Equal(false,w.CanUndo);
        });
        test("issued marks remain reserved after split deletion replacement and save reopen",() =>
        {
            var w = Marked(); w.RecordIssue("A","Tester","Coordination only"); var issue = w.Project.Issues.Single();
            Equal(18,IssueHistory.ReadSnapshot(issue).Joists.Length); Equal(0,IssueHistory.Compare(w.Project,issue).Length);
            var j = w.Project.Joists[0]; w.SetJoistLoads([j.Id],new(300,150));
            Equal(true,w.Bom.First(r => r.PieceMark == j.PieceMark).NeedsRemark);
            w.ApplyMarks(w.PreviewMarks(new()));
            Equal("J1",w.Project.Joists[1].PieceMark); Equal("J9",w.Project.Joists[0].PieceMark);
            Equal(1,IssueHistory.Compare(w.Project,issue).Length);
            w.Remove(j.Id); var next = j with { Id = Guid.NewGuid(),PieceMark = "Pnew",IsTemporaryMark = true,AutomaticMark = null,Definition = j.Definition with { Loads = new(500,100) } };
            w.Add(next); w.ApplyMarks(w.PreviewMarks(new())); Equal(false,w.Project.Joists.Last().PieceMark == "J1");
            var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(issue.SnapshotJson,reopened.Issues[0].SnapshotJson);
            Equal(2,IssueHistory.Compare(reopened,reopened.Issues[0]).Length);
        });
        test("issue archives survive undo without undoing the recorded issue or breaking ordinary saved state",() =>
        {
            var w = Marked(); var first = w.Project.Joists[0]; w.SetJoistLoads([first.Id],new(100,50)); w.ApplyMarks(w.PreviewMarks(new()));
            w.RecordIssue("A","Tester","Review"); w.Undo(); Equal(1,w.Project.Issues.Length); w.Undo(); Equal(1,w.Project.Issues.Length);
            w.Redo(); Equal(1,w.Project.Issues.Length);
            Throws<ArgumentException>(() => w.RecordIssue("A","Tester","Review"));
            var session = new ProjectSession(w.Project); Throws<InvalidOperationException>(() => session.ApplyEdit(w.Project with { Issues = [] }));
        });
        test("manual issued-label reuse with changed fabrication properties blocks final BOM",() =>
        {
            var w = Marked(); w.RecordIssue("A","Tester","Review"); var j = w.Project.Joists[0];
            w.Replace(j with { AutomaticMark = null,Definition = j.Definition with { Slope = "1/12" } });
            Equal(true,w.Bom.Any(r => r.HasIssuedConflict)); Throws<InvalidOperationException>(() => BomProjection.Build(w.Project));
            Equal("24LH09",IssueHistory.ReadSnapshot(w.Project.Issues[0]).Joists[0].Definition.Designation);
        });
        test("member dimension chains use exact stations and group bars refresh after re-marking",() =>
        {
            var w = Marked(); var ids = w.Project.Joists.Take(3).Select(j => j.Id).ToImmutableArray();
            var a = Annotation(AnnotationKind.MemberDimensions) with { Members = ids };
            w.AddAnnotation(a); Equal("50,50",string.Join(",",a.Geometry(w.Project).Dimensions.Select(d => d.Measurement.Inches)));
            var bar = a with { Id = Guid.NewGuid(),Kind = AnnotationKind.GroupMark }; w.AddAnnotation(bar);
            Equal(true,bar.Geometry(w.Project).Labels.Single().Text.Contains("2 - J1"));
            w.SetJoistLoads([ids[0]],new(200,100)); w.ApplyMarks(w.PreviewMarks(new()));
            Equal(false,bar.Geometry(w.Project).Labels.Single().Text.Contains("2 - J1"));
            Throws<ArgumentException>(() => w.Remove(ids[0])); w.RemoveAnnotation(a.Id); w.RemoveAnnotation(bar.Id); w.Remove(ids[0]);
        });
        test("annotation scopes geometry and member links reject invalid edits without changing history",() =>
        {
            var w = Marked(); var before = ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(() => w.AddAnnotation(Annotation(AnnotationKind.Equipment) with { End = new(new(0),new(20)) }));
            Throws<ArgumentException>(() => w.AddAnnotation(Annotation(AnnotationKind.HorizontalBridging) with { Material = "" }));
            Throws<ArgumentException>(() => w.AddAnnotation(Annotation(AnnotationKind.GroupMark) with { Members = [w.Project.Joists[0].Id,w.Project.Joists[0].Id] }));
            Equal(false,w.CanUndo); Equal(before,ProjectStorage.Serialize(w.Project));
            w.AddAnnotation(Annotation(AnnotationKind.Equipment)); Equal(4,w.Project.Annotations[0].Geometry(w.Project).Lines.Length); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("revision clouds and rotated copied annotations persist and export as editable arcs and text",() => WithFolder(folder =>
        {
            var w = Marked(); var a = Annotation(AnnotationKind.RevisionCloud) with { Start = default,End = new(new(48),new(24)),Text = "REV B",WeightPounds = null,TextRotationDegrees = 90 };
            w.AddAnnotation(a); Equal(6,a.Geometry(w.Project).Arcs.Length);
            var copy = w.CopyAnnotation(a.Id,new(new(100),new(200))); Equal(new PlanPoint(new(148),new(224)),copy.End);
            Equal(90m,copy.TextRotationDegrees); w.Undo(); Equal(1,w.Project.Annotations.Length); w.Redo();
            var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(2,reopened.Annotations.Length);
            var path = Path.Combine(folder,"cloud.dwg"); DwgExporter.Save(path,reopened,new("Demo",null)); var cad = DwgReader.Read(path);
            Equal(12,cad.Entities.OfType<Arc>().Count());
            Equal(true,cad.Entities.OfType<TextEntity>().Where(t => t.Value == "REV B").All(t => Math.Abs(t.Rotation-Math.PI/2)<1e-10));
        }));
        test("invalid clouds and text rotation reject before creating project history",() =>
        {
            var w = Marked(); var a = Annotation(AnnotationKind.RevisionCloud);
            Throws<ArgumentException>(() => w.AddAnnotation(a with { CloudArcSpan = Length.Zero }));
            Throws<ArgumentException>(() => w.AddAnnotation(a with { CloudArcSpan = new(.001m) }));
            Throws<ArgumentException>(() => w.AddAnnotation(a with { End = a.Start }));
            Throws<ArgumentException>(() => w.AddAnnotation(a with { TextRotationDegrees = 361 })); Equal(false,w.CanUndo);
        });
        test("grid alignment changes only selected extents or dimension lines with one-step undo",() =>
        {
            var w = Attached(); var s = w.ReferenceSystems[0]; var a = s.Axes[0]; var b = s.Axes[1];
            w.ReplaceAxis(s.Id,b with { Start = new(-50),End = new(550) }); var before = ProjectStorage.Serialize(w.Project);
            w.AlignGridEnds(s.Id,[b.Id],a.Id,true,true); Equal(a.Start,w.ReferenceSystems[0].Axes[1].Start); Equal(a.End,w.ReferenceSystems[0].Axes[1].End);
            Equal(b.Coordinate,w.ReferenceSystems[0].Axes[1].Coordinate); Equal(false,w.Bom.Any(r => r.NeedsRemark)); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
            var d1 = new GridDimension(Guid.NewGuid(),s.Id,a.Id,b.Id,new(600),new(1)); var d2 = d1 with { Id = Guid.NewGuid(),LineCoordinate = new(700),LabelOffset = new(4) };
            w.AddGridDimension(d1); w.AddGridDimension(d2); before = ProjectStorage.Serialize(w.Project);
            w.AlignGridDimensions([d2.Id],d1.Id); Equal(new Length(600),w.Project.GridDimensions[1].LineCoordinate); Equal(new Length(4),w.Project.GridDimensions[1].LabelOffset);
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("alignment refuses mixed families and invalid extents transactionally",() =>
        {
            var w = Attached(); var s = w.ReferenceSystems[0]; var before = ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(() => w.AlignGridEnds(s.Id,[s.Axes[2].Id],s.Axes[0].Id,true,true));
            Throws<ArgumentException>(() => w.AlignGridEnds(s.Id,[s.Axes[1].Id],s.Axes[0].Id,false,false));
            Equal(before,ProjectStorage.Serialize(w.Project));
            var dx = new GridDimension(Guid.NewGuid(),s.Id,s.Axes[0].Id,s.Axes[1].Id,new(600),Length.Zero);
            var dy = new GridDimension(Guid.NewGuid(),s.Id,s.Axes[2].Id,s.Axes[3].Id,new(1200),Length.Zero);
            w.AddGridDimension(dx); w.AddGridDimension(dy); before = ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(() => w.AlignGridDimensions([dy.Id],dx.Id)); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("label movement preserves fabrication fingerprints and survives ordinary property editing",() =>
        {
            var w = Marked(); var j = w.Project.Joists[0]; w.OffsetJoistLabels([j.Id],new(new(-12),new(6)));
            Equal(PieceIdentity.Signature(j),PieceIdentity.Signature(w.Project.Joists[0])); Equal(false,PieceIdentity.IsStale(w.Project.Joists[0]));
            Equal(new PlanPoint(new(-12),new(6)),JoistDraft.From(w.Project.Joists[0]).ToInstance(j.Id).LabelOffset);
        });
        test("grid attachment moves supports and recalculates members in one undoable transaction",() =>
        {
            var w = Attached(); var before = ProjectStorage.Serialize(w.Project); var system = w.ReferenceSystems[0];
            var axis = system.Axes.Single(a => a.Name == "2"); w.ReplaceAxis(system.Id,axis with { Coordinate = new(500) });
            Equal(500m,w.Supports[1].Start.Y.Inches); Equal(500m,w.Project.Joists[0].Definition.ReferenceLength.Inches);
            Equal(true,PieceIdentity.IsStale(w.Project.Joists[0])); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
            var draft = SupportDraft.From(w.Supports[0]).ToSupport(w.Supports[0].Id); Equal(w.Supports[0].StartGrid,draft.StartGrid);
            Throws<ArgumentException>(() => w.RemoveAxis(system.Id,axis.Id)); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("grid-induced skew recomputes lengths and end skew with one undo",() =>
        {
            var w = Attached(); var system = w.ReferenceSystems[0]; var support = w.Supports[1]; w.AttachSupport(support.Id,false,null);
            var before = ProjectStorage.Serialize(w.Project); var axis = system.Axes.Single(a => a.Name == "2");
            w.ReplaceAxis(system.Id,axis with { Coordinate = new(600) });
            Equal(true,w.Project.Joists.Any(j=>j.Definition.EndSkew is not null));
            w.Project.Validate(); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("steel catalog assignment is descriptive and manual girder records persist",() =>
        {
            var w = Marked(); w.ImportCatalog(Catalog()); Throws<ArgumentException>(()=>w.AssignSteelShape(w.Supports[0].Id,Catalog().Shapes[0]));
            var g = w.Supports[0] with { Id = Guid.NewGuid(),Name = "G1",Kind = SupportKind.JoistGirder,Start = new(new(1200),new(0)),End = new(new(1200),new(480)) };
            w.AddSupport(TestReferenceData.Support(g)); var opened = ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(SupportKind.JoistGirder,opened.Supports[^1].Kind);
        });
        test("V12 fields promote schema one to two while original drawings remain readable",() =>
        {
            var legacy = ProjectStorage.Deserialize("{\"SchemaVersion\":1,\"ProjectName\":\"Legacy\",\"Joists\":[]}"); Equal(1,legacy.SchemaVersion);
            var w = Marked(); w.SetJoistLoads([w.Project.Joists[0].Id],new(100,50));
            Equal(11,ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)).SchemaVersion);
        });
        test("completed-workflow DWG and Excel retain annotations dimensions engineering and revision schedules",() => WithFolder(folder =>
        {
            var p = Demo(); var report = DwgExporter.Save(Path.Combine(folder,"drawing.dwg"),p,new("Demo",p.ReferenceSystems[0].Id));
            var dwg = DwgReader.Read(Path.Combine(folder,"drawing.dwg")); Equal(2,report.Dimensions);
            Equal(2,dwg.Entities.OfType<DimensionLinear>().Count()); Equal(true,dwg.Entities.OfType<Line>().Any(l => l.Layer.Name == "BRIDGING"));
            Equal(true,dwg.Entities.OfType<TextEntity>().Any(t => t.Value.Contains("RTU-1")));
            p = p with { Annotations = p.Annotations.SetItem(2,p.Annotations[2] with { Text = "RTU-1 🏗" }) };
            ExcelBomExporter.Save(Path.Combine(folder,"bom.xlsx"),p);
            using var zip = ZipFile.OpenRead(Path.Combine(folder,"bom.xlsx")); XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            using var workbook = zip.GetEntry("xl/workbook.xml")!.Open(); var doc = XDocument.Load(workbook);
            Equal(10,doc.Descendants(ns+"sheet").Count());
            foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml") || e.FullName.EndsWith(".rels"))) { using var stream = entry.Open(); _ = XDocument.Load(stream); }
            using var annotations = zip.GetEntry("xl/worksheets/sheet8.xml")!.Open(); Equal(true,XDocument.Load(annotations).ToString().Contains("RTU-1 🏗"));
            using var history = zip.GetEntry("xl/worksheets/sheet6.xml")!.Open(); Equal(true,XDocument.Load(history).ToString().Contains("Coordination review"));
        }));
    }
    private static DrawingAnnotation Annotation(AnnotationKind kind) => new(Guid.NewGuid(),"Demo",kind,new(new(0),new(-50)),new(new(120),new(70)),"TEST TAG","MANUAL SPEC",1,1200,[]);
    private static ProjectWorkspace Attached()
    {
        var w = Marked(); var system = new ReferenceSystem(Guid.NewGuid(),"Demo grid",Length.Zero,Length.Zero,
            [new(Guid.NewGuid(),"A",GridAxisFamily.X,new(0),new(-100),new(600),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
             new(Guid.NewGuid(),"B",GridAxisFamily.X,new(1000),new(-100),new(600),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
             new(Guid.NewGuid(),"1",GridAxisFamily.Y,new(0),new(-100),new(1100),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
             new(Guid.NewGuid(),"2",GridAxisFamily.Y,new(480),new(-100),new(1100),GridBubblePlacement.Both,GridAxisDisplayState.Visible)]);
        w.AddReferenceSystem(system);
        for (var i=0;i<2;i++)
        { w.AttachSupport(w.Supports[i].Id,true,new(system.Id,system.Axes[0].Id,system.Axes[i+2].Id,default)); w.AttachSupport(w.Supports[i].Id,false,new(system.Id,system.Axes[1].Id,system.Axes[i+2].Id,default)); }
        return w;
    }
    internal static ProjectSnapshot Demo()
    {
        var w = Attached(); var ids = w.Project.Joists.Take(3).Select(j => j.Id).ToImmutableArray();
        w.AddAnnotation(Annotation(AnnotationKind.MemberDimensions) with { Members = ids });
        w.AddAnnotation(Annotation(AnnotationKind.GroupMark) with { Members = ids,Start = new(new(0),new(550)) });
        w.AddAnnotation(Annotation(AnnotationKind.Equipment) with { Text = "RTU-1 (synthetic)",Start = new(new(300),new(150)),End = new(new(450),new(300)) });
        w.AddAnnotation(Annotation(AnnotationKind.Opening) with { Text = "OPENING-1",Start = new(new(600),new(150)),End = new(new(700),new(250)),WeightPounds = null });
        w.AddAnnotation(Annotation(AnnotationKind.HorizontalBridging) with { Text = "BR-1",Material = "ENGINEER TO SPECIFY",Start = new(new(50),new(350)),End = new(new(900),new(350)),WeightPounds = null });
        w.AddAnnotation(Annotation(AnnotationKind.RevisionCloud) with { Text = "REV A",Start = new(new(35),new(100)),End = new(new(110),new(200)),WeightPounds = null });
        w.RecordIssue("A","Demonstration","Coordination review");
        w.SetJoistLoads([ids[0]],new(300,150)); w.ApplyMarks(w.PreviewMarks(new()));
        return w.Project;
    }
    internal static void WriteDemo(string directory)
    {
        Directory.CreateDirectory(directory); var p = Demo();
        ProjectStorage.Save(Path.Combine(directory,"completion-workflow-demo.joist.json"),p);
        var report = DwgExporter.Save(Path.Combine(directory,"completion-workflow-demo.dwg"),p,new("Demo",p.ReferenceSystems[0].Id));
        var reportPath = Path.Combine(directory,"export-reports.json");
        var reports = File.Exists(reportPath) ? JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(reportPath))! : new();
        reports["completion-workflow-demo"] = report;
        File.WriteAllText(reportPath,JsonSerializer.Serialize(reports,new JsonSerializerOptions { WriteIndented = true }));
        ExcelBomExporter.Save(Path.Combine(directory,"completion-workflow-demo.xlsx"),p);
    }
    private static void WithFolder(Action<string> action)
    { var path = Path.Combine(Path.GetTempPath(),"jd-completion-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(path); try { action(path); } finally { Directory.Delete(path,true); } }
    private static void Equal<T>(T expected,T actual) { if (!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Throws<T>(Action action) where T:Exception { try { action(); } catch(T) { return; } throw new Exception("Expected "+typeof(T).Name); }
}
