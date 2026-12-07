using System.Collections.Immutable;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

if (args is ["--viewport-performance", var viewportFolder]) {ViewportInteractionSpecs.WritePerformanceReport(viewportFolder);return 0;}

if (args is ["--write-section-gallery", var galleryFolder]) {SectionIllustrationSpecs.WriteSamples(galleryFolder);return 0;}

var failures = new List<string>();
var passed = 0;

void Test(string name, Action body)
{
    try { body(); passed++; Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures.Add($"{name}: {ex.Message}"); Console.WriteLine($"FAIL {name}: {ex.Message}"); }
}

void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"Expected {expected}; got {actual}");
}

void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}");
}

foreach (var text in new[] { "15'-3 1/4\"", "15' 3-1/4\"", "183.25\"" })
    Test($"architectural input {text}", () => Equal(183.25m, Length.Parse(text).Inches));
Test("decimal feet preserve precision", () => Equal(183.2496m, Length.Parse("15.2708'").Inches));
Test("negative extension", () => Equal(-4.5m, Length.Parse("-4 1/2\"").Inches));
Test("addition refuses silent decimal precision loss", () =>
    Throws<OverflowException>(() => _ = new Length(decimal.MaxValue) + new Length(.1m)));
Test("decimal feet conversion refuses silent precision loss", () =>
    Throws<OverflowException>(() => Length.Parse("1.2345678901234567890123456789'")));
Test("exact cancellation and mixed-scale addition retain digits", () =>
{
    Equal(new Length(.375m), new Length(.25m) + new Length(.125m));
    Equal(Length.Zero, new Length(decimal.MaxValue) - new Length(decimal.MaxValue));
});
Test("fraction-only inch input", () => Equal(.125m, Length.Parse("1/8\"").Inches));
Test("exact format does not round", () => Equal("183.2496\"", Length.Parse("15.2708'").ToArchitecturalExact()));
Test("exact architectural format", () => Equal("15'-3 1/4\"", new Length(183.25m).ToArchitecturalExact()));
Test("explicit display rounding carries a foot", () => Equal("1'-0\"", new Length(11.99m).Format(16, MidpointRounding.AwayFromZero)));
Test("display formatting does not change stored input", () =>
{
    var length = new Length(183.2496m);
    _ = length.Format(16, MidpointRounding.AwayFromZero);
    Equal(183.2496m, length.Inches);
});
Test("formatting and parsing ignore current locale", () =>
{
    var previous = CultureInfo.CurrentCulture;
    try
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        Equal("183.2496\"", Length.Parse("183.2496\"").ToArchitecturalExact());
    }
    finally { CultureInfo.CurrentCulture = previous; }
});
foreach (var invalid in new[] { "----", "15", "3/0\"", "1/3\"", "1/2048\"", "1.5' 3\"", "1 4/4\"", "NaN\"", "0.00000000000000000000000000001\"" })
{
    Test($"reject unsupported input {invalid}", () => Throws<FormatException>(() => Length.Parse(invalid)));
}

using var fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "charlotte-observed.json")));
var sourceRows = fixture.RootElement.GetProperty("rows").EnumerateArray().ToArray();
var instances = ImmutableArray.CreateBuilder<JoistInstance>();
var nextId = 1;
foreach (var row in sourceRows)
{
    string Value(string key) => row.GetProperty(key).GetString()!;
    var definition = new JoistDefinition(
        Value("designation"), Length.Parse(Value("reference_length")), ReferenceLengthBasis.Unspecified,
        new EndDetail(Length.Parse(Value("extension_left"))), new EndDetail(Length.Parse(Value("extension_right"))),
        null, row.GetProperty("note_codes").EnumerateArray()
            .Select(n => new PieceNote(n.GetString()!, "observed-sample-pending-review")).ToImmutableArray());
    definition=TestReferenceData.Definition(definition);
    var mark = Value("mark");
    Test($"Charlotte {mark} matches printed overall length", () =>
        Equal(Length.Parse(Value("overall_length")), definition.HorizontalOverallLength));
    for (var n = 0; n < row.GetProperty("quantity").GetInt32(); n++)
        instances.Add(new JoistInstance(Guid.Parse($"00000000-0000-0000-0000-{nextId++:D12}"),
            Value("plan"), "01", mark, definition));
}
var project = new ProjectSnapshot(ProjectSnapshot.CurrentSchemaVersion, "Charlotte evidence fixture", instances.ToImmutable());
Test("Charlotte has 91 instances and 18 BOM marks", () =>
{
    var bom = BomProjection.Build(project);
    Equal(91, project.Joists.Length);
    Equal(18, bom.Length);
    Equal(91, bom.Sum(r => r.Quantity));
});
Test("all BOM row quantities match independent PDF fixture", () =>
{
    var bom = BomProjection.Build(project).ToDictionary(r => r.PieceMark);
    foreach (var row in sourceRows)
        Equal(row.GetProperty("quantity").GetInt32(), bom[row.GetProperty("mark").GetString()!].Quantity);
});
Test("plan counts reconcile with drawing observations", () =>
{
    var counts = project.Joists.GroupBy(j => j.PlanId).ToDictionary(g => g.Key, g => g.Count());
    Equal(37, counts["low_roof"]); Equal(42, counts["high_roof"]); Equal(12, counts["car_wash"]);
});
Test("matching geometry with different notes cannot share a mark", () =>
{
    var first = project.Joists.First(j => j.PieceMark == "J1");
    var second = project.Joists.First(j => j.PieceMark == "J2") with { PieceMark = "J1" };
    Throws<InvalidOperationException>(() => BomProjection.Build(project with { Joists = [first, second] }));
});
Test("missing bottom chord dimension differs from explicit zero", () =>
{
    var first = project.Joists[0];
    var other = first with { Id = Guid.NewGuid(), Definition = first.Definition with
        { Left = first.Definition.Left with { BottomChordExtension = Length.Zero } } };
    Throws<InvalidOperationException>(() => BomProjection.Build(project with { Joists = [first, other] }));
});
Test("changed note content revision cannot silently merge", () =>
{
    var first = project.Joists[0];
    var other = first with { Id = Guid.NewGuid(), Definition = first.Definition with
        { Notes = first.Definition.Notes.SetItem(0, first.Definition.Notes[0] with { ContentRevision = "revised" }) } };
    Throws<InvalidOperationException>(() => BomProjection.Build(project with { Joists = [first, other] }));
});
Test("revisioned project note library assigns current notes and preserves historical assignments", () =>
{
    var workspace = ProjectWorkspace.New("Notes");
    var joist = project.Joists[0] with
    {
        Id = Guid.NewGuid(), PieceMark = "NTEST",
        Definition = project.Joists[0].Definition with { Notes = [] }
    };
    workspace.Add(joist);
    var revision1 = new NoteDefinition(Guid.NewGuid(), "N1", "First project note",
        ProjectNoteType.JoistOnly, "r1", true);
    workspace.AddNoteDefinition(revision1);
    workspace.AssignNote(joist.Id, revision1.Id);
    Equal(new PieceNote("N1", "r1"), workspace.Project.Joists.Single().Definition.Notes.Single());
    Equal(NoteAssignmentStatus.Resolved, NoteLibraryOperations.Status(
        workspace.Project.Joists.Single().Definition.Notes.Single(), workspace.NoteLibrary));
    var revision2 = new NoteDefinition(Guid.NewGuid(), "N1", "Revised project note",
        ProjectNoteType.JoistOnly, "r2", true);
    workspace.ReviseNoteDefinition(revision1.Id, revision2);
    Equal(false, workspace.NoteLibrary.Single(note => note.Id == revision1.Id).IsCurrent);
    Equal("r1", workspace.Project.Joists.Single().Definition.Notes.Single().ContentRevision);
    Throws<InvalidOperationException>(() => workspace.RemoveNoteDefinition(revision1.Id));
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project));
    Equal(2, reopened.NoteLibrary.Length);
    Equal("Revised project note", reopened.NoteLibrary.Single(note => note.IsCurrent).Description);
});
Test("project note library rejects duplicate current codes and incompatible note assignment", () =>
{
    var workspace = ProjectWorkspace.New("Note guards");
    var joist = project.Joists[0] with
    {
        Id = Guid.NewGuid(), PieceMark = "NTEST",
        Definition = project.Joists[0].Definition with { Notes = [] }
    };
    workspace.Add(joist);
    var typical = new NoteDefinition(Guid.NewGuid(), "T1", "Typical list note",
        ProjectNoteType.TypicalJoist, "r1", true);
    workspace.AddNoteDefinition(typical);
    Throws<InvalidOperationException>(() => workspace.AssignNote(joist.Id, typical.Id));
    var before = ProjectStorage.Serialize(workspace.Project);
    Throws<ArgumentException>(() => workspace.AddNoteDefinition(new NoteDefinition(
        Guid.NewGuid(), "t1", "Duplicate current code", ProjectNoteType.JoistOnly, "r2", true)));
    Equal(before, ProjectStorage.Serialize(workspace.Project));
    Equal(NoteAssignmentStatus.Unresolved, NoteLibraryOperations.Status(
        project.Joists[0].Definition.Notes[0], []));
});
Test("revisioned end-detail library assigns exact left and right values and preserves history", () =>
{
    var workspace = ProjectWorkspace.New("End details");
    var joist = project.Joists[0] with
    {
        Id = Guid.NewGuid(), PieceMark = "ETEST",
        Definition = project.Joists[0].Definition with { Notes = [] }
    };
    workspace.Add(joist);
    var first = new EndDetailTemplate(Guid.NewGuid(), "BEAM-A", "Resting on beam example", "r1", true,
        new EndDetail(Length.Parse("3\""), "BEAM", Length.Parse("1\""), Length.Parse("4\"")));
    workspace.AddEndDetailTemplate(first);
    workspace.AssignEndDetail(joist.Id, first.Id, left: true);
    var assigned = workspace.Project.Joists.Single().Definition;
    Equal(first.Detail, assigned.Left);
    Equal(new EndDetailTemplateReference("BEAM-A", "r1"), assigned.LeftTemplate);
    Equal(EndDetailAssignmentStatus.Resolved,
        EndDetailLibraryOperations.Status(assigned.Left, assigned.LeftTemplate, workspace.EndDetailLibrary));
    var second = first with
    {
        Id = Guid.NewGuid(), Revision = "r2", IsCurrent = true,
        Detail = first.Detail with { TopExtension = Length.Parse("4\"") }
    };
    workspace.ReviseEndDetailTemplate(first.Id, second);
    Equal(false, workspace.EndDetailLibrary.Single(item => item.Id == first.Id).IsCurrent);
    Equal("r1", workspace.Project.Joists.Single().Definition.LeftTemplate!.Revision);
    Throws<InvalidOperationException>(() => workspace.RemoveEndDetailTemplate(first.Id));
    workspace.AssignEndDetail(joist.Id, second.Id, left: false);
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project));
    Equal(2, reopened.EndDetailLibrary.Length);
    Equal("r1", reopened.Joists.Single().Definition.LeftTemplate!.Revision);
    Equal("r2", reopened.Joists.Single().Definition.RightTemplate!.Revision);
});
Test("end-detail library rejects duplicate current names and resolved value mismatches", () =>
{
    var detail = new EndDetail(Length.Parse("3\""), "BEAM");
    var template = new EndDetailTemplate(Guid.NewGuid(), "S1", "Reviewed example", "r1", true, detail);
    var joist = project.Joists[0] with
    {
        Id = Guid.NewGuid(), PieceMark = "ELIB", Definition = project.Joists[0].Definition with
        {
            Notes = [], Left = detail, LeftTemplate = new EndDetailTemplateReference("S1", "r1")
        }
    };
    var candidate = project with { Joists = [joist], EndDetailLibrary = [template] };
    candidate.Validate();
    Throws<ArgumentException>(() => (candidate with
    {
        EndDetailLibrary = [template, template with { Id = Guid.NewGuid(), Revision = "r2" }]
    }).Validate());
    Throws<ArgumentException>(() => (candidate with
    {
        Joists = [joist with { Definition = joist.Definition with
        { Left = detail with { TopExtension = Length.Parse("4\"") } } }]
    }).Validate());
    var unresolved = candidate with { EndDetailLibrary = [] };
    unresolved.Validate();
    Equal(EndDetailAssignmentStatus.Unresolved, EndDetailLibraryOperations.Status(
        unresolved.Joists.Single().Definition.Left, unresolved.Joists.Single().Definition.LeftTemplate, []));
});
Test("end-detail revision identity participates in mark grouping and manual edits clear stale references", () =>
{
    var first = project.Joists[0] with
    {
        Id = Guid.NewGuid(), PieceMark = "EQUAL", Definition = project.Joists[0].Definition with
        { Notes = [], LeftTemplate = new EndDetailTemplateReference("SAME", "r1") }
    };
    var second = first with
    {
        Id = Guid.NewGuid(), Definition = first.Definition with
        { LeftTemplate = new EndDetailTemplateReference("SAME", "r2") }
    };
    Throws<InvalidOperationException>(() => BomProjection.Build(project with { Joists = [first, second] }));
    var draft = JoistDraft.From(first);
    Equal(first.Definition.LeftTemplate, draft.ToInstance(first.Id).Definition.LeftTemplate);
    draft.Left.TopExtension = (first.Definition.Left.TopExtension + Length.Parse("1/8\"")).ToArchitecturalExact();
    Equal<EndDetailTemplateReference?>(null, draft.ToInstance(first.Id).Definition.LeftTemplate);
});
Test("sequence counts do not duplicate physical pieces", () =>
{
    var first = project.Joists[0];
    var second = project.Joists[1] with { SequenceId = "02" };
    var row = BomProjection.Build(project with { Joists = [first, second] }).Single();
    Equal(2, row.Quantity); Equal(1, row.BySequence["01"]); Equal(1, row.BySequence["02"]);
});
Test("duplicate physical IDs are rejected", () =>
    Throws<ArgumentException>(() => BomProjection.Build(project with { Joists = [project.Joists[0], project.Joists[0]] })));
