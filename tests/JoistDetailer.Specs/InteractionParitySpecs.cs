using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class InteractionParitySpecs
{
    private static PlanPoint P(decimal x, decimal y) => new(new(x), new(y));
    private static ProjectWorkspace W()
    {
        var w = ProjectWorkspace.NewDrawing("Grid and dimension interactions", ProjectSettings.VideoWorkspaceDefaults);
        var s = w.ReferenceSystems[0];
        w.AddOffsetAxes(s.Id, new(s.Axes[0].Id, new(120), 2, OffsetDirection.Positive, "X", 1, ""));
        return w;
    }
    internal static void Run(Action<string, Action> test)
    {
        foreach (var mode in Enum.GetValues<AxisTableModification>())
        foreach (var field in new[] { "Running", "Spacing" })
            test($"axis table {mode} {field} edit preserves exact origin and following-axis rules", () =>
            {
                var w = W(); var s = w.ReferenceSystems[0] with { OriginX = new(24) };
                w.ReplaceReferenceSystem(s); var before = ProjectStorage.Serialize(w.Project);
                var draft = new AxisTableDraft(s) { Modification = mode };
                var row = draft.Rows.Single(r => r.Name == "X1");
                if (field == "Running") row.Running = "10'-6\""; else row.Spacing = "12'-6\"";
                w.ReplaceReferenceSystem(draft.ToReferenceSystem());
                Equal(150m, w.ReferenceSystems[0].Axes.Single(a => a.Name == "X1").Coordinate.Inches);
                Equal(mode == AxisTableModification.KeepSpacing ? 270m : 240m, w.ReferenceSystems[0].Axes.Single(a => a.Name == "X2").Coordinate.Inches);
                Equal(0m, w.ReferenceSystems[0].Axes[0].Coordinate.Inches);
                Equal(s.Axes[1], w.ReferenceSystems[0].Axes[1]);
                draft.Recalculate(); Equal("10'-6\"", row.Running); Equal("12'-6\"", row.Spacing);
                w.Undo(); Equal(before, ProjectStorage.Serialize(w.Project)); w.Redo();
                Equal(150m, ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)).ReferenceSystems[0].Axes.Single(a => a.Name == "X1").Coordinate.Inches);
            });
        test("axis table first spacing uses the reference origin and length editing retains the start", () =>
        {
            var w = W(); var s = w.ReferenceSystems[0] with { OriginX = new(24) };
            var draft = new AxisTableDraft(s) { Modification = AxisTableModification.KeepSpacing };
            var first = draft.Rows[0]; first.Spacing = "6\""; first.Start = "2'"; first.Length = "20'";
            var changed = draft.ToReferenceSystem();
            Equal(30m, changed.Axes[0].Coordinate.Inches); Equal(150m, changed.Axes[2].Coordinate.Inches);
            Equal(24m, changed.Axes[0].Start.Inches); Equal(264m, changed.Axes[0].End.Inches);
            draft.Recalculate(); first.End = "30'"; Equal(360m, draft.ToReferenceSystem().Axes[0].End.Inches);
        });
        test("axis table last coordinate field wins when correcting invalid input", () =>
        {
            var draft = new AxisTableDraft(W().ReferenceSystems[0]);
            var row = draft.Rows.Single(r => r.Name == "X1");
            row.Running = "invalid"; row.Spacing = "11'";
            draft.Recalculate(); Equal("11'-0\"", row.Running);
            row.Spacing = "invalid"; row.Running = "12'";
            draft.Recalculate(); Equal("12'-0\"", row.Spacing);
        });
        test("axis duplicate and reference-offset additions retain presentation and do not move existing axes", () =>
        {
            var w = W(); var s = w.ReferenceSystems[0];
            var original = s.Axes[2] with { EndBubbleOffset = P(12, 20), State = GridAxisDisplayState.Hidden };
            s = s with { Axes = s.Axes.SetItem(2, original) }; w.ReplaceReferenceSystem(s);
            var before = ProjectStorage.Serialize(w.Project);
            var draft = new AxisTableDraft(s) { Modification = AxisTableModification.KeepSpacing };
            var copy = draft.Duplicate(original.Id); var copy2 = draft.Duplicate(original.Id);
            Equal("X1_1", copy.Name); Equal("X1_2", copy2.Name);
            var added = draft.AddOffset(original.Id, "-8\"", "1.9");
            var result = draft.ToReferenceSystem(); Equal(7, result.Axes.Length);
            foreach (var axis in s.Axes) Equal(axis, result.Axes.Single(a => a.Id == axis.Id));
            Equal(112m, result.Axes.Single(a => a.Id == added.Id).Coordinate.Inches);
            Equal(original.EndBubbleOffset, result.Axes.Single(a => a.Id == copy.Id).EndBubbleOffset);
            Equal(original.State, result.Axes.Single(a => a.Id == copy.Id).State);
            Equal(before, ProjectStorage.Serialize(w.Project));
            w.ReplaceReferenceSystem(result); w.Undo(); Equal(before, ProjectStorage.Serialize(w.Project));
            Throws<ArgumentException>(() => draft.AddOffset(original.Id, "1'", "X1"));
        });
        test("invalid table values and propagation overflow leave the project and undo history intact", () =>
        {
            var w = W(); var before = ProjectStorage.Serialize(w.Project); var draft = new AxisTableDraft(w.ReferenceSystems[0]);
            draft.Rows[0].Spacing = "not a distance";
            Throws<FormatException>(() => w.ReplaceReferenceSystem(draft.ToReferenceSystem())); Equal(before, ProjectStorage.Serialize(w.Project));
            draft = new AxisTableDraft(w.ReferenceSystems[0]) { Modification = AxisTableModification.KeepSpacing };
            draft.Rows[0].Running = decimal.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"";
            Throws<OverflowException>(() => w.ReplaceReferenceSystem(draft.ToReferenceSystem())); Equal(before, ProjectStorage.Serialize(w.Project));
            draft = new AxisTableDraft(w.ReferenceSystems[0]); draft.Rows[0].Length = "-1'";
            Throws<ArgumentException>(() => w.ReplaceReferenceSystem(draft.ToReferenceSystem())); Equal(before, ProjectStorage.Serialize(w.Project));
        });
        test("table propagation moves rotated linked columns beams and joists atomically without changing member lengths", () =>
        {
            var w = ProjectWorkspace.FromSample(ReviewImprovementSpecs.Demo());
            var system = w.ReferenceSystems[0];
            w.ReplaceReferenceSystem(system with { Axes = system.Axes.Select(a => a.Family == GridAxisFamily.Y ? a with { End = new(900) } : a).ToImmutableArray() });
            var before = ProjectStorage.Serialize(w.Project);
            var old = w.Project; var draft = new AxisTableDraft(w.ReferenceSystems[0]) { Modification = AxisTableModification.KeepSpacing };
            draft.Rows.First(r => r.Family == GridAxisFamily.X).Running = "24\"";
            w.ReplaceReferenceSystem(draft.ToReferenceSystem());
            foreach (var support in old.Supports)
            {
                var current = w.Supports.Single(s => s.Id == support.Id);
                Near(20.7846096908, (double)(current.Start.X - support.Start.X).Inches);
                Near(12, (double)(current.Start.Y - support.Start.Y).Inches);
                Equal(support.Intersection, current.Intersection);
            }
            foreach (var j in old.Joists)
            {
                var current = w.Project.Joists.Single(x => x.Id == j.Id);
                Equal(j.Definition.ReferenceLength, current.Definition.ReferenceLength);
                Equal(PieceIdentity.Signature(j), PieceIdentity.Signature(current));
            }
            w.Undo(); Equal(before, ProjectStorage.Serialize(w.Project)); w.Redo();
            w.Project.Validate();
        });
        test("table edits outside linked reference extents reject without moving columns", () =>
        {
            var w = ProjectWorkspace.FromSample(ReviewImprovementSpecs.Demo()); var before = ProjectStorage.Serialize(w.Project);
            var draft = new AxisTableDraft(w.ReferenceSystems[0]) { Modification = AxisTableModification.KeepSpacing };
            draft.Rows.First(r => r.Family == GridAxisFamily.X).Running = "24\"";
            Throws<ArgumentException>(() => w.ReplaceReferenceSystem(draft.ToReferenceSystem()));
            Equal(before, ProjectStorage.Serialize(w.Project)); Equal(false, w.CanUndo);
        });
        test("function keys migrate defaults and preserve remapping clearing and autosave through restart", () => WithFolder(folder =>
        {
            var path = Path.Combine(folder, "preferences.json");
            File.WriteAllText(path, "{\"SchemaVersion\":1,\"AutoSaveEnabled\":true,\"ConfirmAutoSave\":false,\"AutoSaveMinutes\":7}");
            var old = ApplicationPreferencesStorage.LoadOrDefault(path);
            Equal(FunctionKeyCommand.EditLabels, FunctionKeys.Resolve(old.FunctionKeyBindings, 2, 0));
            var assigned = old with { FunctionKeyBindings = [new(6, FunctionKeyModifiers.Control | FunctionKeyModifiers.Shift, FunctionKeyCommand.EditLabels)] };
            ApplicationPreferencesStorage.Save(path, assigned);
            var read = ApplicationPreferencesStorage.LoadOrDefault(path);
            Equal(ApplicationPreferences.CurrentSchemaVersion, read.SchemaVersion); Equal(7, read.AutoSaveMinutes);
            Equal(FunctionKeyCommand.None, FunctionKeys.Resolve(read.FunctionKeyBindings, 2, 0));
            Equal(FunctionKeyCommand.EditLabels, FunctionKeys.Resolve(read.FunctionKeyBindings, 6, FunctionKeyModifiers.Control | FunctionKeyModifiers.Shift));
            ApplicationPreferencesStorage.Save(path, read with { AutoSaveMinutes = 9 });
            Equal(1, ApplicationPreferencesStorage.LoadOrDefault(path).FunctionKeyBindings.Length);
            ApplicationPreferencesStorage.Save(path, read with { FunctionKeyBindings = [] });
            Equal(0, ApplicationPreferencesStorage.LoadOrDefault(path).FunctionKeyBindings.Length);
        }));
        test("invalid duplicate reserved and unknown shortcut bindings never replace saved preferences", () => WithFolder(folder =>
        {
            var path = Path.Combine(folder, "preferences.json"); ApplicationPreferencesStorage.Save(path, ApplicationPreferences.Defaults); var before = File.ReadAllText(path);
            foreach (var bindings in new ImmutableArray<FunctionKeyBinding>[] {
                [new(2,0,FunctionKeyCommand.Save),new(2,0,FunctionKeyCommand.Undo)],
                [new(4,FunctionKeyModifiers.Alt,FunctionKeyCommand.Save)], [new(13,0,FunctionKeyCommand.Save)],
                [new(1,(FunctionKeyModifiers)8,FunctionKeyCommand.Save)], [new(1,0,(FunctionKeyCommand)99)] })
            {
                Throws<ArgumentException>(() => ApplicationPreferencesStorage.Save(path, ApplicationPreferences.Defaults with { FunctionKeyBindings = bindings }));
                Equal(before, File.ReadAllText(path));
            }
        }));
        test("custom grid text survives moves undo and schema migration without replacing measured geometry", () =>
        {
            var w = W(); var s = w.ReferenceSystems[0]; var d = new GridDimension(Guid.NewGuid(), s.Id, s.Axes[0].Id, s.Axes[2].Id, new(700), default);
            w.AddGridDimension(d); var before = ProjectStorage.Serialize(w.Project);
            w.ReplaceGridDimension(d with { TextOverride = "450" }); Equal(120m, GridDimensionOperations.Measure(s, w.GridDimensions[0]).Inches);
            w.Undo(); Equal(before, ProjectStorage.Serialize(w.Project)); w.Redo();
            w.ReplaceAxis(s.Id, s.Axes[2] with { Coordinate = new(150) });
            Equal(150m, GridDimensionOperations.Measure(w.ReferenceSystems[0], w.GridDimensions[0]).Inches); Equal("450", w.GridDimensions[0].TextOverride);
            var read = ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project with { SchemaVersion = 1 })); Equal(12, read.SchemaVersion); Equal("450", read.GridDimensions[0].TextOverride);
            var legacy = System.Text.Json.Nodes.JsonNode.Parse(ProjectStorage.Serialize(read))!;
            legacy["SchemaVersion"] = 11; legacy["GridDimensions"]![0]!.AsObject().Remove("TextOverride");
            Equal(null, ProjectStorage.Deserialize(legacy.ToJsonString()).GridDimensions[0].TextOverride);
            w.ReplaceGridDimension(w.GridDimensions[0] with { TextOverride = DimensionText.Normalize(" ") }); Equal(null, w.GridDimensions[0].TextOverride);
        });
        test("custom point-dimension text and caption are independent of exact aligned measurements and BOM", () =>
        {
            var p = Demo(); var annotation = p.Annotations.Single(); var d = annotation.Geometry(p).Dimensions.Single();
            Equal(500m, d.Measurement.Inches); Equal("EQ.", d.DisplayText); Equal("Review dimension", annotation.Text);
            var moved = annotation with { DetailAnchors = annotation.DetailAnchors.SetItem(1, new(null, LabelAnchor.Start, P(600,800))) };
            Equal(1000m, moved.Geometry(p).Dimensions.Single().Measurement.Inches); Equal("EQ.", moved.Geometry(p).Dimensions.Single().DisplayText);
            moved = moved with { DimensionTextOverride = null }; Equal("83'-4\"", moved.Geometry(p).Dimensions.Single().DisplayText);
            var read = ProjectStorage.Deserialize(ProjectStorage.Serialize(p with { SchemaVersion = 1 })); Equal(12, read.SchemaVersion); Equal("EQ.", read.Annotations[0].DimensionTextOverride);
            Equal(JsonSerializer.Serialize(BomProjection.BuildDraft(p)), JsonSerializer.Serialize(BomProjection.BuildDraft(read)));
            foreach (var invalid in new[] { "line\nbreak", "\\P", "<>", "%%d", new string('x',257) }) Throws<ArgumentException>(() => DimensionText.Normalize(invalid));
            Throws<ArgumentException>(() => ProjectStorage.Serialize(p with { Annotations = [annotation with { Kind = AnnotationKind.Note }] }));
        });
        test("canvas custom dimensions retain text through placement preview dragging and cancellation", () =>
        {
            var w = W(); var before = ProjectStorage.Serialize(w.Project);
            var session = new CanvasDetailSession(w.Project, "Roof", new(AnnotationKind.PointDimension) { DimensionTextOverride = "450", Direction = DimensionDirection.Aligned });
            session.Pick(new(null, LabelAnchor.Start, P(0,0))); session.Pick(new(null, LabelAnchor.Start, P(300,400)));
            var at = new DrawingAnchor(null, LabelAnchor.Start, P(500,0));
            Equal("450", session.Preview(at)!.DimensionTextOverride); Equal(before, ProjectStorage.Serialize(w.Project));
            var annotation = session.Pick(at)!; var moved = CanvasDetailing.MoveLabel(annotation, P(400,0));
            Equal("450", moved.Geometry(w.Project).Dimensions.Single().DisplayText); Equal(500m, moved.Geometry(w.Project).Dimensions.Single().Measurement.Inches);
            w.ApplyDetailing(w.PreviewCanvasDetail(w.Project, moved)); w.Undo(); Equal(before, ProjectStorage.Serialize(w.Project));
            var cancel = new CanvasDetailSession(w.Project, "Roof", session.Options); cancel.Pick(new(null, LabelAnchor.Start, P(0,0))); cancel.Cancel();
            Equal(before, ProjectStorage.Serialize(w.Project)); Throws<InvalidOperationException>(() => cancel.Pick(at));
        });
        foreach (var version in Enum.GetValues<DwgFileVersion>())
            test($"{version} custom dimension text survives native regeneration and clearing keeps measurements", () => WithFolder(folder =>
            {
                var p = Demo(); var path = Path.Combine(folder, "test.dwg"); DwgExporter.Save(path, p, Options(p, version));
                var read = DwgReader.Read(path); var point = read.Entities.OfType<DimensionLinear>().Single(d => d.Text == "EQ.");
                Near(500, point.Measurement); Equal(true, point.Block.Entities.OfType<MText>().Any(t => t.Value == "EQ."));
                point.UpdateBlock(); Equal("EQ.", point.Text); Near(500, point.Measurement);
                Equal(true, point.Block.Entities.OfType<MText>().Any(t => t.Value == "EQ."));
                DwgWriter.Write(path, read); Equal("EQ.", DwgReader.Read(path).Entities.OfType<DimensionLinear>().Single(d => Math.Abs(d.Measurement - 500) < .001).Text);
                p = Cleared(p); DwgExporter.Save(path, p, Options(p, version));
                read = DwgReader.Read(path); Equal(true, read.Entities.OfType<DimensionLinear>().All(d => string.IsNullOrEmpty(d.Text)));
                Near(500, read.Entities.OfType<DimensionLinear>().Single(d => Math.Abs(d.Measurement - 500) < .001).Measurement);
            }));
    }
    internal static ProjectSnapshot Demo()
    {
        var w = W(); var s = w.ReferenceSystems[0]; var draft = new AxisTableDraft(s);
        draft.AddOffset(s.Axes[2].Id, "-8\"", "1.9"); w.ReplaceReferenceSystem(draft.ToReferenceSystem()); s = w.ReferenceSystems[0];
        w.SetPlan(new(Guid.NewGuid(), "Roof", "Grid/table and custom dimension study", "S-25", "") { ReferenceSystemId = s.Id });
        var chain = w.AddGridDimensionChain(s.Id, s.Axes[0].Id, s.Axes[3].Id, new(700));
        w.ReplaceGridDimension(chain[0] with { TextOverride = "450" });
        var a = new DrawingAnnotation(Guid.NewGuid(), "Roof", AnnotationKind.PointDimension, P(500,-100), default, "Review dimension", "", 1, null, [])
        { DimensionDirection = DimensionDirection.Aligned, DimensionTextOverride = "EQ.", DetailAnchors = [new(null,LabelAnchor.Start,P(0,0)),new(null,LabelAnchor.Start,P(300,400))] };
        w.ApplyDetailing(w.PreviewDetailMarkup(a)); return w.Project;
    }
    private static ProjectSnapshot Cleared(ProjectSnapshot p) => p with {
        GridDimensions = p.GridDimensions.Select(d => d with { TextOverride = null }).ToImmutableArray(),
        Annotations = p.Annotations.Select(a => a with { DimensionTextOverride = null }).ToImmutableArray() };
    private static DwgExportOptions Options(ProjectSnapshot p, DwgFileVersion version) => new("Roof", p.ReferenceSystems[0].Id) { Version = version };
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory); var reports = new Dictionary<string, DwgExportReport>();
        foreach (var cleared in new[] { false, true })
        {
            var p = cleared ? Cleared(Demo()) : Demo(); var stem = cleared ? "interaction-measured" : "interaction-custom";
            ProjectStorage.Save(Path.Combine(directory, stem + ".joist.json"), p); ExcelBomExporter.Save(Path.Combine(directory, stem + ".xlsx"), p);
            foreach (var version in Enum.GetValues<DwgFileVersion>())
            { var name = stem + "-" + version; reports[name] = DwgExporter.Save(Path.Combine(directory, name + ".dwg"), p, Options(p, version)); }
        }
        File.WriteAllText(Path.Combine(directory, "export-reports.json"), JsonSerializer.Serialize(reports, new JsonSerializerOptions { WriteIndented = true }));
    }
    private static void WithFolder(Action<string> action) { var p = Path.Combine(Path.GetTempPath(), "jd-interaction-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); try { action(p); } finally { Directory.Delete(p,true); } }
    private static void Equal<T>(T expected,T actual) { if (!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Near(double expected,double actual) { if (Math.Abs(expected-actual)>.000001) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Throws<T>(Action action) where T:Exception { try { action(); } catch(T) { return; } throw new Exception("Expected "+typeof(T).Name); }
}
