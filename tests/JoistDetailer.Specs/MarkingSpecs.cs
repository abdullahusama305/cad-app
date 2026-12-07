using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class MarkingSpecs
{
    private static Guid Id(int value) => Guid.Parse($"00000000-0000-0000-0000-{value:000000000000}");
    // Synthetic layout only. Group counts follow the marking walkthrough, not a fabricated reconstruction of its geometry.
    internal static ProjectSnapshot Demo()
    {
        var supports = new[] { 0,480 }.Select((y,i) => new SupportElement(Id(100+i),"Demo","B"+(i+1),SupportKind.Beam,
            new(Length.Zero,new(y)),new(new(1000),new(y)),"1","DEMO",null,0)).ToImmutableArray();
        var joists = ImmutableArray.CreateBuilder<JoistInstance>();
        var groups = new[] { (2,"24LH09",0,false),(3,"24K10",3,false),(1,"24K10",3,true),(5,"24LH09",4,false),
            (2,"18K7",5,false),(2,"18K7",6,false),(1,"14KCS3",7,false),(2,"14KCS3",8,false) };
        foreach (var (count,designation,note,tie) in groups)
            for (var n = 0; n < count; n++)
            {
                var index = joists.Count+1; var station = new Length(index*50);
                joists.Add(new JoistInstance(Id(index),"Demo","01","P"+index,
                    new(designation,new(480),ReferenceLengthBasis.GridCenterToCenter,new(new(2)),new(new(2)),null,
                        note == 0 ? [] : [new("P"+note,"demo-1")]))
                { IsTieJoist = tie, IsTemporaryMark = true,
                    Placement = new(PlacementOperations.AtCoordinate(supports[0],station),PlacementOperations.AtCoordinate(supports[1],station)) });
            }
        return new(1,"Marking workflow demo — synthetic geometry",joists.Select(j=>j with {Definition=TestReferenceData.Definition(j.Definition)}).ToImmutableArray())
        {
            Supports = supports.Select(TestReferenceData.Support).ToImmutableArray(), Settings = ProjectSettings.VideoWorkspaceDefaults,
            NoteLibrary = Enumerable.Range(1,8).Select(n => new NoteDefinition(Id(200+n),"P"+n,
                "Demonstration note " + n + "; not a structural instruction",ProjectNoteType.JoistOnly,"demo-1",true)).ToImmutableArray()
        };
    }
    internal static void Run(Action<string,Action> test)
    {
        test("mark preview groups 18 pieces into eight J/TJ groups without mutating data", () =>
        {
            var w = ProjectWorkspace.FromSample(Demo()); var before = ProjectStorage.Serialize(w.Project);
            var preview = w.PreviewMarks(new());
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.CanUndo);
            var rows = BomProjection.Build(preview.Result).ToDictionary(r => r.PieceMark);
            Equal(8,rows.Count); Equal(18,rows.Values.Sum(r => r.Quantity));
            foreach (var (mark,qty) in new[] { ("J1",2),("J2",3),("TJ3",1),("J4",5),("J5",2),("J6",2),("J7",1),("J8",2) }) Equal(qty,rows[mark].Quantity);
            Equal(true,preview.Result.Joists.All(j => !j.IsTemporaryMark && j.AutomaticMark is not null && !PieceIdentity.IsStale(j)));
            w.ApplyMarks(preview); Equal(true,w.Undo()); Equal(before,ProjectStorage.Serialize(w.Project));
            Equal(true,w.Redo()); Equal(8,w.Bom.Length);
        });
        test("video note split re-marks J1 as J1 and J2 and shifts continuous TJ number", () =>
        {
            var w = Marked();
            w.AssignNote(Id(1),Id(201)); w.AssignNote(Id(2),Id(202));
            Equal("J1",w.Project.Joists[0].PieceMark); Equal("J1",w.Project.Joists[1].PieceMark);
            Equal(2,w.Bom.Count(r => r.PieceMark == "J1")); Equal(true,w.Bom.Where(r => r.PieceMark == "J1").All(r => r.HasMarkConflict));
            Throws<InvalidOperationException>(() => BomProjection.Build(w.Project));
            var before = ProjectStorage.Serialize(w.Project); w.ApplyMarks(w.PreviewMarks(new()));
            var rows = BomProjection.Build(w.Project); Equal(9,rows.Length); Equal(18,rows.Sum(r => r.Quantity));
            Equal("J1",w.Project.Joists[0].PieceMark); Equal("J2",w.Project.Joists[1].PieceMark); Equal("TJ4",w.Project.Joists[5].PieceMark);
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(9,w.Bom.Length);
        });
        test("equalized properties merge groups after re-marking and quantities reconcile", () =>
        {
            var w = Marked(); var first = w.Project.Joists[0]; var other = w.Project.Joists[2];
            w.Replace(other with { Definition = first.Definition });
            Equal(true,PieceIdentity.IsStale(w.Project.Joists[2]));
            w.ApplyMarks(w.PreviewMarks(new())); Equal(3,w.Bom.Single(r => r.PieceMark == "J1").Quantity);
            Equal(18,w.Bom.Sum(r => r.Quantity)); Equal(8,w.Bom.Length);
        });
        test("changing every member of a mark still requires re-marking and undo restores current stamps", () =>
        {
            var w = Marked(); var before = ProjectStorage.Serialize(w.Project);
            w.BulkEdit([Id(1),Id(2)],new(new(),new() { Slope = new("1/12") }));
            Equal(false,w.Bom[0].HasMarkConflict); Equal(true,w.Bom[0].HasStaleMark);
            Throws<InvalidOperationException>(() => BomProjection.Build(w.Project));
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.Bom.Any(r => r.NeedsRemark));
        });
        test("signature distinguishes every modeled end note slope role and template property", () =>
        {
            var first = Demo().Joists[0]; var d = first.Definition;
            var variants = new[] { d with { Designation = "OTHER" },d with { ReferenceLength = new(481) },d with { ReferenceBasis = ReferenceLengthBasis.InsideWallFaces },
                d with { Left = d.Left with { TopExtension = new(3) } },d with { Right = d.Right with { TopExtension = new(3) } },
                d with { Left = d.Left with { SeatType = "X" } },d with { Left = d.Left with { Clearance = Length.Zero } },
                d with { Left = d.Left with { BearingDepth = Length.Zero } },d with { Left = d.Left with { SeatHole = Length.Zero } },
                d with { Left = d.Left with { BottomChordExtension = Length.Zero } },d with { Slope = "0" },
                d with { LeftTemplate = new("END","r1") },d with { RightTemplate = new("END","r1") },d with { Notes = [new("P1","r1")] } };
            foreach (var definition in variants) Equal(false,PieceIdentity.Signature(first) == PieceIdentity.Signature(first with { Definition = definition }));
            Equal(false,PieceIdentity.Signature(first) == PieceIdentity.Signature(first with { IsTieJoist = true }));
            var noted = first with { Definition = d with { Notes = [new("P1","r1"),new("P2","r1")] } };
            Equal(false,PieceIdentity.Signature(noted) == PieceIdentity.Signature(noted with { Definition = noted.Definition with { Notes = [new("P2","r1"),new("P1","r1")] } }));
            Equal(false,PieceIdentity.Signature(noted) == PieceIdentity.Signature(noted with { Definition = noted.Definition with { Notes = [new("P1","r2"),new("P2","r1")] } }));
        });
        test("signature treats decimal scales equally and excludes instance plan sequence position and mark", () =>
        {
            var j = Demo().Joists[0]; var other = j with { Id = Id(999),PlanId = "Other",SequenceId = "02",PieceMark = "X99", Placement = null,
                Definition = j.Definition with { ReferenceLength = new(480.000m),Left = new(new(2.0000m)) } };
            Equal(PieceIdentity.Signature(j),PieceIdentity.Signature(other));
        });
        test("selected-only marking reserves unselected marks and preserves all their records", () =>
        {
            var w = Marked(); var original = w.Project; var preview = w.PreviewMarks(new() { SelectedOnly = true,SelectedIds = [Id(1)] });
            Equal("J9",preview.Result.Joists[0].PieceMark);
            for (var i = 1; i < original.Joists.Length; i++) Equal(original.Joists[i],preview.Result.Joists[i]);
        });
        test("selected-only regroup can reuse a matching unselected mark without renaming its members", () =>
        {
            var w = Marked(); var original = w.Project;
            var preview = w.PreviewMarks(new() { SelectedOnly = true, SelectedIds = [Id(1)], RegroupWithOtherItems = true });
            Equal("J1",preview.Result.Joists[0].PieceMark);
            Equal(original.Joists[1],preview.Result.Joists[1]); Equal(0,preview.RemainingReviewCount);
        });
        test("retained inconsistent or stale groups are never reused", () =>
        {
            var w = Marked(); var a = w.Project.Joists[0]; w.Replace(a with { Definition = a.Definition with { Slope = "1/12" } });
            var p = w.PreviewMarks(new() { SelectedOnly = true,SelectedIds = [Id(3)],RegroupWithOtherItems = true });
            Equal(true,p.RemainingReviewCount >= 2);
            var only = w.Project with { Joists = [w.Project.Joists[0], w.Project.Joists[0] with { Id = Id(999),PieceMark = "P99",IsTemporaryMark = true,AutomaticMark = null }] };
            var preview = PieceMarker.Preview(only,new() { ReplaceExisting = false,RegroupWithRetainedItems = true });
            Equal("J2",preview.Result.Joists[1].PieceMark); Equal("J1",preview.Result.Joists[0].PieceMark);
        });
        test("keep-existing marks only temporary pieces and respects retained regroup option", () =>
        {
            var w = Marked(); var j = w.Project.Joists[0]; w.Add(j with { Id = Id(999),Placement = null,PieceMark = "P99",IsTemporaryMark = true,AutomaticMark = null });
            var p = w.PreviewMarks(new() { ReplaceExisting = false,RegroupWithRetainedItems = true }); Equal("J1",p.Result.Joists[^1].PieceMark);
            p = w.PreviewMarks(new() { ReplaceExisting = false,RegroupWithRetainedItems = false }); Equal("J9",p.Result.Joists[^1].PieceMark);
            Equal(j,p.Result.Joists[0]);
        });
        test("custom prefixes starts and independent TJ counters are supported", () =>
        {
            var preview = PieceMarker.Preview(Demo(),new() { JoistPrefix = "K-",TiePrefix = "T-",StartNumber = 20,TieStartNumber = 7,ContinuousTieNumbers = false });
            Equal("K-20",preview.Result.Joists[0].PieceMark); Equal("T-7",preview.Result.Joists[5].PieceMark); Equal("K-22",preview.Result.Joists[6].PieceMark);
        });
        test("four scan corners control row and column ordering", () =>
        {
            var d = Demo(); var supports = Enumerable.Range(0,4).Select(i => d.Supports[0] with { Id = Id(100+i),Name = "B"+i,
                Start = new(Length.Zero,new(i*100)), End = new(new(1000),new(i*100)) }).ToImmutableArray();
            var joists = Enumerable.Range(0,4).Select(i => d.Joists[i] with { Id = Id(i+1),Definition = d.Joists[0].Definition with { Slope = i.ToString(),ReferenceLength = new(100) },
                Placement = new(PlacementOperations.AtCoordinate(supports[i/2*2],new((i%2+1)*100)),PlacementOperations.AtCoordinate(supports[i/2*2+1],new((i%2+1)*100))) }).ToImmutableArray();
            var p = d with { Supports = supports,Joists = joists };
            foreach (var (corner,order) in new[] { (MarkScanCorner.BottomLeft,"1,2,3,4"),(MarkScanCorner.BottomRight,"2,1,4,3"),
                (MarkScanCorner.TopLeft,"3,4,1,2"),(MarkScanCorner.TopRight,"4,3,2,1") })
                Equal(order,string.Join(",",PieceMarker.Preview(p,new() { Corner = corner }).Changes.Select(c => Array.IndexOf(joists.ToArray(),joists.Single(j => j.Id == c.Id))+1)));
        });
        test("unplaced order and repeated marking are stable across save reorder and reopening", () =>
        {
            var p = Demo(); p = p with { Joists = p.Joists.Select(j => j with { Placement = null }).Reverse().ToImmutableArray() };
            var first = PieceMarker.Preview(p,new()).Result;
            var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(first));
            var second = PieceMarker.Preview(reopened,new()).Result;
            Equal(ProjectStorage.Serialize(first),ProjectStorage.Serialize(second));
            var w = ProjectWorkspace.FromSample(first); w.ApplyMarks(w.PreviewMarks(new())); Equal(false,w.CanUndo);
        });
        test("plan filtering marks only its plan while exact groups can span plans and sequences", () =>
        {
            var p = Demo(); var a = p.Joists[0] with { Placement = null,IsTemporaryMark = false,PieceMark = "J1" };
            var b = a with { Id = Id(999),PlanId = "Other",SequenceId = "02",PieceMark = "P99",IsTemporaryMark = true };
            p = p with { Joists = [a,b] };
            var preview = PieceMarker.Preview(p,new() { PlanId = "Other",RegroupWithOtherItems = true });
            Equal(a,preview.Result.Joists[0]); Equal("J1",preview.Result.Joists[1].PieceMark);
            var row = BomProjection.Build(preview.Result).Single(); Equal(2,row.Quantity); Equal(2,row.ByPlan.Count); Equal(2,row.BySequence.Count);
        });
        test("case-insensitive reserved marks and continuous TJ slots cannot collide", () =>
        {
            var p = Demo(); var a = p.Joists[0] with { PieceMark = "tj1",IsTemporaryMark = false,IsTieJoist = true };
            var b = p.Joists[1] with { PieceMark = "P1" }; p = p with { Joists = [a,b] };
            var result = PieceMarker.Preview(p,new() { SelectedOnly = true, SelectedIds = [b.Id] }).Result;
            Equal("J2",result.Joists[1].PieceMark); Equal(a,result.Joists[0]);
        });
        test("invalid scope prefix counters and exhausted numbering leave data and history untouched", () =>
        {
            var w = ProjectWorkspace.FromSample(Demo()); var before = ProjectStorage.Serialize(w.Project);
            foreach (var options in new[] { new PieceMarkingOptions { SelectedOnly = true },new() { SelectedOnly = true,SelectedIds = [Id(999)] },
                new() { PlanId = "missing" },new() { JoistPrefix = "J1" },new() { TiePrefix = "j" },new() { StartNumber = 0 },
                new() { StartNumber = int.MaxValue },new() { Corner = (MarkScanCorner)99 } })
                Throws<ArgumentException>(() => w.PreviewMarks(options));
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.CanUndo);
        });
        test("stale preview cannot overwrite intervening edits or their undo history", () =>
        {
            var w = ProjectWorkspace.FromSample(Demo()); var p = w.PreviewMarks(new());
            var j = w.Project.Joists[0]; w.Replace(j with { SequenceId = "02" }); var before = ProjectStorage.Serialize(w.Project);
            Throws<InvalidOperationException>(() => w.ApplyMarks(p)); Equal(before,ProjectStorage.Serialize(w.Project));
            w.Undo(); Equal("01",w.Project.Joists[0].SequenceId);
        });
        test("property dialog and bulk classification preserve automatic history and invalidate changed pieces", () =>
        {
            var w = Marked(); var j = w.Project.Joists[0]; var draft = JoistDraft.From(j); draft.Left.TopExtension = "3\"";
            w.Replace(draft.ToInstance(j.Id) with { Placement = j.Placement });
            Equal(j.AutomaticMark,w.Project.Joists[0].AutomaticMark); Equal(true,PieceIdentity.IsStale(w.Project.Joists[0]));
            w.Undo(); w.BulkEdit([j.Id],new(new(),new() { IsTieJoist = new(true) }));
            Equal(true,w.Project.Joists[0].IsTieJoist); Equal(true,PieceIdentity.IsStale(w.Project.Joists[0]));
            w.ApplyMarks(w.PreviewMarks(new())); Equal("TJ1",w.Project.Joists[0].PieceMark);
        });
        test("support geometry change flags automatic marks even when all members still agree", () =>
        {
            var w = Marked(); var beam = w.Supports[1];
            w.ReplaceSupport(beam with { Start = beam.Start with { Y = new(490) },End = beam.End with { Y = new(490) } });
            Equal(true,w.Project.Joists.All(PieceIdentity.IsStale)); Equal(false,w.Bom.Any(r => r.HasMarkConflict));
            w.ApplyMarks(w.PreviewMarks(new())); Equal(false,w.Bom.Any(r => r.NeedsRemark)); Equal(18,BomProjection.Build(w.Project).Sum(r => r.Quantity));
        });
        test("repeated tie joists copy their classification but receive fresh temporary marks", () =>
        {
            var p = Demo(); var w = ProjectWorkspace.FromSample(p);
            var draft = new JoistRunDraft { StartSupportId = p.Supports[0].Id,EndSupportId = p.Supports[1].Id,
                TemplateJoistId = p.Joists[5].Id,FirstCoordinate = "925\"",Spacing = "25\"",Count = "2" };
            var run = w.AddJoistRun(draft.ToRequest(p));
            Equal(true,run.All(j => j.IsTieJoist && j.IsTemporaryMark && j.AutomaticMark is null));
        });
        test("draft mark conflicts and stamps survive save reopen and remain export-blocked", () =>
        {
            var w = Marked(); var j = w.Project.Joists[0]; w.Replace(j with { Definition = j.Definition with { Slope = "1/12" } });
            var path = Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".joist.json");
            try { w.Save(path); var reopened = ProjectWorkspace.Open(path); Equal(9,reopened.Bom.Length);
                Equal(true,reopened.Bom.Any(r => r.HasMarkConflict)); Throws<InvalidOperationException>(() => BomProjection.Build(reopened.Project)); }
            finally { File.Delete(path); }
        });
        test("Excel rejects stale or temporary marks before touching an existing output and exports after marking", () =>
        {
            var w = ProjectWorkspace.FromSample(Demo()); var path = Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xlsx");
            try
            {
                File.WriteAllText(path,"keep this file"); Throws<InvalidOperationException>(() => ExcelBomExporter.Save(path,w.Project));
                Equal("keep this file",File.ReadAllText(path)); w.ApplyMarks(w.PreviewMarks(new())); ExcelBomExporter.Save(path,w.Project);
                using var archive = System.IO.Compression.ZipFile.OpenRead(path);
                using var reader = new StreamReader(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open()); var xml = reader.ReadToEnd();
                Equal(true,xml.Contains("TJ3")); Equal(false,xml.Contains(">P18<"));
            }
            finally { File.Delete(path); }
        });
    }
    private static ProjectWorkspace Marked() { var w = ProjectWorkspace.FromSample(Demo()); w.ApplyMarks(w.PreviewMarks(new())); return w; }
    private static void Equal<T>(T expected,T actual) { if (!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Throws<T>(Action action) where T:Exception { try { action(); } catch(T) { return; } throw new Exception("Expected "+typeof(T).Name); }
}