Test("edit, explicit mark split, undo and redo retain quantities", () =>
{
    var session = new ProjectSession(project);
    var first = project.Joists[0];
    session.Replace(first with { PieceMark = "REVIEW-NEW", Definition = first.Definition with
        { Left = first.Definition.Left with { TopExtension = first.Definition.Left.TopExtension + Length.Parse("1/8\"") } } });
    var changed = BomProjection.Build(session.Current);
    Equal(19, changed.Length); Equal(91, changed.Sum(r => r.Quantity));
    Equal(1, changed.Single(r => r.PieceMark == "J1").Quantity);
    Equal(first.Definition.HorizontalOverallLength + Length.Parse("1/8\""),
        changed.Single(r => r.PieceMark == "REVIEW-NEW").Definition.HorizontalOverallLength);
    Equal(true, session.Undo()); Equal(18, BomProjection.Build(session.Current).Length);
    Equal(true, session.Redo()); Equal(19, BomProjection.Build(session.Current).Length);
});
Test("deletion and undo update the projected BOM", () =>
{
    var session = new ProjectSession(project);
    session.Remove(project.Joists[0].Id);
    Equal(90, BomProjection.Build(session.Current).Sum(r => r.Quantity));
    Equal(true, session.Undo()); Equal(91, BomProjection.Build(session.Current).Sum(r => r.Quantity));
});
Test("editing after undo clears redo", () =>
{
    var session = new ProjectSession(project);
    session.Remove(project.Joists[0].Id); session.Undo();
    session.Remove(project.Joists[1].Id);
    Equal(false, session.Redo());
});
Test("project JSON round-trip preserves IDs, notes, decimals and BOM", () =>
{
    var original = ProjectStorage.Serialize(project);
    var reopened = ProjectStorage.Deserialize(original);
    Equal(original, ProjectStorage.Serialize(reopened));
    Equal(91, BomProjection.Build(reopened).Sum(r => r.Quantity));
    foreach (var mark in new[] { "J15", "J16", "J17", "J18" })
        Equal(true, reopened.Joists.First(j => j.PieceMark == mark).Definition.Notes.Any(n => n.Code == "SD2"));
});
Test("unknown project schema is rejected", () =>
    Throws<NotSupportedException>(() => ProjectStorage.Deserialize(ProjectStorage.Serialize(project).Replace($"\"SchemaVersion\": {ProjectSnapshot.CurrentSchemaVersion}", "\"SchemaVersion\": 999"))));
Test("disk save/reopen and invalid replacement preserve the previous project", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "joist-detailer-spec-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        ProjectStorage.Save(path, project);
        Equal(91, BomProjection.Build(ProjectStorage.Load(path)).Sum(r => r.Quantity));
        Throws<NotSupportedException>(() => ProjectStorage.Save(path, project with { SchemaVersion = 99 }));
        Equal(91, BomProjection.Build(ProjectStorage.Load(path)).Sum(r => r.Quantity));
    }
    finally { if (File.Exists(path)) File.Delete(path); }
});
Test("autosave recovery is atomic validated and reopens as dirty work", () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "joist-recovery-specs-" + Guid.NewGuid().ToString("N"));
    var path = Path.Combine(directory, "recovery.joist-recovery.json");
    var originalPath = Path.Combine(directory, "job.joist.json");
    try
    {
        var recovery = new ProjectRecovery(ProjectRecovery.CurrentSchemaVersion,
            new DateTimeOffset(2026, 9, 22, 5, 30, 0, TimeSpan.Zero), originalPath, project);
        ProjectRecoveryStorage.Save(path, recovery);
        var reopened = ProjectRecoveryStorage.Load(path);
        Equal(originalPath, reopened.OriginalProjectPath);
        Equal(91, BomProjection.Build(reopened.Project).Sum(row => row.Quantity));
        var workspace = ProjectWorkspace.Recover(reopened);
        Equal(true, workspace.IsDirty);
        Equal(originalPath, workspace.FilePath);
        Throws<NotSupportedException>(() => ProjectRecoveryStorage.Save(path,
            recovery with { SchemaVersion = 99 }));
        Equal(91, BomProjection.Build(ProjectRecoveryStorage.Load(path).Project).Sum(row => row.Quantity));
        Throws<ArgumentException>(() => (recovery with { OriginalProjectPath = "relative.joist.json" }).Validate());
    }
    finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
});
Test("application autosave preferences persist and validate observed interval controls", () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "joist-preferences-specs-" + Guid.NewGuid().ToString("N"));
    var path = Path.Combine(directory, "preferences.json");
    try
    {
        Equal(3, ApplicationPreferencesStorage.LoadOrDefault(path).AutoSaveMinutes);
        var preferences = new ApplicationPreferences(ApplicationPreferences.CurrentSchemaVersion,
            true, true, 5);
        ApplicationPreferencesStorage.Save(path, preferences);
        var reopened = ApplicationPreferencesStorage.LoadOrDefault(path);
        Equal(true, reopened.AutoSaveEnabled);
        Equal(true, reopened.ConfirmAutoSave);
        Equal(5, reopened.AutoSaveMinutes);
        Throws<ArgumentOutOfRangeException>(() => (preferences with { AutoSaveMinutes = 0 }).Validate());
        Throws<NotSupportedException>(() => ApplicationPreferencesStorage.Save(path,
            preferences with { SchemaVersion = 99 }));
        Equal(5, ApplicationPreferencesStorage.LoadOrDefault(path).AutoSaveMinutes);
    }
    finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
});
Test("missing SJI reference data never reports valid", () =>
    Equal(DesignationStatus.ReferenceDataUnavailable, new UnconfiguredDesignationValidator().Check(project.Joists[0].Definition).Status));

Test("workspace retains conflicting draft definitions for re-marking with undo", () =>
{
    var workspace = ProjectWorkspace.FromSample(project);
    var original = ProjectStorage.Serialize(workspace.Project);
    var draft = JoistDraft.From(project.Joists[0]);
    draft.Left.TopExtension = "5\"";
    workspace.Replace(draft.ToInstance(project.Joists[0].Id));
    Equal(19, workspace.Bom.Length); Equal(91, workspace.Bom.Sum(r => r.Quantity));
    Equal(true, workspace.Bom.Any(r => r.HasMarkConflict));
    Throws<InvalidOperationException>(() => BomProjection.Build(workspace.Project));
    Equal(true, workspace.Undo()); Equal(original, ProjectStorage.Serialize(workspace.Project));
});
Test("workspace add/delete/undo/redo retains instance quantities", () =>
{
    var workspace = ProjectWorkspace.New("New test");
    workspace.Add(project.Joists[0]);
    Equal(1, workspace.Bom.Single().Quantity);
    Throws<ArgumentException>(() => workspace.Add(project.Joists[0]));
    Equal(1, workspace.Project.Joists.Length);
    workspace.Remove(project.Joists[0].Id);
    Equal(0, workspace.Bom.Length);
    workspace.Undo(); Equal(1, workspace.Bom.Single().Quantity);
    workspace.Redo(); Equal(0, workspace.Bom.Length);
});
Test("editor round-trip retains all modeled fields including optional details and revisions", () =>
{
    var instance = project.Joists[0] with { Definition = project.Joists[0].Definition with
    {
        Slope = "1/4 per foot", ReferenceBasis = ReferenceLengthBasis.InsideWallFaces,
        Left = new EndDetail(new Length(-4.5m), "SD1", new Length(.25m), new Length(2.5m), new Length(1.5m), Length.Zero),
        Right = new EndDetail(new Length(4.25m), "SD2", null, new Length(5m), null, new Length(7m))
    } };
    var roundTrip = JoistDraft.From(instance).ToInstance(instance.Id);
    Equal(ProjectStorage.Serialize(project with { Joists = [instance] }),
        ProjectStorage.Serialize(project with { Joists = [roundTrip] }));
});
Test("editor distinguishes blank from zero and rejects malformed note revisions", () =>
{
    var draft = JoistDraft.From(project.Joists[0]);
    draft.Left.Clearance = ""; draft.Right.Clearance = "0\"";
    var parsed = draft.ToInstance(project.Joists[0].Id);
    Equal<Length?>(null, parsed.Definition.Left.Clearance);
    Equal<Length?>(Length.Zero, parsed.Definition.Right.Clearance);
    draft.Notes = "SD2";
    Throws<FormatException>(() => draft.ToInstance(project.Joists[0].Id));
});
Test("save state follows undo and redo and failed open leaves current workspace usable", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "joist-workspace-spec-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        var workspace = ProjectWorkspace.FromSample(project);
        Equal(true, workspace.IsDirty); Equal<string?>(null, workspace.FilePath);
        workspace.Save(path); Equal(false, workspace.IsDirty);
        workspace.Remove(project.Joists[0].Id); Equal(true, workspace.IsDirty);
        workspace.Undo(); Equal(false, workspace.IsDirty);
        workspace.Redo(); Equal(true, workspace.IsDirty);
        var reopened = ProjectWorkspace.Open(path);
        Equal(false, reopened.IsDirty); Equal(91, reopened.Project.Joists.Length);
        File.WriteAllText(path, "{invalid json}");
        Throws<JsonException>(() => ProjectWorkspace.Open(path));
        Equal(90, workspace.Bom.Sum(r => r.Quantity));
    }
    finally { if (File.Exists(path)) File.Delete(path); }
});

ReferenceSystem ObservedGridSystem()
{
    var a1 = new GridAxis(Guid.Parse("10000000-0000-0000-0000-000000000001"), "A1",
        GridAxisFamily.X, Length.Zero, Length.Parse("-22'-6 15/16\""),
        Length.Parse("143'-3 7/16\""), GridBubblePlacement.Both, GridAxisDisplayState.Visible);
    return new ReferenceSystem(Guid.Parse("20000000-0000-0000-0000-000000000001"),
        "Global", Length.Zero, Length.Zero, [a1]);
}

