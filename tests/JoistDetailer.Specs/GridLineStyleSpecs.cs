using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class GridLineStyleSpecs
{
    internal static void Run(Action<string, Action> test)
    {
        test("video grid dashes retain model lengths through zoom and selection weight", () =>
        {
            foreach (var zoom in new[] { .002, .25, 66d / 112, 234d / 112, 200 })
            foreach (var width in new[] { .7, 1.5 })
            foreach (var scale in new[] { 48, 96, 192 })
            {
                var dashes = CadLinePatterns.ScreenDashes("JD_GRID", scale, zoom, width);
                var expected = new[] { 60d, 12d, 12d, 12d };
                for (var i = 0; i < expected.Length; i++)
                    Near(expected[i] * scale / 96, dashes[i] * width / zoom);
            }
            Equal(0, CadLinePatterns.ScreenDashes("Continuous", 96, 1, .7).Length);
            Equal(0, CadLinePatterns.ScreenDashes("UNKNOWN", 96, 1, .7).Length);
        });
        test("video grid style changes only the grid layer and supports undo redo and reopen", () =>
        {
            var p = Demo(96);
            p = p with { Settings = p.Settings with { Layers = p.Settings.Layers.Select(l => l.Name == "GRID"
                ? l with { LineType = "Continuous", ScreenColorHex = "#123456", LineweightMillimeters = .25m } : l).ToImmutableArray() } };
            var before = ProjectStorage.Serialize(p);
            var w = ProjectWorkspace.FromSample(ProjectStorage.Deserialize(before));
            Equal("Continuous", w.Settings.Layer("GRID").LineType);
            w.ReplaceSettings(w.Settings.WithVideoGridlines());
            var after = ProjectStorage.Serialize(w.Project);
            Equal(before, ProjectStorage.Serialize(w.Project with { Settings = p.Settings }));
            Equal("#A0A0A0", w.Settings.Layer("GRID").ScreenColorHex);
            Equal(.18m, w.Settings.Layer("GRID").LineweightMillimeters!.Value);
            foreach (var layer in p.Settings.Layers.Where(l => l.Name != "GRID")) Equal(layer, w.Settings.Layer(layer.Name));
            Equal(true, w.Undo()); Equal(before, ProjectStorage.Serialize(w.Project));
            Equal(true, w.Redo()); Equal(after, ProjectStorage.Serialize(w.Project));
            Equal("JD_GRID", ProjectStorage.Deserialize(after).Settings.Layer("GRID").LineType);
        });
        foreach (var version in Enum.GetValues<DwgFileVersion>())
            test($"{version} grid pattern is by layer with solid jogs and circles at two sheet scales", () =>
            {
                var folder = Path.Combine(Path.GetTempPath(), "jd-grid-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                try
                {
                    foreach (var scale in new[] { 48, 96 })
                    {
                        var p = Demo(scale); var before = ProjectStorage.Serialize(p);
                        var path = Path.Combine(folder, "grid.dwg");
                        DwgExporter.Save(path, p, Options(p, version));
                        var read = DwgReader.Read(path);
                        Equal("JD_GRID", read.Layers["GRID"].LineType.Name);
                        var parts = read.LineTypes["JD_GRID"].Segments.Select(s => s.Length).ToArray();
                        Equal(4, parts.Length);
                        var expected = new[] { .625, -.125, .125, -.125 };
                        for (var i = 0; i < parts.Length; i++) Near(expected[i], parts[i]);
                        Near(scale, read.Header.LineTypeScale);
                        var axes = read.Entities.OfType<Line>().Where(l => l.Layer.Name == "GRID" && l.ExtendedData.Any()).ToArray();
                        Equal(10, axes.Length);
                        Equal(true, axes.All(l => l.LineType.Name == "ByLayer"));
                        var leaders = read.Entities.OfType<Line>().Where(l => l.Layer.Name == "GRID" && !l.ExtendedData.Any()).ToArray();
                        Equal(3, leaders.Length);
                        Equal(true, leaders.All(l => l.LineType.Name == "Continuous"));
                        Equal("Continuous", read.Layers["GRID_MARKS"].LineType.Name);
                        Near(796, read.Entities.OfType<DimensionLinear>().Sum(d => d.Measurement));
                        Equal(before, ProjectStorage.Serialize(p));
                    }
                }
                finally { Directory.Delete(folder, true); }
            });
    }

    private static ProjectSnapshot Demo(int scale)
    {
        var p = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory, "sample2-grid-study.joist.json"));
        var s = p.ReferenceSystems[0];
        var a = s.Axes[1] with { EndBubbleOffset = new(new(30), new(40)), Bubbles = GridBubblePlacement.End };
        return p with { Settings = ProjectSettings.VideoWorkspaceDefaults with { DrawingScaleDenominator = scale },
            ReferenceSystems = p.ReferenceSystems.SetItem(0, s with { Axes = s.Axes.SetItem(1, a) }) };
    }
    private static DwgExportOptions Options(ProjectSnapshot p, DwgFileVersion version) => new(null, p.ReferenceSystems[0].Id)
        { Version = version, AllowDraft = true };

    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);
        var reports = new Dictionary<string, DwgExportReport>();
        foreach (var scale in new[] { 48, 96 })
        foreach (var version in Enum.GetValues<DwgFileVersion>())
        {
            var p = Demo(scale); var name = $"video-grid-{scale}-{version}";
            ProjectStorage.Save(Path.Combine(directory, name + ".joist.json"), p);
            reports[name] = DwgExporter.Save(Path.Combine(directory, name + ".dwg"), p, Options(p, version));
        }
        File.WriteAllText(Path.Combine(directory, "export-reports.json"), JsonSerializer.Serialize(reports, new JsonSerializerOptions { WriteIndented = true }));
    }
    private static void Equal<T>(T expected, T actual)
    { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Near(double expected, double actual)
    { if (Math.Abs(expected - actual) > 1e-8) throw new Exception($"Expected {expected}; got {actual}"); }
}
