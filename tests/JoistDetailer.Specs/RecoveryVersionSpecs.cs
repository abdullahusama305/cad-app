using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

/// <summary>Recovery files share the ordinary save format's immutable compatibility boundary.</summary>
internal static class RecoveryVersionSpecs
{
    private static readonly DateTimeOffset SavedAt = new DateTimeOffset(2026, 11, 2, 8, 9, 10, TimeSpan.Zero).AddTicks(1234567);
    private static ProjectSnapshot Legacy() => new(1, "Legacy recovery test", []);
    private static ProjectRecovery Checkpoint(ProjectSnapshot project, string? path = null) =>
        new(ProjectRecovery.CurrentSchemaVersion, SavedAt, path, project);

    internal static void Run(Action<string, Action> test)
    {
        test("video fields promote ordinary saves and autosaves to schema25 without mutating legacy snapshots",()=>
        {
            foreach(var project in new[]{VideoDraftingSpecs.Demo() with {SchemaVersion=1},VideoDetailingSpecs.Demo() with {SchemaVersion=1},Legacy() with {Information=new(){MarkDisplay=ProjectMarkDisplay.Design}},Legacy() with {Information=new(){ListExport=new()}},Legacy() with {Information=new(){JoistLengthAccuracyDenominator=8}}})AssertRoundTrip(project,25);
        });
        test("recovery promotes legacy automatic-marking projects to the normal save schema", () =>
        {
            var project = Legacy() with { AutomaticMarking = new() };
            AssertRoundTrip(project, 24);
        });
        test("recovery promotes legacy catalog-three projects without changing catalog evidence", () =>
        {
            var project = Legacy() with { Catalog = BuiltInReferenceCatalog.Sji2020ExtendedAsd };
            var restored = AssertRoundTrip(project, 24);
            Equal(3, restored.Catalog!.SchemaVersion);
            Equal(JsonSerializer.Serialize(project.Catalog), JsonSerializer.Serialize(restored.Catalog));
        });
        test("recovery promotes legacy bearing offsets and retains exact physical placement", () =>
        {
            var project = CustomerReplaySpecs.Fixture() with { SchemaVersion = 1 };
            var restored = AssertRoundTrip(project, 24);
            for (var i = 0; i < project.Joists.Length; i++)
            {
                var before = project.Joists[i];
                var after = restored.Joists[i];
                Equal(before.Placement, after.Placement);
                Equal(before.PieceMark, after.PieceMark);
                Equal(before.AutomaticMark, after.AutomaticMark);
                Equal(PlacementOperations.Resolve(before.Placement!, project.Supports, before.PlanId),
                    PlacementOperations.Resolve(after.Placement!, restored.Supports, after.PlanId));
            }
        });
        test("legacy recovery stays legacy when it uses no newer features", () =>
        {
            AssertRoundTrip(Legacy(), 1);
            var customer = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory, "charlotte-observed.joist.json"));
            Equal(1, customer.SchemaVersion);
            var restored = AssertRoundTrip(customer, 1);
            Equal(91, BomProjection.Build(restored).Sum(row => row.Quantity));
        });
        test("recovery preserves the original path and full timestamp while promoting only its project", () =>
        {
            var path = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Recovery test & drawings", "Original project.joist.json"));
            var source = Checkpoint(Legacy() with { AutomaticMarking = new() }, path);
            var restored = ProjectRecoveryStorage.Deserialize(ProjectRecoveryStorage.Serialize(source));
            Equal(path, restored.OriginalProjectPath);
            Equal(SavedAt.Ticks, restored.SavedAtUtc.Ticks);
            Equal(SavedAt.Offset, restored.SavedAtUtc.Offset);
            Equal(ProjectRecovery.CurrentSchemaVersion, restored.SchemaVersion);
            Equal(24, restored.Project.SchemaVersion);
            Equal(1, source.Project.SchemaVersion);
            Equal(SavedAt, source.SavedAtUtc);
            Equal(null, ProjectRecoveryStorage.Deserialize(ProjectRecoveryStorage.Serialize(Checkpoint(Legacy()))).OriginalProjectPath);
        });
        test("autosave does not mutate a saved live snapshot or add an undo transaction", () => WithDirectory(directory =>
        {
            var project = Legacy() with { AutomaticMarking = new() };
            var workspace = ProjectWorkspace.FromSample(project);
            var authoritative = Path.Combine(directory, "original.joist.json");
            workspace.Save(authoritative);
            var before = workspace.Project;
            var recovery = Checkpoint(before, workspace.FilePath);
            ProjectRecoveryStorage.Save(Path.Combine(directory, "autosave.joist-recovery.json"), recovery);
            Equal(true, ReferenceEquals(before, workspace.Project));
            Equal(true, ReferenceEquals(before, recovery.Project));
            Equal(1, workspace.Project.SchemaVersion);
            Equal(false, workspace.IsDirty);
            Equal(false, workspace.CanUndo);
            Equal(false, workspace.CanRedo);
            Equal(authoritative, workspace.FilePath);
        }));
        test("edited autosave reopens exact geometry and marks as dirty work and can save normally", () => WithDirectory(directory =>
        {
            var project = CustomerReplaySpecs.Fixture() with { SchemaVersion = 1 };
            var workspace = ProjectWorkspace.FromSample(project);
            var authoritative = Path.Combine(directory, "original.joist.json");
            workspace.Save(authoritative);
            workspace.Remove(workspace.Project.Joists[^1].Id);
            var before = workspace.Project;
            var canonical = ProjectStorage.Serialize(before);
            Equal(true, workspace.IsDirty);
            Equal(true, workspace.CanUndo);
            var path = Path.Combine(directory, "Recovery", "autosave.joist-recovery.json");
            ProjectRecoveryStorage.Save(path, Checkpoint(before, workspace.FilePath));
            Equal(true, ReferenceEquals(before, workspace.Project));
            Equal(true, workspace.IsDirty);
            Equal(true, workspace.CanUndo);
            Equal(false, workspace.CanRedo);
            var recovered = ProjectRecoveryStorage.Load(path);
            var reopened = ProjectWorkspace.Recover(recovered);
            Equal(24, reopened.Project.SchemaVersion);
            Equal(canonical, ProjectStorage.Serialize(reopened.Project));
            Equal(authoritative, reopened.FilePath);
            Equal(SavedAt, recovered.SavedAtUtc);
            Equal(true, reopened.IsDirty);
            Equal(false, reopened.CanUndo);
            Equal(false, reopened.CanRedo);
            Equal(11, BomProjection.Build(reopened.Project).Sum(row => row.Quantity));
            reopened.Save(authoritative);
            Equal(false, reopened.IsDirty);
            Equal(canonical, ProjectStorage.Serialize(ProjectWorkspace.Open(authoritative).Project));
            Equal(0, Directory.GetFiles(directory, "*.tmp", SearchOption.AllDirectories).Length);
            workspace.Undo();
            Equal(true, ReferenceEquals(project, workspace.Project));
            Equal(false, workspace.IsDirty);
        }));
        test("recovery rejects both future container and future embedded project versions", () =>
        {
            var valid = Checkpoint(Legacy());
            foreach (var unsupported in new[]
            {
                valid with { SchemaVersion = ProjectRecovery.CurrentSchemaVersion + 1 },
                valid with { Project = valid.Project with { SchemaVersion = ProjectSnapshot.CurrentSchemaVersion + 1 } }
            })
            {
                Throws<NotSupportedException>(() => ProjectRecoveryStorage.Serialize(unsupported));
                // Deliberately construct raw future input without the normal writer's validation.
                Throws<NotSupportedException>(() => ProjectRecoveryStorage.Deserialize(JsonSerializer.Serialize(unsupported)));
            }
            Equal(1, valid.Project.SchemaVersion);
        });
        test("rejected future autosaves preserve the last valid checkpoint byte for byte", () => WithDirectory(directory =>
        {
            var path = Path.Combine(directory, "autosave.joist-recovery.json");
            var source = Checkpoint(Legacy() with { AutomaticMarking = new() });
            ProjectRecoveryStorage.Save(path, source);
            var bytes = File.ReadAllBytes(path);
            foreach (var unsupported in new[]
            {
                source with { SchemaVersion = ProjectRecovery.CurrentSchemaVersion + 1 },
                source with { Project = source.Project with { SchemaVersion = ProjectSnapshot.CurrentSchemaVersion + 1 } }
            })
            {
                Throws<NotSupportedException>(() => ProjectRecoveryStorage.Save(path, unsupported));
                Equal(true, bytes.SequenceEqual(File.ReadAllBytes(path)));
                Equal(24, ProjectRecoveryStorage.Load(path).Project.SchemaVersion);
                Equal(0, Directory.GetFiles(directory, "*.tmp").Length);
            }
            Equal(1, source.Project.SchemaVersion);
        }));
        test("unsupported recovery reads leave shared-directory files untouched", () => WithDirectory(directory =>
        {
            var path = Path.Combine(directory, "future.joist-recovery.json");
            var future = Checkpoint(Legacy() with { SchemaVersion = ProjectSnapshot.CurrentSchemaVersion + 1 });
            var raw = JsonSerializer.Serialize(future);
            File.WriteAllText(path, raw);
            Throws<NotSupportedException>(() => ProjectRecoveryStorage.Load(path));
            Equal(raw, File.ReadAllText(path));
        }));
    }

    private static ProjectSnapshot AssertRoundTrip(ProjectSnapshot project, int schema)
    {
        var originalJson = JsonSerializer.Serialize(project);
        var recovery = Checkpoint(project);
        var json = ProjectRecoveryStorage.Serialize(recovery);
        using var raw = JsonDocument.Parse(json);
        Equal(schema, raw.RootElement.GetProperty("Project").GetProperty("SchemaVersion").GetInt32());
        var restored = ProjectRecoveryStorage.Deserialize(json);
        Equal(schema, restored.Project.SchemaVersion);
        Equal(ProjectStorage.Serialize(project), ProjectStorage.Serialize(restored.Project));
        Equal(originalJson, JsonSerializer.Serialize(project));
        Equal(true, ReferenceEquals(project, recovery.Project));
        return restored.Project;
    }

    private static void WithDirectory(Action<string> action)
    {
        var path = Path.Combine(Path.GetTempPath(), "joist-recovery-version-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try { action(path); }
        finally { Directory.Delete(path, recursive: true); }
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"Expected {expected}; got {actual}.");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}.");
    }
}