Test("grid offsets reproduce selected G01 and G03 running-coordinate examples", () =>
{
    var system = ObservedGridSystem();
    GridAxis Last() => system.Axes[^1];
    void Add(string spacing, int number, int count = 1)
    {
        system = GridOperations.AddOffsets(system, new GridOffsetRequest(Last().Id,
            Length.Parse(spacing), count, OffsetDirection.Positive, "A", number, ""));
    }
    Add("31'", 2);
    Add("15'-7 1/2\"", 3);
    Add("10'", 4);
    Add("15'-7 1/2\"", 5);
    Add("9'-7 1/4\"", 6);
    Add("25'-7 1/4\"", 7, 2);
    Equal(8, system.Axes.Length);
    Equal("31'-0\"", GridOperations.RunningCoordinate(system, system.Axes[1]).ToArchitecturalExact());
    Equal("107'-5 1/2\"", GridOperations.RunningCoordinate(system, system.Axes[6]).ToArchitecturalExact());
    Equal("133'-0 3/4\"", GridOperations.RunningCoordinate(system, system.Axes[7]).ToArchitecturalExact());
    Equal("25'-7 1/4\"", GridOperations.SpacingFromPrevious(system, system.Axes[7])!.Value.ToArchitecturalExact());
});
Test("negative grid offsets retain exact signed coordinates and explicit names", () =>
{
    var system = GridOperations.AddOffsets(ObservedGridSystem(), new GridOffsetRequest(
        ObservedGridSystem().Axes[0].Id, Length.Parse("7'-6\""), 2,
        OffsetDirection.Negative, "W", 1, ""));
    Equal("W1", system.Axes[1].Name); Equal("W2", system.Axes[2].Name);
    Equal(-90m, system.Axes[1].Coordinate.Inches);
    Equal(-180m, system.Axes[2].Coordinate.Inches);
});
Test("grid offset rejects duplicate names without changing workspace history", () =>
{
    var workspace = ProjectWorkspace.New("Grid test");
    var system = ObservedGridSystem();
    workspace.AddReferenceSystem(system);
    var before = ProjectStorage.Serialize(workspace.Project);
    Throws<ArgumentException>(() => workspace.AddOffsetAxes(system.Id, new GridOffsetRequest(
        system.Axes[0].Id, Length.Parse("10'"), 1, OffsetDirection.Positive, "A", 1, "")));
    Equal(before, ProjectStorage.Serialize(workspace.Project));
    Equal(true, workspace.CanUndo); // Adding the reference system remains the only history item.
});
Test("grid bubble and display states survive project persistence", () =>
{
    var system = ObservedGridSystem();
    var a1 = system.Axes[0] with { Bubbles = GridBubblePlacement.None, State = GridAxisDisplayState.Invisible };
    var snapshot = project with { ReferenceSystems = [system with { Axes = [a1] }] };
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(snapshot));
    var grid = reopened.ReferenceSystems.Single().Axes.Single();
    Equal(GridBubblePlacement.None, grid.Bubbles);
    Equal(GridAxisDisplayState.Invisible, grid.State);
    Equal(Length.Parse("-22'-6 15/16\""), grid.Start);
    Equal(Length.Parse("143'-3 7/16\""), grid.End);
});
Test("legacy schema-one project without reference systems opens as an empty grid collection", () =>
{
    var legacy = "{\"SchemaVersion\":1,\"ProjectName\":\"Legacy\",\"Joists\":[]}";
    var reopened = ProjectStorage.Deserialize(legacy);
    Equal(0, reopened.ReferenceSystems.Length);
    Equal(0, reopened.GridDimensions.Length);
    Equal(0, reopened.Supports.Length);
    Equal(96, reopened.Settings.DrawingScaleDenominator);
    Equal(ProjectSettings.DefaultLayers.Length, reopened.Settings.Layers.Length);
    Equal("#D000A0", reopened.Settings.Layer("joists").ScreenColorHex);
});
Test("project CAD settings draft preserves exact values and proposed layer defaults", () =>
{
    var draft = ProjectSettingsDraft.From(ProjectSettings.ProposedDefaults);
    draft.WorkspaceBackgroundHex = "#102030";
    draft.DrawingScaleDenominator = "48";
    draft.MinorGrid = "6\"";
    draft.MajorGrid = "2'";
    draft.DimensionPrecisionDenominator = "32";
    draft.ObjectSnapEnabled = false;
    draft.Layers.Single(layer => layer.Name == "JOISTS").ScreenColorHex = "#C04090";
    var settings = draft.ToSettings();
    Equal("1/4\" = 1'-0\"", settings.DrawingScaleLabel);
    Equal(Length.Parse("6\""), settings.MinorGrid);
    Equal(Length.Parse("2'"), settings.MajorGrid);
    Equal(32, settings.DimensionPrecisionDenominator);
    Equal(false, settings.ObjectSnapEnabled);
    Equal("#D000A0", settings.Layer("JOISTS").ScreenColorHex);
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(project with { Settings = settings }));
    Equal(settings.DrawingScaleDenominator, reopened.Settings.DrawingScaleDenominator);
    Equal(settings.WorkspaceBackgroundHex, reopened.Settings.WorkspaceBackgroundHex);
    Equal(true, settings.Layers.SequenceEqual(reopened.Settings.Layers));
});
Test("project CAD settings reject invalid precision grid colors and missing required layers", () =>
{
    var defaults = ProjectSettings.ProposedDefaults;
    Throws<ArgumentException>(() => (defaults with { DimensionPrecisionDenominator = 3 }).Validate());
    Throws<ArgumentException>(() => (defaults with { MajorGrid = Length.Parse("6\"") }).Validate());
    Throws<FormatException>(() => (defaults with { WorkspaceBackgroundHex = "black" }).Validate());
    Throws<ArgumentException>(() => (defaults with
        { Layers = defaults.Layers.Where(layer => layer.Name != "JOISTS").ToImmutableArray() }).Validate());
});
Test("project CAD settings edit participates in undo redo", () =>
{
    var workspace = ProjectWorkspace.New("Settings undo");
    var changed = workspace.Settings with { DrawingScaleDenominator = 48, SnapEnabled = false };
    workspace.ReplaceSettings(changed);
    Equal(48, workspace.Settings.DrawingScaleDenominator);
    workspace.Undo(); Equal(96, workspace.Settings.DrawingScaleDenominator);
    workspace.Redo(); Equal(false, workspace.Settings.SnapEnabled);
});
Test("project settings template saves reloads and creates a clean project", () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "joist-template-specs-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var path = Path.Combine(directory, "company.joist-template.json");
    try
    {
        var settings = ProjectSettings.ProposedDefaults with
            { DrawingScaleDenominator = 48, WorkspaceBackgroundHex = "#101820" };
        var template = new ProjectTemplate(ProjectTemplate.CurrentSchemaVersion, "Company 1/4 inch", settings);
        ProjectTemplateStorage.Save(path, template);
        var reopened = ProjectTemplateStorage.Load(path);
        Equal("Company 1/4 inch", reopened.TemplateName);
        Equal(48, reopened.Settings.DrawingScaleDenominator);
        Equal(true, settings.Layers.SequenceEqual(reopened.Settings.Layers));
        var workspace = ProjectWorkspace.New("New job", reopened.Settings);
        Equal(0, workspace.Project.Joists.Length);
        Equal("#101820", workspace.Settings.WorkspaceBackgroundHex);
        Throws<NotSupportedException>(() => ProjectTemplateStorage.Save(path,
            template with { SchemaVersion = 99 }));
        Equal(48, ProjectTemplateStorage.Load(path).Settings.DrawingScaleDenominator);
    }
    finally { Directory.Delete(directory, recursive: true); }
});
Test("reference-system and grid identities and names are validated", () =>
{
    var system = ObservedGridSystem();
    Throws<ArgumentException>(() => (project with { ReferenceSystems = [system, system] }).Validate());
    var duplicateName = system.Axes[0] with { Id = Guid.NewGuid(), Name = "a1", Coordinate = Length.Parse("10'") };
    Throws<ArgumentException>(() => (project with
        { ReferenceSystems = [system with { Axes = system.Axes.Add(duplicateName) }] }).Validate());
    var badExtent = system.Axes[0] with { End = system.Axes[0].Start };
    Throws<ArgumentException>(() => (project with
        { ReferenceSystems = [system with { Axes = [badExtent] }] }).Validate());
});
Test("grid workspace edits participate in shared undo redo and saved state", () =>
{
    var workspace = ProjectWorkspace.New("Grid undo");
    var system = ObservedGridSystem();
    workspace.AddReferenceSystem(system);
    var added = workspace.AddOffsetAxes(system.Id, new GridOffsetRequest(system.Axes[0].Id,
        Length.Parse("31'"), 1, OffsetDirection.Positive, "A", 2, "")).Single();
    Equal(2, workspace.ReferenceSystems.Single().Axes.Length);
    workspace.ReplaceAxis(system.Id, added with { Bubbles = GridBubblePlacement.End });
    Equal(GridBubblePlacement.End, workspace.ReferenceSystems.Single().Axes[1].Bubbles);
    workspace.Undo(); Equal(GridBubblePlacement.Both, workspace.ReferenceSystems.Single().Axes[1].Bubbles);
    workspace.Undo(); Equal(1, workspace.ReferenceSystems.Single().Axes.Length);
    workspace.Redo(); Equal(2, workspace.ReferenceSystems.Single().Axes.Length);
});
Test("grid drafts preserve exact values and distinguish axis families", () =>
{
    var original = ObservedGridSystem();
    var systemDraft = ReferenceSystemDraft.From(original);
    var axisDraft = GridAxisDraft.From(original.Axes[0]);
    axisDraft.Family = GridAxisFamily.Y;
    var roundTripAxis = axisDraft.ToAxis(original.Axes[0].Id);
    var roundTrip = systemDraft.ToReferenceSystem(original.Id, [roundTripAxis]);
    Equal(GridAxisFamily.Y, roundTrip.Axes[0].Family);
    Equal(original.OriginX, roundTrip.OriginX);
    Equal(original.Axes[0].Coordinate, roundTrip.Axes[0].Coordinate);
    Equal(original.Axes[0].Start, roundTrip.Axes[0].Start);
    Equal(original.Axes[0].End, roundTrip.Axes[0].End);
});
Test("grid offset input rejects zero spacing excessive count and invalid numbering order", () =>
{
    var axis = ObservedGridSystem().Axes[0];
    Throws<ArgumentException>(() => GridOperations.AddOffsets(ObservedGridSystem(),
        new GridOffsetRequest(axis.Id, Length.Zero, 1, OffsetDirection.Positive, "A", 2, "")));
    Throws<ArgumentOutOfRangeException>(() => GridOperations.AddOffsets(ObservedGridSystem(),
        new GridOffsetRequest(axis.Id, Length.Parse("1'"), 1001, OffsetDirection.Positive, "A", 2, "")));
    Throws<ArgumentException>(() => GridOperations.AddOffsets(ObservedGridSystem(),
        new GridOffsetRequest(axis.Id, Length.Parse("1'"), 1, OffsetDirection.Positive, "", 2, "", NumberIncrement:0)));
});
Test("video offset workflow supports descending and numeric names independently of physical direction", () =>
{
    var system = ObservedGridSystem();
    var request = new GridOffsetRequest(system.Axes[0].Id,Length.Parse("31'"),3,
        OffsetDirection.Negative,"",4,"",NumberIncrement:-1);
    var result = GridOperations.AddOffsets(system,request);
    Equal("4",result.Axes[1].Name); Equal("3",result.Axes[2].Name); Equal("2",result.Axes[3].Name);
    Equal(Length.Parse("-31'"),result.Axes[1].Coordinate);
    Equal(Length.Parse("-93'"),result.Axes[3].Coordinate);
    var positive = GridOperations.AddOffsets(system,request with { Direction = OffsetDirection.Positive });
    Equal("2",positive.Axes[3].Name); Equal(Length.Parse("93'"),positive.Axes[3].Coordinate);
});
Test("offset overflow and negative numbers fail without changing data or history", () =>
{
    var system = ObservedGridSystem();
    var workspace = ProjectWorkspace.FromSample(project with { ReferenceSystems = [system] });
    var before = ProjectStorage.Serialize(workspace.Project);
    var request = new GridOffsetRequest(system.Axes[0].Id,Length.Parse("1'"),3,
        OffsetDirection.Positive,"A",1,"",NumberIncrement:-1);
    Throws<ArgumentException>(()=>workspace.AddOffsetAxes(system.Id,request));
    Throws<OverflowException>(()=>workspace.AddOffsetAxes(system.Id,
        request with { FirstNumber = int.MaxValue,NumberIncrement = 1 }));
    Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo);
});
Test("offset dialog request parses auto mark prefix suffix and descending order", () =>
{
    var draft = new GridOffsetDraft { AutoMark = "A12", AdditionalPrefix = "ROOF-", Suffix = "a", Count = "2", NumberIncrement = -1 };
    var system = ObservedGridSystem();
    var result = GridOperations.AddOffsets(system,draft.ToRequest(system.Axes[0].Id));
    Equal("ROOF-A12a",result.Axes[1].Name); Equal("ROOF-A11a",result.Axes[2].Name);
    draft.AutoMark = "axis";
    Throws<ArgumentException>(() => GridOperations.AddOffsets(system,draft.ToRequest(system.Axes[0].Id)));
});
Test("new drawing starts with independent perpendicular axes and persists video colors", () =>
{
    var workspace = ProjectWorkspace.NewDrawing("Drawing",ProjectSettings.VideoWorkspaceDefaults);
    Equal(false,workspace.IsDirty); Equal(false,workspace.CanUndo); Equal(0,workspace.Bom.Length);
    var system = workspace.ReferenceSystems.Single();
    Equal(2,system.Axes.Length); Equal(GridAxisFamily.X,system.Axes[0].Family); Equal(GridAxisFamily.Y,system.Axes[1].Family);
    Equal(Length.Zero,system.Axes[0].Coordinate); Equal(Length.Zero,system.Axes[1].Coordinate);
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project));
    Equal("#000000",reopened.Settings.WorkspaceBackgroundHex);
    Equal("#FFFFFF",reopened.Settings.Layer("DIMENSIONS").ScreenColorHex);
    Equal("#D000A0",reopened.Settings.Layer("JOISTS").ScreenColorHex);
    Equal(0,ProjectWorkspace.New("Empty data project").ReferenceSystems.Length);
});
Test("general information dates and project header survive edit undo redo and JSON round trip", () =>
{
    var workspace = ProjectWorkspace.FromSample(project);
    var draft = ProjectInformationDraft.From(project);
    draft.ProjectName = "Review project"; draft.ProjectNumber = "P-123"; draft.Customer = "Example customer";
    draft.Location = "Charlotte"; draft.Architect = "Architect"; draft.Engineer = "Engineer";
    draft.Checker = "Checker"; draft.Detailer = "Detailer"; draft.DetailingOffice = "Office";
    draft.FabricationPlant = "Plant"; draft.Grade = "Recorded grade"; draft.Paint = "Recorded finish";
    draft.StartingDate = new DateTime(2026,9,23); draft.CheckingDate = new DateTime(2026,9,25);
    draft.SentForUseDate = new DateTime(2026,9,30); draft.SentForApprovalDate = new DateTime(2026,9,26);
    draft.LoadBasis = ProjectLoadBasis.ASD;
    workspace.ReplaceInformation(draft.ProjectName,draft.ToInformation());
    Equal(91,workspace.Bom.Sum(row=>row.Quantity));
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project));
    Equal("Review project",reopened.ProjectName); Equal(draft.ToInformation(),reopened.Information);
    Equal(new DateTime(2026,9,23),ProjectInformationDraft.From(reopened).StartingDate);
    workspace.Undo(); Equal(project.ProjectName,workspace.Project.ProjectName); Equal(new ProjectInformation(),workspace.Project.Information);
    workspace.Redo(); Equal("P-123",workspace.Project.Information.ProjectNumber);
    var before = ProjectStorage.Serialize(workspace.Project);
    Throws<ArgumentException>(()=>workspace.ReplaceInformation("",draft.ToInformation()));
    Equal(before,ProjectStorage.Serialize(workspace.Project));
});
Test("grid dimensions measure exact distance and survive persistence", () =>
{
    var system = ObservedGridSystem();
    system = GridOperations.AddOffsets(system, new GridOffsetRequest(system.Axes[0].Id,
        Length.Parse("31'"), 1, OffsetDirection.Positive, "A", 2, ""));
    var dimension = new GridDimension(Guid.Parse("30000000-0000-0000-0000-000000000001"),
        system.Id, system.Axes[0].Id, system.Axes[1].Id,
        Length.Parse("-10'"), Length.Parse("2'-3 1/4\""));
    var snapshot = project with { ReferenceSystems = [system], GridDimensions = [dimension] };
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(snapshot));
    Equal("31'-0\"", GridDimensionOperations.Measure(
        reopened.ReferenceSystems.Single(), reopened.GridDimensions.Single()).ToArchitecturalExact());
    Equal(Length.Parse("-10'"), reopened.GridDimensions.Single().LineCoordinate);
    Equal(Length.Parse("2'-3 1/4\""), reopened.GridDimensions.Single().LabelOffset);
});
Test("grid dimensions reject missing crossed and duplicate references", () =>
{
    var system = ObservedGridSystem();
    var x2 = system.Axes[0] with { Id = Guid.NewGuid(), Name = "A2", Coordinate = Length.Parse("20'") };
    var y1 = system.Axes[0] with { Id = Guid.NewGuid(), Name = "1", Family = GridAxisFamily.Y };
    system = system with { Axes = [system.Axes[0], x2, y1] };
    GridDimension Dimension(Guid first, Guid second, Guid? id = null) => new(
        id ?? Guid.NewGuid(), system.Id, first, second, Length.Zero, Length.Zero);
    Throws<ArgumentException>(() => (project with
        { ReferenceSystems = [system], GridDimensions = [Dimension(system.Axes[0].Id, y1.Id)] }).Validate());
    Throws<ArgumentException>(() => (project with
        { ReferenceSystems = [system], GridDimensions = [Dimension(Guid.NewGuid(), x2.Id)] }).Validate());
    var sharedId = Guid.NewGuid();
    Throws<ArgumentException>(() => (project with { ReferenceSystems = [system], GridDimensions =
        [Dimension(system.Axes[0].Id, x2.Id, sharedId), Dimension(system.Axes[0].Id, x2.Id, sharedId)] }).Validate());
});
Test("dimension edits and axis movement share undo redo history", () =>
{
    var workspace = ProjectWorkspace.New("Dimension undo");
    var system = ObservedGridSystem();
    system = GridOperations.AddOffsets(system, new GridOffsetRequest(system.Axes[0].Id,
        Length.Parse("31'"), 1, OffsetDirection.Positive, "A", 2, ""));
    workspace.AddReferenceSystem(system);
    var dimension = new GridDimension(Guid.NewGuid(), system.Id, system.Axes[0].Id,
        system.Axes[1].Id, Length.Parse("-10'"), Length.Zero);
    workspace.AddGridDimension(dimension);
    workspace.ReplaceGridDimension(dimension with { LabelOffset = Length.Parse("2'") });
    Equal(Length.Parse("2'"), workspace.GridDimensions.Single().LabelOffset);
    var moved = system.Axes[1] with { Coordinate = Length.Parse("32'") };
    workspace.ReplaceAxis(system.Id, moved);
    Equal("32'-0\"", GridDimensionOperations.Measure(workspace.ReferenceSystems.Single(),
        workspace.GridDimensions.Single()).ToArchitecturalExact());
    workspace.Undo();
    Equal("31'-0\"", GridDimensionOperations.Measure(workspace.ReferenceSystems.Single(),
        workspace.GridDimensions.Single()).ToArchitecturalExact());
    workspace.Undo();
    Equal(Length.Zero, workspace.GridDimensions.Single().LabelOffset);
    workspace.Redo();
    Equal(Length.Parse("2'"), workspace.GridDimensions.Single().LabelOffset);
});
Test("deleting an axis removes attached dimensions in one undoable edit", () =>
{
    var workspace = ProjectWorkspace.New("Dimension cascade");
    var system = ObservedGridSystem();
    system = GridOperations.AddOffsets(system, new GridOffsetRequest(system.Axes[0].Id,
        Length.Parse("31'"), 1, OffsetDirection.Positive, "A", 2, ""));
    workspace.AddReferenceSystem(system);
    workspace.AddGridDimension(new GridDimension(Guid.NewGuid(), system.Id,
        system.Axes[0].Id, system.Axes[1].Id, Length.Zero, Length.Zero));
    workspace.RemoveAxis(system.Id, system.Axes[1].Id);
    Equal(1, workspace.ReferenceSystems.Single().Axes.Length);
    Equal(0, workspace.GridDimensions.Length);
    workspace.Undo();
    Equal(2, workspace.ReferenceSystems.Single().Axes.Length);
    Equal(1, workspace.GridDimensions.Length);
});
Test("deleting a reference system removes its dimensions and undo restores both", () =>
{
    var workspace = ProjectWorkspace.New("System cascade");
    var system = ObservedGridSystem();
    system = GridOperations.AddOffsets(system, new GridOffsetRequest(system.Axes[0].Id,
        Length.Parse("31'"), 1, OffsetDirection.Positive, "A", 2, ""));
    workspace.AddReferenceSystem(system);
    workspace.AddGridDimension(new GridDimension(Guid.NewGuid(), system.Id,
        system.Axes[0].Id, system.Axes[1].Id, Length.Zero, Length.Zero));
    workspace.RemoveReferenceSystem(system.Id);
    Equal(0, workspace.ReferenceSystems.Length);
    Equal(0, workspace.GridDimensions.Length);
    workspace.Undo();
    Equal(1, workspace.ReferenceSystems.Length);
    Equal(1, workspace.GridDimensions.Length);
});
Test("bundled CAD interaction demo is valid and has exact reviewed fixture distances", () =>
{
    var demo = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory, "cad-interaction-demo.joist.json"));
    var system = demo.ReferenceSystems.Single();
    Equal(6, system.Axes.Length);
    Equal(3, demo.GridDimensions.Length);
    Equal(5, demo.Supports.Length);
    Equal(2, demo.Joists.Length);
    Equal(2, demo.Joists.Count(j => j.Placement is not null));
    Equal("31'-0\"", GridDimensionOperations.Measure(system, demo.GridDimensions[0]).ToArchitecturalExact());
    Equal("15'-7 1/2\"", GridDimensionOperations.Measure(system, demo.GridDimensions[1]).ToArchitecturalExact());
    Equal("20'-0\"", GridDimensionOperations.Measure(system, demo.GridDimensions[2]).ToArchitecturalExact());
    Equal(1, system.Axes.Count(a => a.State == GridAxisDisplayState.Hidden));
    Equal(1, system.Axes.Count(a => a.State == GridAxisDisplayState.Invisible));
    Equal("20'-0\"", demo.Joists[0].Definition.ReferenceLength.ToArchitecturalExact());
});

