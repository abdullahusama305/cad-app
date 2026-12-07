using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class BatchSpecs
{
    private static PlanPoint P(decimal x,decimal y) => new(new Length(x),new Length(y));
    private static void Equal<T>(T expected,T actual)
    { if (!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Throws<T>(Action action) where T : Exception
    { try { action(); } catch (T) { return; } throw new Exception($"Expected {typeof(T).Name}"); }
    private static ProjectSnapshot Fixture()
    {
        var sample = new ProjectSnapshot(1,"Repeated drafting fixture",[])
        {
            Supports = [
                new(Guid.NewGuid(),"roof","B1",SupportKind.Beam,P(0,0),P(420,0),"1","W18X35",null,0),
                new(Guid.NewGuid(),"roof","B3",SupportKind.Beam,P(420,240),P(0,240),"1","W18X35",null,0),
                new(Guid.NewGuid(),"roof","C1",SupportKind.Column,P(0,0),P(0,0),"1","HSS6X6X1/4",null,0),
                new(Guid.NewGuid(),"roof","C2",SupportKind.Column,P(420,240),P(420,240),"1","HSS8X8X1/4",null,90),
                new(Guid.NewGuid(),"roof","W1",SupportKind.ConcreteWall,P(0,300),P(420,300),"2",null,new Length(8),0)
            ],
            NoteLibrary = [new(Guid.NewGuid(),"N1","Recorded note",ProjectNoteType.JoistOnly,"r1",true),
                new(Guid.NewGuid(),"N2","Second recorded note",ProjectNoteType.JoistOnly,"r1",true),
                new(Guid.NewGuid(),"D1","Deck only",ProjectNoteType.DeckOnly,"r1",true)],
            EndDetailLibrary = [new(Guid.NewGuid(),"LEFT","Manual test template","r1",true,new EndDetail(new Length(2),"F")),
                new(Guid.NewGuid(),"RIGHT","Manual test template","r1",true,new EndDetail(new Length(-3.5m),"F"))]
        };
        sample.Validate(); return sample;
    }
    private static JoistRunRequest Request(ProjectSnapshot p) => new(p.Supports[0].Id,p.Supports[1].Id,
        new Length(50),new Length(50),4,OffsetDirection.Positive,"01","P",
        new JoistDefinition("24K10",new Length(1),ReferenceLengthBasis.Unspecified,
            new EndDetail(Length.Zero),new EndDetail(Length.Zero),null,[]));
    private static BatchChanges Changes(SupportBatchChanges? supports = null,JoistBatchChanges? joists = null) => new(supports ?? new(),joists ?? new());
    private static ProjectSnapshot WithRun()
    {
        var workspace = ProjectWorkspace.FromSample(Fixture());
        workspace.AddJoistRun(Request(workspace.Project)); return workspace.Project;
    }

    public static void Run(Action<string,Action> test)
    {
        test("repeated beams use unused names, preserve exact points and undo separately",() =>
        {
            var workspace = ProjectWorkspace.FromSample(Fixture());
            var a = workspace.AddBeamBetweenPoints("roof",P(50.25m,0),P(50.25m,240)," W14x22 ");
            var b = workspace.AddBeamBetweenPoints("roof",P(100,0),P(100,240));
            Equal("B2",a.Name); Equal("B4",b.Name); Equal("W14x22",a.Section);
            Equal(P(50.25m,0),a.Start); Equal<string?>(null,b.Section);
            workspace.Undo(); Equal(6,workspace.Supports.Length);
            workspace.Undo(); Equal(5,workspace.Supports.Length);
            workspace.Redo(); Equal(a,workspace.Supports[^1]);
        });
        test("invalid or reversed duplicate beams preserve both data and redo",() =>
        {
            var workspace = ProjectWorkspace.FromSample(Fixture());
            workspace.AddBeamBetweenPoints("roof",P(40,0),P(40,240)); workspace.Undo();
            var before = ProjectStorage.Serialize(workspace.Project);
            Throws<ArgumentException>(() => workspace.AddBeamBetweenPoints("roof",P(1,1),P(1,1)));
            Throws<ArgumentException>(() => workspace.AddBeamBetweenPoints("roof",P(420,0),P(0,0)));
            Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo); Equal(true,workspace.CanRedo);
        });
        test("run preview and placement preserve 4 foot 2 spacing with opposite support directions",() =>
        {
            var workspace = ProjectWorkspace.FromSample(Fixture());
            var before = ProjectStorage.Serialize(workspace.Project);
            var preview = workspace.PreviewJoistRun(Request(workspace.Project));
            Equal(4,preview.Length); Equal(false,workspace.CanUndo); Equal(before,ProjectStorage.Serialize(workspace.Project));
            var run = workspace.AddJoistRun(Request(workspace.Project));
            for (var i = 0; i < 4; i++)
            {
                var points = PlacementOperations.Resolve(run[i].Placement!,workspace.Supports,"roof");
                Equal(P((i+1)*50,0),points.Start); Equal(P((i+1)*50,240),points.End);
                Equal<Length?>(new Length(420-(i+1)*50),run[i].Placement!.End.DistanceFromStart);
                Equal(new Length(240),run[i].Definition.ReferenceLength);
            }
            Equal(4,workspace.Bom.Sum(row => row.Quantity));
            var after = ProjectStorage.Serialize(workspace.Project);
            workspace.Undo(); Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo);
            workspace.Redo(); Equal(after,ProjectStorage.Serialize(workspace.Project));
            Equal(after,ProjectStorage.Serialize(ProjectStorage.Deserialize(after)));
        });
        test("invalid final run position and invalid counts or directions never partially add",() =>
        {
            var workspace = ProjectWorkspace.FromSample(Fixture()); var request = Request(workspace.Project);
            var before = ProjectStorage.Serialize(workspace.Project);
            foreach (var bad in new[] { request with { Count = 9 }, request with { Count = 0 },request with { Count = 1001 },
                request with { Spacing = Length.Zero },request with { Spacing = new Length(-1) },
                request with { Direction = (OffsetDirection)0 },request with { FirstCoordinate = new Length(-1) } })
                Throws<ArgumentException>(() => workspace.AddJoistRun(bad));
            Equal(0,workspace.Project.Joists.Length); Equal(false,workspace.CanUndo); Equal(before,ProjectStorage.Serialize(workspace.Project));
        });
        test("run rejects duplicate geometry including reversed bearing order",() =>
        {
            var workspace = ProjectWorkspace.FromSample(Fixture()); var request = Request(workspace.Project);
            workspace.AddJoistRun(request); var before = ProjectStorage.Serialize(workspace.Project);
            // First position is free, second overlaps: the free one must not be added.
            Throws<ArgumentException>(() => workspace.AddJoistRun(request with { FirstCoordinate = Length.Zero }));
            Throws<ArgumentException>(() => workspace.AddJoistRun(request with { StartSupportId = request.EndSupportId,EndSupportId = request.StartSupportId }));
            Equal(before,ProjectStorage.Serialize(workspace.Project)); workspace.Undo(); Equal(0,workspace.Project.Joists.Length);
        });
        test("run rejects columns, perpendicular, skew, cross-plan and coincident supports",() =>
        {
            var fixture = Fixture(); var a = fixture.Supports[0]; var b = fixture.Supports[1];
            foreach (var invalid in new[] { fixture.Supports[2], b with { Start = P(0,0),End = P(0,240) },
                b with { PlanId = "other" }, b with { Start = P(0,0),End = P(420,0) } })
                Throws<ArgumentException>(() => JoistRunLayout.Create(a,invalid,new Length(50),new Length(50),2,OffsetDirection.Positive));
            Throws<NotSupportedException>(() => JoistRunLayout.Create(b with { Start = P(0,1) },
                a with { End = P(420,2) },new Length(50),new Length(50),2,OffsetDirection.Positive));
        });
        test("vertical runs use signed Y coordinates and descending exact spacing",() =>
        {
            var f = Fixture(); var a = f.Supports[0] with { Start = P(-120,-100),End = P(-120,300) };
            var b = f.Supports[1] with { Start = P(180,300),End = P(180,-100) };
            var run = JoistRunLayout.Create(a,b,new Length(50),new Length(50),4,OffsetDirection.Negative);
            for (var i = 0; i < 4; i++)
            {
                var points = PlacementOperations.Resolve(run[i],[a,b],"roof");
                Equal(P(-120,50-i*50),points.Start); Equal(P(180,50-i*50),points.End);
                Equal(new Length(300),PlacementOperations.DeriveReferenceLength(run[i],[a,b],"roof"));
            }
        });
        test("exact station survives placement dialog round trip and support move",() =>
        {
            var workspace = ProjectWorkspace.FromSample(WithRun()); var joist = workspace.Project.Joists[0];
            Equal(joist.Placement,PlacementDraft.From(joist.Placement,workspace.Supports).ToPlacement());
            var b = workspace.Supports[1];
            workspace.ReplaceSupport(b with { Start = P(420,252),End = P(0,252) });
            Equal(new Length(252),workspace.Project.Joists[0].Definition.ReferenceLength);
            Equal(new Length(50),PlacementOperations.Resolve(workspace.Project.Joists[0].Placement!,workspace.Supports,"roof").Start.X);
            workspace.Undo(); Equal(new Length(240),workspace.Project.Joists[0].Definition.ReferenceLength);
            var before = ProjectStorage.Serialize(workspace.Project);
            Throws<ArgumentException>(() => workspace.ReplaceSupport(b with { End = P(400,240) }));
            Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(true,workspace.CanRedo);
        });
        test("legacy normalized station and exact station reject ambiguous or invalid data",() =>
        {
            var beam = Fixture().Supports[0];
            Equal(P(210,0),PlacementOperations.AttachmentPoint(beam,new SupportAttachment(beam.Id,.5m)));
            Throws<ArgumentException>(() => PlacementOperations.AttachmentPoint(beam,new SupportAttachment(beam.Id,.5m) { DistanceFromStart = new Length(50) }));
            Throws<ArgumentException>(() => PlacementOperations.AttachmentPoint(beam,new SupportAttachment(beam.Id,0) { DistanceFromStart = new Length(-1) }));
            Throws<ArgumentException>(() => PlacementOperations.AttachmentPoint(beam,new SupportAttachment(beam.Id,0) { DistanceFromStart = new Length(421) }));
            var column = Fixture().Supports[2];
            Throws<ArgumentException>(() => PlacementOperations.AttachmentPoint(column,new SupportAttachment(column.Id,0) { DistanceFromStart = new Length(1) }));
        });
        test("copied run keeps end templates notes slope and independent instance identifiers",() =>
        {
            var workspace = ProjectWorkspace.FromSample(WithRun()); var source = workspace.Project.Joists[0];
            workspace.BulkEdit([source.Id],Changes(joists:new() { LeftTemplate = new(workspace.EndDetailLibrary[0].Id),
                NoteAction = BatchNoteAction.AssignCurrent,NoteId = workspace.NoteLibrary[0].Id,Slope = new("recorded slope") }));
            source = workspace.Project.Joists[0];
            var draft = new JoistRunDraft { TemplateJoistId = source.Id,StartSupportId = workspace.Supports[0].Id,
                EndSupportId = workspace.Supports[1].Id,FirstCoordinate = "250\"",Spacing = "50\"",Count = "2" };
            var run = workspace.AddJoistRun(draft.ToRequest(workspace.Project));
            Equal("P5",run[0].PieceMark); Equal("P6",run[1].PieceMark);
            Equal(source.Definition.Left,run[0].Definition.Left); Equal(source.Definition.LeftTemplate,run[0].Definition.LeftTemplate);
            Equal(source.Definition.Slope,run[0].Definition.Slope); Equal(source.Definition.Notes[0],run[0].Definition.Notes[0]);
            Equal(6,workspace.Project.Joists.Select(j => j.Id).Distinct().Count());
            Equal(6,workspace.Bom.Sum(row => row.Quantity));
        });
        test("support bulk update changes checked fields and only matching kinds",() =>
        {
            var fixture = Fixture(); var workspace = ProjectWorkspace.FromSample(fixture);
            workspace.BulkEdit(fixture.Supports.Select(s => s.Id),Changes(new() { UnverifiedReason="Explicit synthetic section change",Section = new(" NEW "),Rotation = new(45),Thickness = new(new Length(10)) }));
            Equal("NEW",workspace.Supports[0].Section); Equal(0m,workspace.Supports[0].RotationDegrees);
            Equal(45m,workspace.Supports[2].RotationDegrees); Equal(45m,workspace.Supports[3].RotationDegrees);
            Equal<Length?>(new Length(10),workspace.Supports[4].Thickness); Equal<Length?>(null,workspace.Supports[0].Thickness);
            Equal(fixture.Supports[2].Start,workspace.Supports[2].Start); Equal("2",workspace.Supports[4].DivisionId);
            workspace.Undo(); Equal(ProjectStorage.Serialize(fixture),ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo);
        });
        test("bulk keeps unselected objects and can clear nullable descriptive fields",() =>
        {
            var fixture = WithRun(); var workspace = ProjectWorkspace.FromSample(fixture);
            workspace.BulkEdit([fixture.Supports[2].Id,fixture.Joists[0].Id],Changes(new() { Section = new(null) },new() { Designation = new("24K12") }));
            Equal<string?>(null,workspace.Supports[2].Section); Equal(fixture.Supports[3],workspace.Supports[3]);
            Equal("24K12",workspace.Project.Joists[0].Definition.Designation); Equal(fixture.Joists[1],workspace.Project.Joists[1]);
            Equal(fixture.Joists[0].Placement,workspace.Project.Joists[0].Placement);
        });
        test("mixed batch validation rolls back support and joist edits and retains redo",() =>
        {
            var fixture = WithRun(); var workspace = ProjectWorkspace.FromSample(fixture);
            workspace.AddBeamBetweenPoints("roof",P(10,0),P(10,240)); workspace.Undo();
            var before = ProjectStorage.Serialize(workspace.Project);
            Throws<ArgumentOutOfRangeException>(() => workspace.BulkEdit([fixture.Supports[2].Id,fixture.Joists[0].Id],
                Changes(new() { Rotation = new(361) },new() { Designation = new("24K12") })));
            Throws<ArgumentException>(() => workspace.BulkEdit([fixture.Supports[2].Id,fixture.Joists[0].Id],
                Changes(new() { Section = new("NEW") },new() { LeftExtension = new(new Length(-1000)) })));
            Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo); Equal(true,workspace.CanRedo);
        });
        test("partial conflicting batch remains visible for re-marking and whole batch stays consistent",() =>
        {
            var f = WithRun(); f = f with { Joists = f.Joists.Select(j => j with { PieceMark = "J1" }).ToImmutableArray() };
            var workspace = ProjectWorkspace.FromSample(f); var before = ProjectStorage.Serialize(f);
            workspace.BulkEdit([f.Joists[0].Id],Changes(joists:new() { Designation = new("24K12") }));
            Equal(2,workspace.Bom.Length); Equal(true,workspace.Bom.All(r => r.HasMarkConflict));
            Throws<InvalidOperationException>(() => BomProjection.Build(workspace.Project));
            workspace.Undo(); Equal(before,ProjectStorage.Serialize(workspace.Project));
            workspace.BulkEdit(f.Joists.Select(j => j.Id),Changes(joists:new() { Designation = new("24K12") }));
            Equal(1,workspace.Bom.Length); Equal(4,workspace.Bom[0].Quantity);
            workspace.Undo(); Equal(before,ProjectStorage.Serialize(workspace.Project));
        });
        test("explicit temporary marks allow selected subset changes without touching shared peers",() =>
        {
            var f = WithRun(); f = f with { Joists = f.Joists.Select(j => j with { PieceMark = "J1" }).ToImmutableArray() };
            var workspace = ProjectWorkspace.FromSample(f);
            workspace.BulkEdit([f.Joists[0].Id,f.Joists[1].Id],Changes(joists:new() { Designation = new("24K12"),TemporaryMarkPrefix = "P" }));
            Equal("P1",workspace.Project.Joists[0].PieceMark); Equal("P2",workspace.Project.Joists[1].PieceMark);
            Equal("J1",workspace.Project.Joists[2].PieceMark); Equal(3,workspace.Bom.Length); Equal(4,workspace.Bom.Sum(r => r.Quantity));
        });
        test("bulk notes preserve order, replace a revision, remove by code and reject incompatible data",() =>
        {
            var f = WithRun(); var workspace = ProjectWorkspace.FromSample(f); var ids = f.Joists.Select(j => j.Id).ToArray();
            var n1 = f.NoteLibrary[0]; var n2 = f.NoteLibrary[1];
            workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.AssignCurrent,NoteId = n1.Id }));
            workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.AssignCurrent,NoteId = n2.Id }));
            var n1r2 = n1 with { Id = Guid.NewGuid(),Revision = "r2" }; workspace.ReviseNoteDefinition(n1.Id,n1r2);
            workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.AssignCurrent,NoteId = n1r2.Id }));
            Equal(new PieceNote("N1","r2"),workspace.Project.Joists[0].Definition.Notes[0]);
            Equal(new PieceNote("N2","r1"),workspace.Project.Joists[0].Definition.Notes[1]);
            var before = ProjectStorage.Serialize(workspace.Project);
            Throws<ArgumentException>(() => workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.AssignCurrent,NoteId = f.NoteLibrary[2].Id })));
            Throws<ArgumentException>(() => workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.AssignCurrent,NoteId = n1.Id })));
            Equal(before,ProjectStorage.Serialize(workspace.Project));
            workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.RemoveCode,NoteId = n1.Id }));
            Equal(new PieceNote("N2","r1"),workspace.Project.Joists[0].Definition.Notes.Single());
            workspace.BulkEdit(ids,Changes(joists:new() { NoteAction = BatchNoteAction.ClearAll }));
            Equal(0,workspace.Project.Joists[0].Definition.Notes.Length);
        });
        test("bulk end assignments retain exact revisions and manual extension clears only its side",() =>
        {
            var workspace = ProjectWorkspace.FromSample(WithRun()); var ids = workspace.Project.Joists.Select(j => j.Id).ToArray();
            workspace.BulkEdit(ids,Changes(joists:new() { LeftTemplate = new(workspace.EndDetailLibrary[0].Id),RightTemplate = new(workspace.EndDetailLibrary[1].Id) }));
            var after = ProjectStorage.Serialize(workspace.Project);
            Equal(new Length(238.5m),workspace.Project.Joists[0].Definition.HorizontalOverallLength);
            Throws<ArgumentException>(() => workspace.BulkEdit(ids,Changes(joists:new() { LeftTemplate = new(workspace.EndDetailLibrary[0].Id),LeftExtension = new(new Length(3)) })));
            Equal(after,ProjectStorage.Serialize(workspace.Project));
            workspace.BulkEdit(ids,Changes(joists:new() { LeftExtension = new(new Length(3)) }));
            Equal<EndDetailTemplateReference?>(null,workspace.Project.Joists[0].Definition.LeftTemplate);
            Equal(new EndDetailTemplateReference("RIGHT","r1"),workspace.Project.Joists[0].Definition.RightTemplate);
            workspace.BulkEdit(ids,Changes(joists:new() { RightTemplate = new(null) }));
            Equal(new Length(-3.5m),workspace.Project.Joists[0].Definition.Right.TopExtension);
            Equal<EndDetailTemplateReference?>(null,workspace.Project.Joists[0].Definition.RightTemplate);
        });
        test("empty stale or no-op batches cannot create history entries",() =>
        {
            var workspace = ProjectWorkspace.FromSample(WithRun()); var before = ProjectStorage.Serialize(workspace.Project);
            var id = workspace.Project.Joists[0].Id;
            Throws<ArgumentException>(() => workspace.BulkEdit([],Changes()));
            Throws<KeyNotFoundException>(() => workspace.BulkEdit([id,Guid.NewGuid()],Changes(joists:new() { Designation = new("24K12") })));
            Equal(0,workspace.BulkEdit([id],Changes()));
            Equal(0,workspace.BulkEdit([id],Changes(joists:new() { Designation = new("24K10") })));
            Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo);
        });
    }
}
