using System.Collections.Immutable;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class FixedDrawingStyleSpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("drawing parameter edits preserve custom revision cloud defaults through save and undo",()=>
        {
            var p=DeckZoneSpecs.Demo();var settings=p.Settings with {CloudPreferences=new(new(37.5m),"DETAILS")};
            var draft=ProjectSettingsDraft.From(settings);draft.DrawingScaleDenominator="48";
            var next=draft.ToSettings().WithFixedDrawingStyle();Equal(settings.CloudPreferences,next.CloudPreferences);
            var w=ProjectWorkspace.FromSample(p with {Settings=settings});w.ReplaceSettings(next);
            Equal(settings.CloudPreferences,ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)).Settings.CloudPreferences);
            w.Undo();Equal(settings,w.Settings);
        });
        test("hidden annotation dimensions stay hidden without hiding ordinary dimensions on the shared native layer",()=>
        {
            var dir=Path.Combine(Path.GetTempPath(),"jd-hidden-style-"+Guid.NewGuid());Directory.CreateDirectory(dir);
            try
            {
                var p=MarkupSpecs.Demo() with {HiddenDrawingLayers=["OTHER"]};
                var cloud=RevisionCloudGeometry.Create("Detail study",[new(new(0),new(0)),new(new(120),new(0)),new(new(120),new(120)),new(new(0),new(120))],new(new(24),"BEAMS"));
                p=p with {Annotations=p.Annotations.Add(cloud)};
                var file=Path.Combine(dir,"hidden.dwg");
                DwgExporter.Save(file,p,new("Detail study",p.ReferenceSystems.FirstOrDefault()?.Id){AllowDraft=true});var doc=DwgReader.Read(file);
                bool Has(Entity e,Guid id)=>e.ExtendedData.Any(x=>x.Value.Records.OfType<ExtendedDataString>().Any(r=>r.Value==id.ToString("D")));
                Equal(true,doc.Layers["REVISION"].IsOn);
                var cloudEntities=doc.Entities.Where(e=>Has(e,cloud.Id)).ToArray();
                Equal(true,cloudEntities.Length>0);Equal(true,cloudEntities.All(e=>!e.IsInvisible));
                var hidden=p.Annotations.Single(a=>a.Kind==AnnotationKind.JoistEndDiagram);
                var owned=doc.Entities.Where(e=>Has(e,hidden.Id)).ToArray();Equal(true,owned.Any(e=>e is DimensionLinear));
                Equal(true,owned.All(e=>e.IsInvisible));Equal(true,doc.Layers["DIMENSIONS"].IsOn);
                var plain=p.Annotations.First(a=>a.Kind==AnnotationKind.PointDimension);
                Equal(true,doc.Entities.Where(e=>Has(e,plain.Id)).All(e=>!e.IsInvisible));
            }
            finally{Directory.Delete(dir,true);}
        });
        test("legacy saved colors and weights cannot override the engineer standard",()=>
        {
            var settings=ProjectSettings.ProposedDefaults with {Layers=ProjectSettings.DefaultLayers
                .Select(l=>l with {ScreenColorHex="#123456",LineweightMillimeters=.09m}).ToImmutableArray()};
            var w=ProjectWorkspace.FromSample(DeckZoneSpecs.Demo() with {Settings=settings});
            var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project));
            Equal("#D000A0",reopened.Settings.Layer("joists").ScreenColorHex);
            Equal(.50m,reopened.Settings.Layer("JOISTS").LineweightMillimeters);
            Equal("#FFFFFF",reopened.Settings.Layer("DIMENSIONS").ScreenColorHex);
            Equal(.13m,reopened.Settings.Layer("REFERENCE").LineweightMillimeters);
            var fixedSettings=reopened.Settings.WithFixedDrawingStyle();
            Equal(true,fixedSettings.PlotLineweights);Equal("#000000",fixedSettings.WorkspaceBackgroundHex);
            Equal(.18m,fixedSettings.Layers.Single(l=>l.Name=="GRID").LineweightMillimeters);
        });
        test("legacy projects gain separate bubble bearing deck rib and border styles without model edits",()=>
        {
            var p=DeckZoneSpecs.Demo();var old=p.Settings with {Layers=p.Settings.Layers.Where(l=>ProjectSettings.RequiredLayerNames.Contains(l.Name)).ToImmutableArray()};
            old.Validate();Equal(.25m,old.Layer("GRID_MARKS").LineweightMillimeters);
            Equal(.40m,old.Layer("BEARING").LineweightMillimeters);Equal(.18m,old.Layer("DECK_RIBS").LineweightMillimeters);
            Equal(.50m,old.Layer("JD_SHEET").LineweightMillimeters);Equal(.25m,old.Layer("SHEET_INNER").LineweightMillimeters);
            var w=ProjectWorkspace.FromSample(p with {Settings=old});var before=ProjectStorage.Serialize(w.Project);
            w.ReplaceSettings(old.WithFixedDrawingStyle());w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("deck perimeter and secondary sheets retain distinct drawing roles",()=>
        {
            var p=DeckZoneSpecs.Demo();var zone=p.Annotations.First(a=>a.DeckZone is not null);
            var g=zone.Geometry(p);var outline=DeckZones.Layout(zone.DeckZone!).Outline;
            Equal(outline.Length,g.Lines.Count(l=>l.StyleLayer is null));
            Equal(true,g.Lines.Any(l=>l.StyleLayer=="DECK_RIBS"));
            Equal(.30m,p.Settings.Layer("DECK").LineweightMillimeters);Equal(.18m,p.Settings.Layer("DECK_RIBS").LineweightMillimeters);
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())
        foreach(var monochrome in new[]{false,true})
            test($"{version} {(monochrome?"monochrome":"color")} DWG preserves physical stroke hierarchy and light labels",()=>
            {
                var dir=Path.Combine(Path.GetTempPath(),"jd-style-"+Guid.NewGuid());Directory.CreateDirectory(dir);
                try
                {
                    var p=DeckZoneSpecs.Demo();p=p with {Settings=p.Settings with {PlotLineweights=false}};
                    var file=Path.Combine(dir,"style.dwg");DwgExporter.Save(file,p,new(p.Annotations.First(a=>a.DeckZone is not null).Plan,null){Version=version,Monochrome=monochrome,AllowDraft=true});
                    var doc=DwgReader.Read(file);
                    foreach(var (layer,weight) in new[]{("JOISTS",50),("BEAMS",50),("COLUMNS",50),("JOIST_GIRDERS",50),("WALLS",40),("BEARING",40),("BRIDGING",25),("DECK",30),("DECK_RIBS",18),("GRID",18),("GRID_MARKS",25),("DIMENSIONS",18),("TEXT",18),("DETAILS",35),("SECTION_CUT",50),("REFERENCE",13),("CONSTRUCTION",13),("REVISION",25),("JD_SHEET",50),("SHEET_INNER",25)})
                        Equal(weight,(int)doc.Layers[layer].LineWeight);
                    Equal(monochrome?new Color((short)7):new Color(0xD0,0,0xA0),doc.Layers["JOISTS"].Color);
                    Equal(true,doc.Entities.OfType<Line>().Any(l=>l.Layer.Name=="DECK_RIBS"));
                    Equal(true,doc.Entities.OfType<TextEntity>().All(t=>(int)t.LineWeight==18));
                    Equal(true,doc.Entities.OfType<MText>().All(t=>(int)t.LineWeight==18));
                    Equal("arial.ttf",doc.TextStyles["JD_TEXT"].Filename);
                    Equal("arial.ttf",doc.TextStyles["JD_SCHEDULE"].Filename);
                    Equal(true,(doc.Layouts[Layout.PaperLayoutName].Flags&PlotFlags.PrintLineweights)!=0);
                    foreach(var dim in doc.Entities.OfType<DimensionLinear>())
                    {Equal(18,(int)dim.Style.DimensionLineWeight);Equal(18,(int)dim.Style.ExtensionLineWeight);}
                }
                finally{Directory.Delete(dir,true);}
            });
    }
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
}