(SupportElement Near, SupportElement Far) SupportFixture(string planId = "low_roof")
{
    var near = new SupportElement(Guid.Parse("41000000-0000-0000-0000-000000000001"),
        planId, "B1", SupportKind.Beam,
        new PlanPoint(Length.Zero, Length.Zero), new PlanPoint(Length.Parse("50'"), Length.Zero),
        "1", "W18x35", null, 0m);
    var far = new SupportElement(Guid.Parse("41000000-0000-0000-0000-000000000002"),
        planId, "B2", SupportKind.Beam,
        new PlanPoint(Length.Zero, Length.Parse("20'")), new PlanPoint(Length.Parse("50'"), Length.Parse("20'")),
        "1", "W18x35", null, 0m);
    return (near, far);
}

Test("support attachment interpolation and axis-aligned reference length are exact", () =>
{
    var supports = SupportFixture();
    var items = ImmutableArray.Create(supports.Near, supports.Far);
    var placement = new JoistPlacement(new SupportAttachment(supports.Near.Id, .25m),
        new SupportAttachment(supports.Far.Id, .25m));
    var start = PlacementOperations.AttachmentPoint(supports.Near, placement.Start);
    Equal(Length.Parse("12'-6\""), start.X);
    Equal(Length.Zero, start.Y);
    Equal(Length.Parse("20'"), PlacementOperations.DeriveReferenceLength(placement, items, "low_roof"));
});
Test("workspace placement and support movement update reference length BOM and undo", () =>
{
    var supports = SupportFixture();
    var workspace = ProjectWorkspace.New("Placement propagation");
    workspace.AddSupport(supports.Near); workspace.AddSupport(supports.Far);
    var original = project.Joists[0] with { Id = Guid.NewGuid(), PieceMark = "P1" };
    workspace.Add(original);
    var placement = new JoistPlacement(new SupportAttachment(supports.Near.Id, .5m),
        new SupportAttachment(supports.Far.Id, .5m));
    workspace.PlaceJoist(original.Id, placement);
    Equal(Length.Parse("20'"), workspace.Project.Joists.Single().Definition.ReferenceLength);
    Equal(Length.Parse("20'"), workspace.Bom.Single().Definition.ReferenceLength);
    var moved = supports.Far with
    {
        Start = supports.Far.Start with { Y = Length.Parse("25'") },
        End = supports.Far.End with { Y = Length.Parse("25'") }
    };
    workspace.ReplaceSupport(moved);
    Equal(Length.Parse("25'"), workspace.Project.Joists.Single().Definition.ReferenceLength);
    workspace.Undo();
    Equal(Length.Parse("20'"), workspace.Project.Joists.Single().Definition.ReferenceLength);
    workspace.Undo();
    Equal<JoistPlacement?>(null, workspace.Project.Joists.Single().Placement);
});
Test("skew placement derives plan length while attached supports cannot be deleted", () =>
{
    var supports = SupportFixture();
    var workspace = ProjectWorkspace.New("Placement guards");
    workspace.AddSupport(supports.Near); workspace.AddSupport(supports.Far);
    var original = project.Joists[0] with { Id = Guid.NewGuid(), PieceMark = "P1" };
    workspace.Add(original);
    workspace.PlaceJoist(original.Id,
        new JoistPlacement(new SupportAttachment(supports.Near.Id, .25m),
            new SupportAttachment(supports.Far.Id, .5m)));
    Equal(true,workspace.Project.Joists.Single().Definition.EndSkew is not null);
    Equal(true,workspace.Project.Joists.Single().Definition.ReferenceLength.Inches > 240);
    workspace.Undo(); Equal<JoistPlacement?>(null,workspace.Project.Joists.Single().Placement);
    workspace.PlaceJoist(original.Id, new JoistPlacement(new SupportAttachment(supports.Near.Id, .5m),
        new SupportAttachment(supports.Far.Id, .5m)));
    var before = ProjectStorage.Serialize(workspace.Project);
    Throws<InvalidOperationException>(() => workspace.RemoveSupport(supports.Near.Id));
    Equal(before, ProjectStorage.Serialize(workspace.Project));
});
Test("support and placement drafts persist optional geometry fields", () =>
{
    var wallDraft = new SupportDraft
    {
        PlanId = "roof", Name = "W1", Kind = SupportKind.ConcreteWall,
        StartX = "0\"", StartY = "0\"", EndX = "30'", EndY = "0\"",
        DivisionId = "2", Thickness = "8\"", RotationDegrees = "0"
    };
    var wall = wallDraft.ToSupport(Guid.NewGuid());
    Equal(Length.Parse("8\""), wall.Thickness!.Value);
    Equal("2", SupportDraft.From(wall).DivisionId);
    var supports = SupportFixture("roof");
    var draft = PlacementDraft.From(null, [supports.Near, supports.Far]);
    var placement = draft.ToPlacement();
    Equal(.5m, placement.Start.Position); Equal(.5m, placement.End.Position);
    var placed = project.Joists[0] with
    {
        Id = Guid.NewGuid(), PlanId = "roof", PieceMark = "P1",
        Definition = project.Joists[0].Definition with { ReferenceLength = Length.Parse("20'") },
        Placement = placement
    };
    var snapshot = project with { Joists = [placed], Supports = [supports.Near, supports.Far] };
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(snapshot));
    Equal(.5m, reopened.Joists.Single().Placement!.Start.Position);
    Equal("W18x35", reopened.Supports[0].Section);
});

