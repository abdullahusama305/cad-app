using System.Collections.Immutable;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Types.Units;
using ACadSharp.XData;
using CSMath;
using JoistDetailer.Core;
using JoistDetailer.Export;

internal static class DwgSpecs
{
    private static ProjectSnapshot Demo() => ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"cad-interaction-demo.joist.json"));
    private static DwgExportOptions Options(ProjectSnapshot p) => new(p.Supports.FirstOrDefault()?.PlanId,p.ReferenceSystems.FirstOrDefault()?.Id);
    internal static void Run(Action<string,Action> test)
    {
        foreach (var version in Enum.GetValues<DwgFileVersion>())
            test($"native {version} DWG round-trip preserves editable geometry dimensions units and layers",() =>
            {
                var p = Demo(); var before = ProjectStorage.Serialize(p);
                WithOutput(path =>
                {
                    var report = DwgExporter.Save(path,p,Options(p) with { Version = version });
                    Equal(version == DwgFileVersion.AutoCad2013 ? "AC1027" : "AC1032",Encoding.ASCII.GetString(File.ReadAllBytes(path),0,6));
                    CheckPageHeader(path);
                    Equal(true,new FileInfo(path).Length>1000); Equal(true,report.CanExport);
                    Equal(true,report.Warnings.All(w=>w.Contains("UNVERIFIED designation") || w.Contains("ENGINEERING CHECK ReferenceDataUnavailable. No reviewed load-table rows are installed.")));
                    foreach(var j in p.Joists)
                        Equal(true,report.Warnings.Any(w=>w.StartsWith(j.PieceMark+" / "+j.Definition.Designation+" (",StringComparison.Ordinal) && w.Contains("ENGINEERING CHECK ReferenceDataUnavailable")));
                    var read = DwgReader.Read(path); Equal(UnitsType.Inches,read.Header.InsUnits);
                    Equal(2,read.Entities.OfType<Line>().Count(l => l.Layer.Name == "JOISTS"));
                    var beam = read.Entities.OfType<Line>().First(l => l.Layer.Name == "BEAMS");
                    Near(600,beam.EndPoint.X-beam.StartPoint.X);
                    Equal(true,read.Entities.Any(t => PlainText(t).Contains("JD1")));
                    Equal(p.GridDimensions.Length,read.Entities.OfType<DimensionLinear>().Count());
                    Equal(true,read.Layers.Contains("JOISTS")); Equal(report.ModelEntities,read.Entities.Count);
                    Equal(before,ProjectStorage.Serialize(p));
                });
            });
        test("DWG layout stores 24x36 media and locked 1:96 viewport without scaling model geometry",() => WithOutput(path =>
        {
            var p = Demo(); DwgExporter.Save(path,p,Options(p)); var read = DwgReader.Read(path);
            var layout = read.Layouts[Layout.PaperLayoutName];
            Near(36*25.4,layout.PaperWidth); Near(24*25.4,layout.PaperHeight); Equal(PlotPaperUnits.Inches,layout.PaperUnits);
            Near(1,layout.NumeratorScale); Near(1,layout.DenominatorScale);
            var viewport = layout.Viewports.Single(v => !v.RepresentsPaper);
            Near(1d/96,viewport.ScaleFactor); Equal(true,viewport.Status.HasFlag(ViewportStatusFlags.ViewportZoomLocking));
            Equal(false,read.Layers[DwgExporter.ViewportLayer].PlotFlag);
            Equal(UnitsType.Inches,read.PaperSpace.Units);
        }));
        test("DWG plan selection isolates geometry and checks pending marks in that plan",() => WithOutput(path =>
        {
            var p = Demo();
            var extra = p.Joists[0] with { Id = Guid.NewGuid(),PlanId = "Roof",PieceMark = "P99",IsTemporaryMark = true,Placement = null };
            p = p with { Joists = p.Joists.Add(extra),Supports = p.Supports.Add(p.Supports[0] with { Id = Guid.NewGuid(),PlanId = "Roof",Name = "Roof only" }) };
            var r = DwgExporter.Save(path,p,Options(p)); Equal(2,r.PlacedJoists); Equal(5,r.Supports); Equal(0,r.PendingMarks);
            Equal(false,DwgReader.Read(path).Entities.OfType<TextEntity>().Any(t => t.Value.Contains("Roof only")));
            var other = DwgExporter.Preview(p,Options(p) with { PlanId = "Roof" }); Equal(false,other.CanExport); Equal(1,other.UnplacedJoists); Equal(1,other.PendingMarks);
            Throws<ArgumentException>(() => DwgExporter.Preview(p,new(null,null)));
            Throws<ArgumentException>(() => DwgExporter.Preview(p,new("missing",null)));
            Throws<ArgumentException>(() => DwgExporter.Preview(p,Options(p) with { ReferenceSystemId = Guid.NewGuid() }));
        }));
        test("DWG final handoff refuses temporary stale and conflicting marks without replacing a file",() => WithOutput(path =>
        {
            File.WriteAllText(path,"existing deliverable"); var p = MarkingSpecs.Demo(); var original = ProjectStorage.Serialize(p);
            Equal(18,DwgExporter.Preview(p,Options(p)).PendingMarks);
            Throws<InvalidOperationException>(() => DwgExporter.Save(path,p,Options(p))); Equal("existing deliverable",File.ReadAllText(path));
            var marked = PieceMarker.Preview(p,new()).Result;
            var edited = marked.Joists[0] with { Definition = marked.Joists[0].Definition with { Slope = "1/12" } };
            var stale = marked with { Joists = marked.Joists.SetItem(0,edited) };
            Equal(false,DwgExporter.Preview(stale,Options(stale)).CanExport);
            Throws<InvalidOperationException>(() => DwgExporter.Save(path,stale,Options(stale)));
            Equal("existing deliverable",File.ReadAllText(path)); Equal(1,Directory.GetFiles(Path.GetDirectoryName(path)!).Length);
            var draft = DwgExporter.Save(path,p,Options(p) with { AllowDraft = true }); Equal(18,draft.PendingMarks);
            var read = DwgReader.Read(path);
            Equal(true,read.PaperSpace.Entities.OfType<TextEntity>().Any(t => t.Value.Contains("DRAFT EXPORT")));
            Equal(18,read.Entities.Count(t => PlainText(t).Contains(" *")));
            Equal(original,ProjectStorage.Serialize(p));
            DwgExporter.Save(path,marked,Options(marked)); Equal(18,DwgReader.Read(path).Entities.OfType<Line>().Count(l => l.Layer.Name == "JOISTS"));
        }));
        test("DWG omits unplaced members only by explicit draft choice and refuses a drawing with no geometry",() => WithOutput(path =>
        {
            var p = Demo(); p = p with { Joists = p.Joists.SetItem(0,p.Joists[0] with { Placement = null }) };
            Equal(false,DwgExporter.Preview(p,Options(p)).CanExport);
            Throws<InvalidOperationException>(() => DwgExporter.Save(path,p,Options(p)));
            var r = DwgExporter.Save(path,p,Options(p) with { AllowDraft = true }); Equal(1,r.PlacedJoists); Equal(1,r.UnplacedJoists);
            Equal(1,DwgReader.Read(path).Entities.OfType<Line>().Count(l => l.Layer.Name == "JOISTS"));
            p = p with { Supports = [],ReferenceSystems = [],GridDimensions = [],Joists = [p.Joists[0]] };
            Throws<InvalidOperationException>(() => DwgExporter.Save(path,p,Options(p) with { PlanId = p.Joists[0].PlanId,AllowDraft = true }));
        }));
        test("DWG grid origin does not translate world geometry and suppressed axes keep dimension references",() => WithOutput(path =>
        {
            var p = Demo(); var system = p.ReferenceSystems[0]; var axis = system.Axes.First(a => a.Family == GridAxisFamily.X);
            axis = axis with { State = GridAxisDisplayState.Hidden,Bubbles = GridBubblePlacement.End,EndBubbleOffset = new(new(30),new(20)) };
            system = system with { OriginX = new(5000),OriginY = new(-2000),Axes = system.Axes.SetItem(Array.FindIndex(system.Axes.ToArray(),a => a.Id == axis.Id),axis) };
            p = p with { ReferenceSystems = p.ReferenceSystems.SetItem(0,system) };
            var r = DwgExporter.Save(path,p,Options(p)); var read = DwgReader.Read(path);
            var line = read.Entities.OfType<Line>().Single(l => HasId(l,axis.Id));
            Near((double)axis.Coordinate.Inches,line.StartPoint.X); Near((double)axis.Start.Inches,line.StartPoint.Y); Equal("HIDDEN",line.LineType.Name);
            Equal(true,read.Entities.OfType<Circle>().Any(c => Math.Abs(c.Center.X-(double)axis.Coordinate.Inches-30)<1e-8 && Math.Abs(c.Center.Y-(double)axis.End.Inches-20)<1e-8));
            Equal(system.Axes.Count(a => a.State != GridAxisDisplayState.Invisible),r.GridAxes);
            foreach (var hidden in system.Axes.Where(a => a.State == GridAxisDisplayState.Invisible)) Equal(false,read.Entities.Any(e => HasId(e,hidden.Id)));
            Equal(p.GridDimensions.Length,r.Dimensions);
            foreach (var dimension in p.GridDimensions)
                Near((double)GridDimensionOperations.Measure(system,dimension).Inches,read.Entities.OfType<DimensionLinear>().Single(d => HasId(d,dimension.Id)).Measurement);
        }));
        test("DWG exact fractional coordinates survive CAD conversion and dimensions remain editable",() => WithOutput(path =>
        {
            var p = Demo(); var system = p.ReferenceSystems[0]; var dimension = p.GridDimensions[0];
            var index = Array.FindIndex(system.Axes.ToArray(),a => a.Id == dimension.SecondAxisId);
            system = system with { Axes = system.Axes.SetItem(index,system.Axes[index] with { Coordinate = new(333.03125m) }) };
            p = p with { ReferenceSystems = p.ReferenceSystems.SetItem(0,system),GridDimensions = [dimension with { LabelOffset = new(7.125m) }] };
            var before = ProjectStorage.Serialize(p); DwgExporter.Save(path,p,Options(p)); var read = DwgReader.Read(path);
            var dim = read.Entities.OfType<DimensionLinear>().Single(); var expected = (double)GridDimensionOperations.Measure(system,dimension).Inches;
            Near(expected,dim.Measurement); Equal(true,dim.Block is not null && dim.Block.Entities.Count>0);
            Near((dim.FirstPoint.X+dim.SecondPoint.X)/2+7.125,dim.TextMiddlePoint.X);
            var end = dim.SecondPoint+new XYZ(12,0,0); dim.SecondPoint = end; dim.DefinitionPoint = end; dim.UpdateBlock();
            DwgWriter.Write(path,read); Near(expected+12,DwgReader.Read(path).Entities.OfType<DimensionLinear>().Single().Measurement);
            Equal(before,ProjectStorage.Serialize(p));
        }));
        test("DWG applies fixed colors and weights to legacy settings and reports fallback line types and precision",() => WithOutput(path =>
        {
            var p = Demo(); p = p with { Settings = p.Settings with { DimensionPrecisionDenominator = 1024,
                Layers = p.Settings.Layers.Select(l => l.Name == "JOISTS" ? l with { ScreenColorHex = "#123456",LineType = "CUSTOM",LineweightMillimeters = .27m } : l).ToImmutableArray() } };
            var r = DwgExporter.Save(path,p,Options(p)); var read = DwgReader.Read(path);
            Equal(new Color(0xD0,0x00,0xA0),read.Layers["JOISTS"].Color); Equal(50,(int)read.Layers["JOISTS"].LineWeight);
            Equal("Continuous",read.Layers["JOISTS"].LineType.Name); Equal((short)8,read.Header.LinearUnitPrecision);
            Equal(false,r.Warnings.Any(w => w.Contains("lineweight mapped"))); Equal(true,r.Warnings.Any(w => w.Contains("unknown line type"))); Equal(true,r.Warnings.Any(w => w.Contains("1/256")));
            DwgExporter.Save(path,p,Options(p) with { Monochrome = true,IncludeDesignations = false }); read = DwgReader.Read(path);
            Equal(new Color((short)7),read.Layers["JOISTS"].Color);
            foreach (var j in p.Joists) Equal(j.PieceMark+" [UNVERIFIED]",PlainText(read.Entities.Single(t => t is TextEntity or MText && HasId(t,j.Id))));
        }));
        test("DWG paper orientation scale and fit checks do not change model lengths",() => WithOutput(path =>
        {
            var p = Demo(); p = p with { Settings = p.Settings with { SheetSize = SheetSize.Review11x17,SheetOrientation = SheetOrientation.Portrait,DrawingScaleDenominator = 1 } };
            var r = DwgExporter.Preview(p,Options(p)); Equal(false,r.CanExport); Equal(false,r.FitsSheet); Near(11,r.SheetWidthInches); Near(17,r.SheetHeightInches);
            Throws<InvalidOperationException>(() => DwgExporter.Save(path,p,Options(p)));
            DwgExporter.Save(path,p,Options(p) with { AllowDraft = true }); var read = DwgReader.Read(path);
            Equal(true,read.PaperSpace.Entities.OfType<TextEntity>().Any(t => t.Value.Contains("CLIPS")));
            Near(1,read.Layouts[Layout.PaperLayoutName].Viewports.Single(v => !v.RepresentsPaper).ScaleFactor);
            Near(600,read.Entities.OfType<Line>().First(l => l.Layer.Name == "BEAMS").EndPoint.X-read.Entities.OfType<Line>().First(l => l.Layer.Name == "BEAMS").StartPoint.X);
        }));
        test("DWG rejects invalid version path extreme coordinates and zero dimensions before file replacement",() => WithOutput(path =>
        {
            var p = Demo(); File.WriteAllText(path,"previous");
            Throws<ArgumentException>(() => DwgExporter.Save(path+".dxf",p,Options(p)));
            Throws<ArgumentException>(() => DwgExporter.Save(path,p,Options(p) with { Version = (DwgFileVersion)99 }));
            Throws<DirectoryNotFoundException>(() => DwgExporter.Save(Path.Combine(path,"missing.dwg"),p,Options(p)));
            var extreme = p with { Supports = p.Supports.Add(p.Supports[0] with { Id = Guid.NewGuid(),Start = new(new(100_000_001),Length.Zero) }) };
            Throws<ArgumentException>(() => DwgExporter.Save(path,extreme,Options(extreme)));
            var d = p.GridDimensions[0]; var system = p.ReferenceSystems[0]; var a = system.Axes.Single(a => a.Id == d.FirstAxisId);
            system = system with { Axes = system.Axes.Select(b => b.Id == d.SecondAxisId ? b with { Coordinate = a.Coordinate } : b).ToImmutableArray() };
            p = p with { ReferenceSystems = p.ReferenceSystems.SetItem(0,system) };
            Throws<InvalidOperationException>(() => DwgExporter.Save(path,p,Options(p))); Equal("previous",File.ReadAllText(path));
        }));
        test("DWG grid-only sample retains the recorded 66 foot 4 inch chain and Unicode title",() => WithOutput(path =>
        {
            var p = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"sample2-grid-study.joist.json")) with { ProjectName = "Grid café — Δ" };
            var r = DwgExporter.Save(path,p,Options(p)); Equal(8,r.Dimensions); var read = DwgReader.Read(path);
            Near(796,read.Entities.OfType<DimensionLinear>().Sum(d => d.Measurement));
            Equal(true,read.PaperSpace.Entities.OfType<TextEntity>().Any(t => t.Value.Contains("café — Δ")));
        }));
        test("DWG can contain dimensions alone when every referenced grid axis is suppressed",() => WithOutput(path =>
        {
            var p = Demo(); p = p with { Supports = [],Joists = [],ReferenceSystems = p.ReferenceSystems.Select(s => s with
                { Axes = s.Axes.Select(a => a with { State = GridAxisDisplayState.Invisible }).ToImmutableArray() }).ToImmutableArray() };
            var r = DwgExporter.Save(path,p,Options(p)); Equal(0,r.GridAxes); Equal(3,r.Dimensions);
            Equal(3,DwgReader.Read(path).Entities.Count);
        }));
        test("DWG multi-page drawing preserves six hundred placed members and consistent section headers",() => WithOutput(path =>
        {
            var p = PieceMarker.Preview(MarkingSpecs.Demo(),new()).Result;
            var supports = p.Supports.Select(s => s with { End = s.End with { X = new(30050) } }).ToImmutableArray();
            var source = p.Joists[0];
            p = p with { Supports = supports,Settings = p.Settings with { DrawingScaleDenominator = 1000 },
                Joists = Enumerable.Range(1,600).Select(i => source with { Id = Guid.NewGuid(),Placement = new(
                    PlacementOperations.AtCoordinate(supports[0],new(i*50)),PlacementOperations.AtCoordinate(supports[1],new(i*50))) }).ToImmutableArray() };
            var r = DwgExporter.Save(path,p,Options(p)); CheckPageHeader(path); Equal(600,r.PlacedJoists);
            Equal(600,DwgReader.Read(path).Entities.OfType<Line>().Count(l => l.Layer.Name == "JOISTS"));
        }));
    }
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);
        var cad = Demo(); var grid = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"sample2-grid-study.joist.json"));
        var marked = PieceMarker.Preview(MarkingSpecs.Demo(),new()).Result;
        var results = new Dictionary<string,DwgExportReport>();
        foreach (var (name,p) in new[] { ("cad-interaction-demo",cad),("sample2-grid-study",grid),("marking-workflow-demo",marked) })
            results.Add(name,DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,Options(p)));
        results.Add("cad-interaction-demo-2018",DwgExporter.Save(Path.Combine(directory,"cad-interaction-demo-2018.dwg"),cad,
            Options(cad) with { Version = DwgFileVersion.AutoCad2018 }));
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(results,new JsonSerializerOptions { WriteIndented = true }));
    }
    private static void WithOutput(Action<string> test)
    { var folder = Path.Combine(Path.GetTempPath(),"jd-dwg-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
      try { test(Path.Combine(folder,"test.dwg")); } finally { Directory.Delete(folder,true); } }
    private static void Equal<T>(T a,T b) { if (!EqualityComparer<T>.Default.Equals(a,b)) throw new Exception($"Expected {a}; got {b}"); }
    private static string PlainText(Entity entity)=>entity switch {TextEntity text=>text.Value,MText text=>text.PlainText,_=>""};
    private static void Near(double a,double b) { if (Math.Abs(a-b)>1e-8) throw new Exception($"Expected {a}; got {b}"); }
    private static bool HasId(Entity entity,Guid id) => entity.ExtendedData.Any(pair => pair.Key.Name == DwgExporter.ApplicationId
        && pair.Value.Records.OfType<ExtendedDataString>().Any(r => r.Value == id.ToString("D")));
    private static void CheckPageHeader(string path)
    {
        var data = File.ReadAllBytes(path); var header = data.AsSpan(128,108).ToArray(); uint seed = 1;
        for (var i=0;i<header.Length;i++) { seed = unchecked(seed*0x343fd+0x269ec3); header[i] ^= (byte)(seed>>16); }
        Equal(BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(0x60)),BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(0x40)));
        var repeat = (int)BinaryPrimitives.ReadUInt64LittleEndian(header.AsSpan(0x34));
        Equal(true,data.AsSpan(128,108).SequenceEqual(data.AsSpan(repeat,108)));
    }
    private static void Throws<T>(Action a) where T:Exception { try { a(); } catch(T) { return; } throw new Exception("Expected "+typeof(T).Name); }
}