Test("Excel BOM is a valid Open XML package with reconciled numeric quantities", () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "joist-detailer-specs-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var path = Path.Combine(directory, "Charlotte-BOM.xlsx");
    try
    {
        ExcelBomExporter.Save(path, project);
        using var archive = ZipFile.OpenRead(path);
        var required = new[] { "[Content_Types].xml", "_rels/.rels", "xl/workbook.xml",
            "xl/styles.xml", "xl/worksheets/sheet1.xml", "xl/worksheets/sheet2.xml",
            "xl/worksheets/sheet3.xml" };
        foreach (var name in required) Equal(true, archive.Entries.Any(e => e.FullName == name));
        using var stream = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var document = XDocument.Load(stream);
        XNamespace sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var dataRows = document.Descendants(sheet + "row")
            .Where(row => int.Parse(row.Attribute("r")!.Value, CultureInfo.InvariantCulture) >= 4).ToArray();
        Equal(18, dataRows.Length);
        var quantities = dataRows.Select(row => row.Elements(sheet + "c")
            .Single(cell => cell.Attribute("r")!.Value.StartsWith('B'))
            .Element(sheet + "v")!.Value).Select(value => int.Parse(value, CultureInfo.InvariantCulture));
        Equal(91, quantities.Sum());
        Equal(true, document.Descendants(sheet + "t").Any(text => text.Value == "J1"));
        Equal(true, document.Descendants(sheet + "mergeCell").Any(cell => cell.Attribute("ref")?.Value == "A1:J1"));
    }
    finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
});
Test("Excel export includes current and historical project note definitions", () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "joist-note-export-specs-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var path = Path.Combine(directory, "Notes.xlsx");
    try
    {
        var old = new NoteDefinition(Guid.NewGuid(), "N1", "Original note text",
            ProjectNoteType.JoistOnly, "r1", false);
        var current = new NoteDefinition(Guid.NewGuid(), "N1", "Revised note text",
            ProjectNoteType.JoistOnly, "r2", true);
        ExcelBomExporter.Save(path, project with { NoteLibrary = [old, current] });
        using var archive = ZipFile.OpenRead(path);
        using var stream = archive.GetEntry("xl/worksheets/sheet2.xml")!.Open();
        var document = XDocument.Load(stream);
        XNamespace sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var values = document.Descendants(sheet + "t").Select(value => value.Value).ToArray();
        Equal(true, values.Contains("Original note text"));
        Equal(true, values.Contains("Revised note text"));
        Equal(true, values.Contains("Historical"));
        Equal(true, values.Contains("Current"));
    }
    finally { Directory.Delete(directory, recursive: true); }
});
Test("Excel export includes current and historical end-detail definitions", () =>
{
    var directory = Path.Combine(Path.GetTempPath(), "joist-end-export-specs-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var path = Path.Combine(directory, "EndDetails.xlsx");
    try
    {
        var old = new EndDetailTemplate(Guid.NewGuid(), "B1", "Original beam condition", "r1", false,
            new EndDetail(Length.Parse("3\""), "BEAM", Length.Parse("1\"")));
        var current = old with
        {
            Id = Guid.NewGuid(), Description = "Revised beam condition", Revision = "r2", IsCurrent = true,
            Detail = old.Detail with { TopExtension = Length.Parse("4\"") }
        };
        ExcelBomExporter.Save(path, project with { EndDetailLibrary = [old, current] });
        using var archive = ZipFile.OpenRead(path);
        using var stream = archive.GetEntry("xl/worksheets/sheet3.xml")!.Open();
        var document = XDocument.Load(stream);
        XNamespace sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var values = document.Descendants(sheet + "t").Select(value => value.Value).ToArray();
        Equal(true, values.Contains("Original beam condition"));
        Equal(true, values.Contains("Revised beam condition"));
        Equal(true, values.Contains("Historical"));
        Equal(true, values.Contains("Current"));
        Equal(true, values.Contains("4\""));
    }
    finally { Directory.Delete(directory, recursive: true); }
});

ProjectSnapshot Sample2GridStudy()
{
    // Reviewed dimension chain: S2V04-sample2@0:42. Extents/jogs are study presentation choices.
    var axis = new GridAxis(Guid.NewGuid(),"1",GridAxisFamily.X,Length.Zero,Length.Zero,
        Length.Parse("70'"),GridBubblePlacement.End,GridAxisDisplayState.Visible);
    var system = new ReferenceSystem(Guid.NewGuid(),"Global",Length.Zero,Length.Zero,[axis]);
    foreach (var (name,distance) in new[] { ("1.9","9'-4\""),("2","8\""),("2.9","16'"),
        ("3","2'-1\""),("3.6","12'-8\""),("3.9","9'-11\""),("4","2\""),("5","15'-6\"") })
    {
        var draft = new GridOffsetDraft { AutoMark = name,Spacing = distance };
        system = GridOperations.AddOffsets(system,draft.ToRequest(system.Axes[^1].Id));
    }
    var dimensions = system.Axes.Zip(system.Axes.Skip(1),(a,b) => new GridDimension(Guid.NewGuid(),system.Id,
        a.Id,b.Id,Length.Parse("65'"),Length.Zero)).ToImmutableArray();
    system = system with { Axes = system.Axes.Add(new GridAxis(Guid.NewGuid(),"G",GridAxisFamily.Y,
        Length.Zero,Length.Parse("-5'"),Length.Parse("72'"),GridBubblePlacement.Start,GridAxisDisplayState.Visible)) };
    return new ProjectSnapshot(ProjectSnapshot.CurrentSchemaVersion,"Sample 2 — observed grid chain study",[])
        { ReferenceSystems = [system],GridDimensions = dimensions,Settings = ProjectSettings.VideoWorkspaceDefaults };
}

Test("Sample 2 grid chain preserves decimal labels and exact eight spacings", () =>
{
    var sample = Sample2GridStudy(); sample.Validate();
    var system = sample.ReferenceSystems.Single();
    Equal("1,1.9,2,2.9,3,3.6,3.9,4,5",string.Join(',',system.Axes.Where(a => a.Family == GridAxisFamily.X).Select(a => a.Name)));
    Equal(Length.Parse("66'-4\""),system.Axes[8].Coordinate);
    Equal(Length.Parse("10'"),system.Axes[2].Coordinate);
    Equal(Length.Parse("8\""),GridDimensionOperations.Measure(system,sample.GridDimensions[1]));
});
Test("alphabetic offsets ascend and descend independently of direction", () =>
{
    var system = ObservedGridSystem();
    var draft = new GridOffsetDraft { AutoMark = "F", Count = "3", NumberIncrement = -1,AdditionalPrefix = "ROOF-",Suffix = "a" };
    var next = GridOperations.AddOffsets(system,draft.ToRequest(system.Axes[0].Id));
    Equal("ROOF-Fa,ROOF-Ea,ROOF-Da",string.Join(',',next.Axes.Skip(1).Select(a => a.Name)));
    Equal(Length.Parse("30'"),next.Axes[^1].Coordinate);
    draft.AutoMark = "a"; draft.NumberIncrement = 1; draft.Direction = OffsetDirection.Negative;
    next = GridOperations.AddOffsets(system,draft.ToRequest(system.Axes[0].Id));
    Equal("ROOF-ca",next.Axes[^1].Name); Equal(Length.Parse("-30'"),next.Axes[^1].Coordinate);
});
Test("alphabetic offset range and duplicate rejection leave history intact", () =>
{
    var workspace = ProjectWorkspace.NewDrawing("Names",ProjectSettings.VideoWorkspaceDefaults);
    var system = workspace.ReferenceSystems.Single();
    var draft = new GridOffsetDraft { AutoMark = "Z", Count = "2" };
    Throws<ArgumentException>(() => workspace.AddOffsetAxes(system.Id,draft.ToRequest(system.Axes[0].Id)));
    draft.AutoMark = "A"; draft.NumberIncrement = -1;
    Throws<ArgumentException>(() => workspace.AddOffsetAxes(system.Id,draft.ToRequest(system.Axes[0].Id)));
    draft.AutoMark = "A1"; draft.Count = "1";
    Throws<ArgumentException>(() => workspace.AddOffsetAxes(system.Id,draft.ToRequest(system.Axes[0].Id)));
    Equal(false,workspace.CanUndo); Equal(false,workspace.IsDirty);
});
Test("bubble jogs on both families preserve axis positions dimensions and BOM", () =>
{
    var sample = Sample2GridStudy();
    var workspace = ProjectWorkspace.FromSample(sample);
    var system = workspace.ReferenceSystems.Single();
    foreach (var axis in new[] { system.Axes[2],system.Axes[^1] })
    {
        var center = new PlanPoint(Length.Parse("15'-1/4\""),Length.Parse("74'-3/8\""));
        var moved = GridPresentationOperations.MoveBubble(axis,false,center);
        Equal(axis.Coordinate,moved.Coordinate); Equal(axis.Start,moved.Start); Equal(axis.End,moved.End);
        Equal(center,GridPresentationOperations.BubbleCenter(moved,false));
        workspace.ReplaceAxis(system.Id,moved);
    }
    Equal(Length.Parse("8\""),GridDimensionOperations.Measure(workspace.ReferenceSystems[0],sample.GridDimensions[1]));
    Equal(0,workspace.Bom.Length);
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project));
    Equal(workspace.ReferenceSystems[0].Axes[2],reopened.ReferenceSystems[0].Axes[2]);
    Equal(workspace.ReferenceSystems[0].Axes[^1],reopened.ReferenceSystems[0].Axes[^1]);
    workspace.Undo(); workspace.Undo(); Equal(ProjectStorage.Serialize(sample),ProjectStorage.Serialize(workspace.Project));
    workspace.Redo(); Equal(false,workspace.ReferenceSystems[0].Axes[2].EndBubbleOffset == default);
});
Test("axis extent edit retains coordinate and rejects crossing the other end", () =>
{
    var axis = ObservedGridSystem().Axes[0];
    var shortened = GridPresentationOperations.MoveEnd(axis,true,Length.Parse("5'"));
    Equal(axis.Coordinate,shortened.Coordinate); Equal(Length.Parse("5'"),shortened.Start); Equal(axis.End,shortened.End);
    Throws<ArgumentException>(() => GridPresentationOperations.MoveEnd(axis,true,axis.End));
    Throws<ArgumentException>(() => GridPresentationOperations.MoveEnd(axis,false,axis.Start-Length.Parse("1\"")));
});
Test("old grid JSON defaults to zero bubble offsets and property edits retain new jogs", () =>
{
    var sample = Sample2GridStudy();
    var json = System.Text.Json.Nodes.JsonNode.Parse(ProjectStorage.Serialize(sample))!;
    foreach (var node in json["ReferenceSystems"]![0]!["Axes"]!.AsArray())
    { node!.AsObject().Remove("StartBubbleOffset"); node.AsObject().Remove("EndBubbleOffset"); }
    var old = ProjectStorage.Deserialize(json.ToJsonString());
    Equal(default(PlanPoint),old.ReferenceSystems[0].Axes[0].StartBubbleOffset);
    var axis = GridPresentationOperations.MoveBubble(old.ReferenceSystems[0].Axes[0],true,new PlanPoint(new Length(5),new Length(8)));
    Equal(axis,GridAxisDraft.From(axis).ToAxis(axis.Id));
});
Test("axes table commits all cells as one edit and uses reference origin", () =>
{
    var sample = Sample2GridStudy();
    var system = sample.ReferenceSystems[0] with { OriginX = Length.Parse("2'") };
    var workspace = ProjectWorkspace.FromSample(sample with { ReferenceSystems = [system] });
    var before = ProjectStorage.Serialize(workspace.Project);
    var draft = new AxisTableDraft(system);
    draft.Rows.Single(r => r.Name == "1.9").Running = "8'";
    draft.Rows.Single(r => r.Name == "2").Name = "2A";
    workspace.ReplaceReferenceSystem(draft.ToReferenceSystem());
    Equal(Length.Parse("10'"),workspace.ReferenceSystems[0].Axes[1].Coordinate);
    Equal(system.Axes[2].Coordinate,workspace.ReferenceSystems[0].Axes[2].Coordinate);
    Equal("2A",workspace.ReferenceSystems[0].Axes[2].Name);
    workspace.Undo(); Equal(before,ProjectStorage.Serialize(workspace.Project));
    workspace.Redo(); Equal("2A",workspace.ReferenceSystems[0].Axes[2].Name);
});
Test("invalid table edits reject the entire draft without creating history", () =>
{
    var workspace = ProjectWorkspace.NewDrawing("Table",ProjectSettings.VideoWorkspaceDefaults);
    var before = ProjectStorage.Serialize(workspace.Project);
    var draft = new AxisTableDraft(workspace.ReferenceSystems[0]);
    draft.Rows[0].Name = draft.Rows[1].Name; draft.Rows[1].Running = "12'";
    Throws<ArgumentException>(() => workspace.ReplaceReferenceSystem(draft.ToReferenceSystem()));
    Equal(before,ProjectStorage.Serialize(workspace.Project)); Equal(false,workspace.CanUndo);
    draft.Rows[0].Name = "New"; draft.Rows[1].Running = "invalid";
    Throws<FormatException>(() => draft.ToReferenceSystem());
    Equal(before,ProjectStorage.Serialize(workspace.Project));
});
Test("clicked columns receive unique plan marks and exact points with undo persistence", () =>
{
    var workspace = ProjectWorkspace.New("Columns");
    var point = new PlanPoint(Length.Parse("9'-4\""),Length.Parse("3'-2\""));
    foreach(var plan in new[]{"plan_1","plan_2"})
    {
        workspace.AddConstructionLine(new(Guid.NewGuid(),plan,"Horizontal",new(new(0),point.Y),new(new(200),point.Y)));
        foreach(var x in new[]{point.X,new Length(120)}) workspace.AddConstructionLine(new(Guid.NewGuid(),plan,"Vertical",new(x,new(0)),new(x,new(100))));
    }
    var c1 = workspace.AddColumnAtPoint("plan_1",point);
    Equal("C1",c1.Name); Equal(point,c1.Start); Equal(point,c1.End); Equal(null,c1.Section);
    var before = ProjectStorage.Serialize(workspace.Project);
    Throws<ArgumentException>(() => workspace.AddColumnAtPoint("plan_1",point));
    Equal(before,ProjectStorage.Serialize(workspace.Project));
    var c2 = workspace.AddColumnAtPoint("plan_1",point with { X = new Length(120) });
    Equal("C2",c2.Name); workspace.Undo(); Equal(before,ProjectStorage.Serialize(workspace.Project)); workspace.Redo();
    Equal(c2,ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project)).Supports[1]);
    Equal("C1",workspace.AddColumnAtPoint("plan_2",point).Name);
    workspace.Undo(); workspace.Undo(); workspace.Undo(); Equal(0,workspace.Supports.Length);
});

Test("dimension chain includes all intervening axes in either pick order", () =>
{
    var system = Sample2GridStudy().ReferenceSystems[0];
    var chain = GridDimensionOperations.CreateChain(system,system.Axes[8].Id,system.Axes[0].Id,Length.Parse("75'"));
    Equal(8,chain.Length);
    Equal(Length.Parse("66'-4\""),chain.Select(d => GridDimensionOperations.Measure(system,d)).Aggregate(Length.Zero,(sum,length) => sum+length));
    Equal(Length.Parse("8\""),GridDimensionOperations.Measure(system,chain[1]));
    Equal(true,chain.All(d => d.LineCoordinate == Length.Parse("75'")));
});
Test("dimension chain is one transaction and remains linked after axes move", () =>
{
    var sample = Sample2GridStudy() with { GridDimensions = [] };
    var workspace = ProjectWorkspace.FromSample(sample); var system = sample.ReferenceSystems[0];
    var chain = workspace.AddGridDimensionChain(system.Id,system.Axes[0].Id,system.Axes[8].Id,new Length(900));
    Equal(8,workspace.GridDimensions.Length);
    workspace.Undo(); Equal(0,workspace.GridDimensions.Length); workspace.Redo();
    workspace.ReplaceAxis(system.Id,system.Axes[2] with { Coordinate = Length.Parse("11'") });
    Equal(Length.Parse("1'-8\""),GridDimensionOperations.Measure(workspace.ReferenceSystems[0],chain[1]));
    var reopened = ProjectStorage.Deserialize(ProjectStorage.Serialize(workspace.Project));
    Equal(8,reopened.GridDimensions.Length); Equal(chain[1],reopened.GridDimensions[1]);
});
Test("invalid chain endpoints and coincident axes are rejected before mutation", () =>
{
    var workspace = ProjectWorkspace.NewDrawing("Chain",ProjectSettings.VideoWorkspaceDefaults);
    var system = workspace.ReferenceSystems[0]; var x = system.Axes[0]; var y = system.Axes[1];
    Throws<ArgumentException>(() => workspace.AddGridDimensionChain(system.Id,x.Id,y.Id,Length.Zero));
    Throws<ArgumentException>(() => workspace.AddGridDimensionChain(system.Id,x.Id,x.Id,Length.Zero));
    Throws<ArgumentException>(() => workspace.AddGridDimensionChain(system.Id,x.Id,Guid.NewGuid(),Length.Zero));
    Equal(false,workspace.CanUndo); Equal(0,workspace.GridDimensions.Length);
    var duplicate = x with { Id = Guid.NewGuid(),Name = "Other" };
    var extra = x with { Id = Guid.NewGuid(),Name = "Last",Coordinate = Length.Parse("10'") };
    var coincident = system with { Axes = system.Axes.Add(duplicate).Add(extra) };
    Throws<ArgumentException>(() => GridDimensionOperations.CreateChain(coincident,x.Id,extra.Id,Length.Zero));
});

BatchSpecs.Run(Test);
MarkingSpecs.Run(Test);
DwgSpecs.Run(Test);
CompletionSpecs.Run(Test);
DetailingSpecs.Run(Test);
DeliverablesSpecs.Run(Test);
AssemblySpecs.Run(Test);
GirderSpecs.Run(Test);
MarkupSpecs.Run(Test);
CanvasDetailSpecs.Run(Test);
ReferenceSpecs.Run(Test);
SlopeSkewSpecs.Run(Test);
ConnectionSpecs.Run(Test);
ReviewImprovementSpecs.Run(Test);
ReferencePropertySpecs.Run(Test);
GridLineStyleSpecs.Run(Test);
FixedDrawingStyleSpecs.Run(Test);
DesignationCaseSpecs.Run(Test);
SectionIllustrationSpecs.Run(Test);
InteractionParitySpecs.Run(Test);
AlignmentDraftingSpecs.Run(Test);
CombinedTransferSpecs.Run(Test);
DrawingPageSpecs.Run(Test);
TextBarSpecs.Run(Test);
BridgingDrawingSpecs.Run(Test);
SmartSectionSpecs.Run(Test);
ConditionAttachmentSpecs.Run(Test);
GirderSectionSpecs.Run(Test);
PhaseOneSpecs.Run(Test);
BeamWorkflowSpecs.Run(Test);
ConnectedWorkflowSpecs.Run(Test);
BridgingReferenceSpecs.Run(Test);
AutomaticMarkingSpecs.Run(Test);
BridgingOrientationSpecs.Run(Test);
ExtendedReferenceSpecs.Run(Test);
CustomerReplaySpecs.Run(Test);
BeamSymbolSpecs.Run(Test);
RecoveryVersionSpecs.Run(Test);
EngineeringReviewSpecs.Run(Test);
ItemOffsetSpecs.Run(Test);
CommandAndCopySpecs.Run(Test);
PdfLabelEmphasisSpecs.Run(Test);
WorkflowPerformanceSpecs.Run(Test);
DrawingSelectionSpecs.Run(Test);
SubstitutionSpecs.Run(Test);
ContinuousLineSpecs.Run(Test);
SelectionClipboardSpecs.Run(Test);
FileWorkflowSpecs.Run(Test);
ReferenceBomAndNotesSpecs.Run(Test);
ElementVisibilitySpecs.Run(Test);
LinkedDimensionSpecs.Run(Test);
DraftingExtensionsSpecs.Run(Test);
PersonalizedDimensionSpecs.Run(Test);
DraftShapeSpecs.Run(Test);
LeaderPathSpecs.Run(Test);
ManualDeckLabelSpecs.Run(Test);
DeckScheduleSpecs.Run(Test);
UserPreferenceWorkflowSpecs.Run(Test);
BridgingMaterialLibrarySpecs.Run(Test);
ArbitraryAssemblySpecs.Run(Test);
CurvedSupportSpecs.Run(Test);
CircularArcSpecs.Run(Test);
WallDetailSpecs.Run(Test);
TieJoistPreferencesSpecs.Run(Test);
BeamContinuationSpecs.Run(Test);
BeamSplitSpecs.Run(Test);
AxisLevelDisplaySpecs.Run(Test);
SupportElevationSpecs.Run(Test);
DrawnLengthSpecs.Run(Test);
DimensionCreationPreferencesSpecs.Run(Test);
DeckZoneSpecs.Run(Test);
DeckDraftingSpecs.Run(Test);
DeckZoneLifecycleSpecs.Run(Test);
DeckBundleOverrideSpecs.Run(Test);
DocumentHistorySpecs.Run(Test);
QuickEditingAndPersistenceSpecs.Run(Test);
ViewportInteractionSpecs.Run(Test);
MemberVisibilitySpecs.Run(Test);
DeckInteractionSpecs.Run(Test);
VideoDraftingSpecs.Run(Test);
VideoDetailingSpecs.Run(Test);
AngularOffsetSpecs.Run(Test);
Console.WriteLine($"\n{passed} passed; {failures.Count} failed.");
Console.WriteLine("Scope: units/model/settings/templates/recovery/grid/dimension/support-placement/note-library/BOM/Excel/native-DWG read-back/workspace consistency; published SJI 2020 K/KCS/LH/DLH uniform-load screening boundaries and synthetic workflow examples. Windows UI execution, AutoCAD acceptance and complete engineering design remain unverified.");
if (failures.Count == 0 && args is ["--write-sample", var samplePath])
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(samplePath))!);
    ProjectStorage.Save(samplePath, project);
    Console.WriteLine($"Wrote observed sample project to {samplePath}");
}
if (failures.Count == 0 && args is ["--export-bom", var workbookPath])
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(workbookPath))!);
    ExcelBomExporter.Save(workbookPath, project);
    Console.WriteLine($"Wrote observed sample BOM to {workbookPath}");
}
if (failures.Count == 0 && args is ["--write-sample2-grid", var gridPath])
{
    ProjectStorage.Save(gridPath,Sample2GridStudy());
    Console.WriteLine($"Wrote observed Sample 2 grid chain study to {gridPath}");
}
if (failures.Count == 0 && args is ["--write-marking-demo", var demoPath])
    ProjectStorage.Save(demoPath,MarkingSpecs.Demo());
if (failures.Count == 0 && args is ["--write-dwg-samples", var dwgFolder]) DwgSpecs.WriteSamples(dwgFolder);
if (failures.Count == 0 && args is ["--write-gridline-samples", var gridlineFolder]) GridLineStyleSpecs.WriteSamples(gridlineFolder);
if (failures.Count == 0 && args is ["--write-drafting-samples", var draftingFolder]) AlignmentDraftingSpecs.WriteSamples(draftingFolder);
if (failures.Count == 0 && args is ["--write-interaction-samples", var interactionFolder]) InteractionParitySpecs.WriteSamples(interactionFolder);
if (failures.Count == 0 && args is ["--write-completion-demo", var completionDirectory]) CompletionSpecs.WriteDemo(completionDirectory);
if (failures.Count == 0 && args is ["--write-v12-samples", var v12Directory]) { DwgSpecs.WriteSamples(v12Directory); CompletionSpecs.WriteDemo(v12Directory); }

if (failures.Count == 0 && args is ["--write-v13-samples", var v13Directory]) { DwgSpecs.WriteSamples(v13Directory); CompletionSpecs.WriteDemo(v13Directory); DetailingSpecs.WriteDemo(v13Directory); }

if (failures.Count == 0 && args is ["--write-v14-samples", var v14Directory]) { DwgSpecs.WriteSamples(v14Directory); CompletionSpecs.WriteDemo(v14Directory); DetailingSpecs.WriteDemo(v14Directory); DeliverablesSpecs.WriteDemo(v14Directory); }
if (failures.Count == 0 && args is ["--write-v15-samples", var v15Directory]) { DwgSpecs.WriteSamples(v15Directory); CompletionSpecs.WriteDemo(v15Directory); DetailingSpecs.WriteDemo(v15Directory); DeliverablesSpecs.WriteDemo(v15Directory); AssemblySpecs.WriteDemo(v15Directory); }

if (failures.Count == 0 && args is ["--write-v16-samples", var v16Directory]) { DwgSpecs.WriteSamples(v16Directory); CompletionSpecs.WriteDemo(v16Directory); DetailingSpecs.WriteDemo(v16Directory); DeliverablesSpecs.WriteDemo(v16Directory); AssemblySpecs.WriteDemo(v16Directory); GirderSpecs.WriteDemo(v16Directory); }
if (failures.Count == 0 && args is ["--write-v17-samples", var v17Directory]) { DwgSpecs.WriteSamples(v17Directory); CompletionSpecs.WriteDemo(v17Directory); DetailingSpecs.WriteDemo(v17Directory); DeliverablesSpecs.WriteDemo(v17Directory); AssemblySpecs.WriteDemo(v17Directory); GirderSpecs.WriteDemo(v17Directory); MarkupSpecs.WriteDemo(v17Directory); }
if (failures.Count == 0 && args is ["--write-v18-samples", var v18Directory]) { DwgSpecs.WriteSamples(v18Directory); CompletionSpecs.WriteDemo(v18Directory); DetailingSpecs.WriteDemo(v18Directory); DeliverablesSpecs.WriteDemo(v18Directory); AssemblySpecs.WriteDemo(v18Directory); GirderSpecs.WriteDemo(v18Directory); MarkupSpecs.WriteDemo(v18Directory); CanvasDetailSpecs.WriteDemo(v18Directory); }
if (failures.Count == 0 && args is ["--write-v19-samples", var v19Directory]) { DwgSpecs.WriteSamples(v19Directory); CompletionSpecs.WriteDemo(v19Directory); DetailingSpecs.WriteDemo(v19Directory); DeliverablesSpecs.WriteDemo(v19Directory); AssemblySpecs.WriteDemo(v19Directory); GirderSpecs.WriteDemo(v19Directory); MarkupSpecs.WriteDemo(v19Directory); CanvasDetailSpecs.WriteDemo(v19Directory); ReferenceSpecs.WriteDemo(v19Directory); }
if (failures.Count == 0 && args is ["--write-v20-samples", var v20Directory]) { DwgSpecs.WriteSamples(v20Directory); CompletionSpecs.WriteDemo(v20Directory); DetailingSpecs.WriteDemo(v20Directory); DeliverablesSpecs.WriteDemo(v20Directory); AssemblySpecs.WriteDemo(v20Directory); GirderSpecs.WriteDemo(v20Directory); MarkupSpecs.WriteDemo(v20Directory); CanvasDetailSpecs.WriteDemo(v20Directory); ReferenceSpecs.WriteDemo(v20Directory); SlopeSkewSpecs.WriteDemo(v20Directory); }
if (failures.Count == 0 && args is ["--write-v21-samples", var v21Directory]) { DwgSpecs.WriteSamples(v21Directory); CompletionSpecs.WriteDemo(v21Directory); DetailingSpecs.WriteDemo(v21Directory); DeliverablesSpecs.WriteDemo(v21Directory); AssemblySpecs.WriteDemo(v21Directory); GirderSpecs.WriteDemo(v21Directory); MarkupSpecs.WriteDemo(v21Directory); CanvasDetailSpecs.WriteDemo(v21Directory); ReferenceSpecs.WriteDemo(v21Directory); SlopeSkewSpecs.WriteDemo(v21Directory); ConnectionSpecs.WriteDemo(v21Directory); }
if (failures.Count == 0 && args is ["--write-v22-samples", var v22Directory]) { DwgSpecs.WriteSamples(v22Directory); CompletionSpecs.WriteDemo(v22Directory); DetailingSpecs.WriteDemo(v22Directory); DeliverablesSpecs.WriteDemo(v22Directory); AssemblySpecs.WriteDemo(v22Directory); GirderSpecs.WriteDemo(v22Directory); MarkupSpecs.WriteDemo(v22Directory); CanvasDetailSpecs.WriteDemo(v22Directory); ReferenceSpecs.WriteDemo(v22Directory); SlopeSkewSpecs.WriteDemo(v22Directory); ConnectionSpecs.WriteDemo(v22Directory); ReviewImprovementSpecs.WriteDemo(v22Directory); }
if (failures.Count == 0 && args is ["--write-transfer-samples", var transferFolder]) { CombinedTransferSpecs.WriteSamples(transferFolder); AlignmentDraftingSpecs.WriteSamples(Path.Combine(transferFolder,"baseline")); }
if (failures.Count == 0 && args is ["--write-page-samples", var pageFolder]) { DrawingPageSpecs.WriteSamples(pageFolder); CombinedTransferSpecs.WriteSamples(Path.Combine(pageFolder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(pageFolder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-text-samples", var textFolder]) TextBarSpecs.WriteSamples(textFolder);
if (failures.Count == 0 && args is ["--write-v29-samples", var v29Folder]) { TextBarSpecs.WriteSamples(Path.Combine(v29Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v29Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v29Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v29Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v30-samples", var v30Folder]) { BridgingDrawingSpecs.WriteSamples(Path.Combine(v30Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v30Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v30Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v30Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v30Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v31-samples", var v31Folder]) { SmartSectionSpecs.WriteSamples(Path.Combine(v31Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v31Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v31Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v31Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v31Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v31Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v32-samples", var v32Folder]) { ConditionAttachmentSpecs.WriteSamples(Path.Combine(v32Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v32Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v32Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v32Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v32Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v32Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v32Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v33-samples", var v33Folder]) { GirderSectionSpecs.WriteSamples(Path.Combine(v33Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v33Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v33Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v33Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v33Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v33Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v33Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v33Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v34-samples", var v34Folder]) { PhaseOneSpecs.WriteSamples(Path.Combine(v34Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v34Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v34Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v34Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v34Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v34Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v34Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v34Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v34Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v35-samples", var v35Folder]) { BeamWorkflowSpecs.WriteSamples(Path.Combine(v35Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v35Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v35Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v35Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v35Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v35Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v35Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v35Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v35Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v35Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v36-samples", var v36Folder]) { ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v36Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v36Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v36Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v36Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v36Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v36Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v36Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v36Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v36Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v36Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v36Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v37-samples", var v37Folder]) { BridgingReferenceSpecs.WriteSamples(Path.Combine(v37Folder,"bridging-reference")); ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v37Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v37Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v37Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v37Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v37Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v37Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v37Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v37Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v37Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v37Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v37Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v38-samples", var v38Folder]) { CustomerReplaySpecs.WriteSamples(Path.Combine(v38Folder,"customer-replay")); ExtendedReferenceSpecs.WriteDemo(Path.Combine(v38Folder,"extended-reference")); BridgingOrientationSpecs.WriteSamples(Path.Combine(v38Folder,"bridging-orientations")); BeamSymbolSpecs.WriteSamples(Path.Combine(v38Folder,"beam-symbols")); BridgingReferenceSpecs.WriteSamples(Path.Combine(v38Folder,"bridging-reference")); ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v38Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v38Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v38Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v38Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v38Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v38Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v38Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v38Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v38Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v38Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v38Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v39-samples", var v39Folder]) { CustomerReplaySpecs.WriteSamples(Path.Combine(v39Folder,"customer-replay")); ExtendedReferenceSpecs.WriteDemo(Path.Combine(v39Folder,"extended-reference")); BridgingOrientationSpecs.WriteSamples(Path.Combine(v39Folder,"bridging-orientations")); BeamSymbolSpecs.WriteSamples(Path.Combine(v39Folder,"beam-symbols")); BridgingReferenceSpecs.WriteSamples(Path.Combine(v39Folder,"bridging-reference")); ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v39Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v39Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v39Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v39Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v39Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v39Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v39Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v39Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v39Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v39Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v39Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v40-samples", var v40Folder]) { DeckInteractionSpecs.WriteSamples(Path.Combine(v40Folder,"deck-interactions")); DrawnLengthSpecs.WriteSamples(Path.Combine(v40Folder,"drawn-length")); V40StudySamples.WriteSamples(v40Folder); BeamContinuationSpecs.WriteSamples(Path.Combine(v40Folder,"beam-continuations")); BeamSplitSpecs.WriteSamples(Path.Combine(v40Folder,"split-beam")); SupportElevationSpecs.WriteSamples(Path.Combine(v40Folder,"support-elevations")); DimensionCreationPreferencesSpecs.WriteSamples(Path.Combine(v40Folder,"dimension-preferences")); DeckZoneSpecs.WriteSamples(Path.Combine(v40Folder,"deck-zones")); DeckDraftingSpecs.WriteSamples(Path.Combine(v40Folder,"deck-drafting")); CurvedSupportSpecs.WriteSamples(Path.Combine(v40Folder,"curved-supports")); CircularArcSpecs.WriteSamples(Path.Combine(v40Folder,"circular-arcs")); ArbitraryAssemblySpecs.WriteSamples(Path.Combine(v40Folder,"arbitrary-assembly")); BridgingMaterialLibrarySpecs.WriteSamples(Path.Combine(v40Folder,"bridging-materials")); DeckScheduleSpecs.WriteSamples(Path.Combine(v40Folder,"deck-schedules")); LeaderPathSpecs.WriteSamples(Path.Combine(v40Folder,"continuous-leader")); ManualDeckLabelSpecs.WriteSamples(Path.Combine(v40Folder,"manual-deck-labels")); DraftShapeSpecs.WriteSamples(Path.Combine(v40Folder,"draft-shapes")); DraftingExtensionsSpecs.WriteSamples(Path.Combine(v40Folder,"drafting-extensions")); PersonalizedDimensionSpecs.WriteSamples(Path.Combine(v40Folder,"personalized-offset")); LinkedDimensionSpecs.WriteSamples(Path.Combine(v40Folder,"linked-dimensions")); FileWorkflowSpecs.WriteSamples(Path.Combine(v40Folder,"file-workflows")); VideoDraftingSpecs.WriteSamples(Path.Combine(v40Folder,"video-drafting")); VideoDetailingSpecs.WriteSamples(Path.Combine(v40Folder,"video-detailing")); AngularOffsetSpecs.WriteSamples(Path.Combine(v40Folder,"angular-offset")); CustomerReplaySpecs.WriteSamples(Path.Combine(v40Folder,"customer-replay")); ExtendedReferenceSpecs.WriteDemo(Path.Combine(v40Folder,"extended-reference")); BridgingOrientationSpecs.WriteSamples(Path.Combine(v40Folder,"bridging-orientations")); BeamSymbolSpecs.WriteSamples(Path.Combine(v40Folder,"beam-symbols")); BridgingReferenceSpecs.WriteSamples(Path.Combine(v40Folder,"bridging-reference")); ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v40Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v40Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v40Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v40Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v40Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v40Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v40Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v40Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v40Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v40Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v40Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v41-samples", var v41Folder]) { SectionIllustrationSpecs.WriteSamples(Path.Combine(v41Folder,"section-gallery")); ReferenceBomAndNotesSpecs.WriteSamples(Path.Combine(v41Folder,"feedback-bom")); DeckInteractionSpecs.WriteSamples(Path.Combine(v41Folder,"deck-interactions")); DrawnLengthSpecs.WriteSamples(Path.Combine(v41Folder,"drawn-length")); V40StudySamples.WriteSamples(v41Folder); BeamContinuationSpecs.WriteSamples(Path.Combine(v41Folder,"beam-continuations")); BeamSplitSpecs.WriteSamples(Path.Combine(v41Folder,"split-beam")); SupportElevationSpecs.WriteSamples(Path.Combine(v41Folder,"support-elevations")); DimensionCreationPreferencesSpecs.WriteSamples(Path.Combine(v41Folder,"dimension-preferences")); DeckZoneSpecs.WriteSamples(Path.Combine(v41Folder,"deck-zones")); DeckDraftingSpecs.WriteSamples(Path.Combine(v41Folder,"deck-drafting")); CurvedSupportSpecs.WriteSamples(Path.Combine(v41Folder,"curved-supports")); CircularArcSpecs.WriteSamples(Path.Combine(v41Folder,"circular-arcs")); ArbitraryAssemblySpecs.WriteSamples(Path.Combine(v41Folder,"arbitrary-assembly")); BridgingMaterialLibrarySpecs.WriteSamples(Path.Combine(v41Folder,"bridging-materials")); DeckScheduleSpecs.WriteSamples(Path.Combine(v41Folder,"deck-schedules")); LeaderPathSpecs.WriteSamples(Path.Combine(v41Folder,"continuous-leader")); ManualDeckLabelSpecs.WriteSamples(Path.Combine(v41Folder,"manual-deck-labels")); DraftShapeSpecs.WriteSamples(Path.Combine(v41Folder,"draft-shapes")); DraftingExtensionsSpecs.WriteSamples(Path.Combine(v41Folder,"drafting-extensions")); PersonalizedDimensionSpecs.WriteSamples(Path.Combine(v41Folder,"personalized-offset")); LinkedDimensionSpecs.WriteSamples(Path.Combine(v41Folder,"linked-dimensions")); FileWorkflowSpecs.WriteSamples(Path.Combine(v41Folder,"file-workflows")); VideoDraftingSpecs.WriteSamples(Path.Combine(v41Folder,"video-drafting")); VideoDetailingSpecs.WriteSamples(Path.Combine(v41Folder,"video-detailing")); AngularOffsetSpecs.WriteSamples(Path.Combine(v41Folder,"angular-offset")); CustomerReplaySpecs.WriteSamples(Path.Combine(v41Folder,"customer-replay")); ExtendedReferenceSpecs.WriteDemo(Path.Combine(v41Folder,"extended-reference")); BridgingOrientationSpecs.WriteSamples(Path.Combine(v41Folder,"bridging-orientations")); BeamSymbolSpecs.WriteSamples(Path.Combine(v41Folder,"beam-symbols")); BridgingReferenceSpecs.WriteSamples(Path.Combine(v41Folder,"bridging-reference")); ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v41Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v41Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v41Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v41Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v41Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v41Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v41Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v41Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v41Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v41Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v41Folder,"baseline-v27","drafting")); }
if (failures.Count == 0 && args is ["--write-v42-samples", var v42Folder]) { SectionIllustrationSpecs.WriteSamples(Path.Combine(v42Folder,"section-gallery")); ReferenceBomAndNotesSpecs.WriteSamples(Path.Combine(v42Folder,"feedback-bom")); DeckInteractionSpecs.WriteSamples(Path.Combine(v42Folder,"deck-interactions")); DrawnLengthSpecs.WriteSamples(Path.Combine(v42Folder,"drawn-length")); V40StudySamples.WriteSamples(v42Folder); BeamContinuationSpecs.WriteSamples(Path.Combine(v42Folder,"beam-continuations")); BeamSplitSpecs.WriteSamples(Path.Combine(v42Folder,"split-beam")); SupportElevationSpecs.WriteSamples(Path.Combine(v42Folder,"support-elevations")); DimensionCreationPreferencesSpecs.WriteSamples(Path.Combine(v42Folder,"dimension-preferences")); DeckZoneSpecs.WriteSamples(Path.Combine(v42Folder,"deck-zones")); DeckDraftingSpecs.WriteSamples(Path.Combine(v42Folder,"deck-drafting")); CurvedSupportSpecs.WriteSamples(Path.Combine(v42Folder,"curved-supports")); CircularArcSpecs.WriteSamples(Path.Combine(v42Folder,"circular-arcs")); ArbitraryAssemblySpecs.WriteSamples(Path.Combine(v42Folder,"arbitrary-assembly")); BridgingMaterialLibrarySpecs.WriteSamples(Path.Combine(v42Folder,"bridging-materials")); DeckScheduleSpecs.WriteSamples(Path.Combine(v42Folder,"deck-schedules")); LeaderPathSpecs.WriteSamples(Path.Combine(v42Folder,"continuous-leader")); ManualDeckLabelSpecs.WriteSamples(Path.Combine(v42Folder,"manual-deck-labels")); DraftShapeSpecs.WriteSamples(Path.Combine(v42Folder,"draft-shapes")); DraftingExtensionsSpecs.WriteSamples(Path.Combine(v42Folder,"drafting-extensions")); PersonalizedDimensionSpecs.WriteSamples(Path.Combine(v42Folder,"personalized-offset")); LinkedDimensionSpecs.WriteSamples(Path.Combine(v42Folder,"linked-dimensions")); FileWorkflowSpecs.WriteSamples(Path.Combine(v42Folder,"file-workflows")); VideoDraftingSpecs.WriteSamples(Path.Combine(v42Folder,"video-drafting")); VideoDetailingSpecs.WriteSamples(Path.Combine(v42Folder,"video-detailing")); AngularOffsetSpecs.WriteSamples(Path.Combine(v42Folder,"angular-offset")); CustomerReplaySpecs.WriteSamples(Path.Combine(v42Folder,"customer-replay")); ExtendedReferenceSpecs.WriteDemo(Path.Combine(v42Folder,"extended-reference")); BridgingOrientationSpecs.WriteSamples(Path.Combine(v42Folder,"bridging-orientations")); BeamSymbolSpecs.WriteSamples(Path.Combine(v42Folder,"beam-symbols")); BridgingReferenceSpecs.WriteSamples(Path.Combine(v42Folder,"bridging-reference")); ConnectedWorkflowSpecs.WriteSamples(Path.Combine(v42Folder,"connected-workflows")); BeamWorkflowSpecs.WriteSamples(Path.Combine(v42Folder,"beam-workflows")); PhaseOneSpecs.WriteSamples(Path.Combine(v42Folder,"phase1")); GirderSectionSpecs.WriteSamples(Path.Combine(v42Folder,"edge-girder")); ConditionAttachmentSpecs.WriteSamples(Path.Combine(v42Folder,"conditions")); SmartSectionSpecs.WriteSamples(Path.Combine(v42Folder,"smart-sections")); BridgingDrawingSpecs.WriteSamples(Path.Combine(v42Folder,"bridging")); TextBarSpecs.WriteSamples(Path.Combine(v42Folder,"text-bars")); DrawingPageSpecs.WriteSamples(v42Folder); CombinedTransferSpecs.WriteSamples(Path.Combine(v42Folder,"baseline-v27")); AlignmentDraftingSpecs.WriteSamples(Path.Combine(v42Folder,"baseline-v27","drafting")); }
return failures.Count == 0 ? 0 : 1;




