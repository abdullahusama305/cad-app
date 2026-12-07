using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class BeamSymbolSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo();var basis=p.Supports[0];
        var beams=Enum.GetValues<BeamStudGlyph>().Select((glyph,i)=>basis with {Id=Guid.NewGuid(),Name="GS_"+glyph,Start=P(0,i*60),End=P(120,i*60),Section="C12x20.7",DesignationEvidence=ApprovedDesignations.Verify("C12x20.7","STEEL"),
            BeamDetail=new(Orientation:i<4?(BeamOrientation)(i+1):BeamOrientation.Unspecified,StudSymbol:"TAG"+i){StudGlyph=glyph,StudSymbolRadius=glyph==BeamStudGlyph.Legacy?null:new(3),StudLayout=new(new(40),new(20),new(20))}}).ToImmutableArray();
        p=p with {ProjectName="Beam symbol drafting choices — synthetic",Supports=beams,Joists=[]};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var b=p.Supports[0];
        foreach(var glyph in Enum.GetValues<BeamStudGlyph>())
        {
            var g=glyph;test("beam glyph exact primitive counts "+g,()=>{
                var beam=b with {BeamDetail=b.BeamDetail! with {StudGlyph=g,StudSymbolRadius=new(3)}};var at=BeamWorkflows.Studs(beam)[0];var shape=BeamDrawing.StudGeometry(beam,at,new(2.4m));
                Eq(g is BeamStudGlyph.Legacy or BeamStudGlyph.Circle or BeamStudGlyph.CircleCross?1:0,shape.Circles.Length);
                Eq(g is BeamStudGlyph.Legacy or BeamStudGlyph.Cross or BeamStudGlyph.CircleCross?2:g==BeamStudGlyph.Tick?1:0,shape.Lines.Length);
                if(shape.Circles.Length>0)Eq(g==BeamStudGlyph.Legacy?new Length(2.4m):new Length(3),shape.Circles[0].Radius);
            });
        }
        test("new beam glyphs retain fixed model radius while legacy caller size remains intact",()=>{
            var stud=BeamWorkflows.Studs(b)[0];Eq(new Length(5),BeamDrawing.StudGeometry(b,stud,new(5)).Circles[0].Radius);
            var next=b with {BeamDetail=b.BeamDetail! with {StudGlyph=BeamStudGlyph.Circle}};Eq(new Length(2.4m),BeamDrawing.StudGeometry(next,stud,new(5)).Circles[0].Radius);
        });
        test("stud ticks follow angled beam perpendicular and do not move stations",()=>{
            var beam=b with {Start=P(0,0),End=P(30,40),BeamDetail=new(){StudGlyph=BeamStudGlyph.Tick,StudSymbolRadius=new(5),StudLayout=new(new(10),new(0),new(0))}};
            var studs=BeamWorkflows.Studs(beam);Eq(6,studs.Length);var line=BeamDrawing.StudGeometry(beam,studs[1],new(1)).Lines[0];Eq(new DraftSegment(P(10,5),P(2,11)),line);Eq(P(6,8),studs[1].Position);
        });
        foreach(var orientation in Enum.GetValues<BeamOrientation>().Where(x=>x!=BeamOrientation.Unspecified))
        {
            var o=orientation;test("channel orientation uses an explicit distinct U cue "+o,()=>{
                var beam=b with {BeamDetail=new(Orientation:o)};var lines=BeamDrawing.ChannelCue(beam);Eq(3,lines.Length);
                var expected=o switch {BeamOrientation.Near=>new DraftSegment(P(54,-6),P(54,6)),BeamOrientation.Far=>new DraftSegment(P(54,6),P(54,-6)),BeamOrientation.Top=>new DraftSegment(P(66,-6),P(54,-6)),_=>new DraftSegment(P(54,-6),P(66,-6))};Eq(expected,lines[0]);
            });
            foreach(var operation in Enum.GetValues<AssemblyTransform>())
            {
                var op=operation;test("channel cue follows transformed physical geometry "+o+" / "+op,()=>{
                    var beam=b with {BeamDetail=new(Orientation:o)};var transform=new OrthogonalTransform(op,P(50,90),P(800,900));var changed=beam with {Start=transform.Point(beam.Start),End=transform.Point(beam.End),BeamDetail=BeamDrawing.TransformDetail(beam.BeamDetail,transform)};
                    Eq(Segments(BeamDrawing.ChannelCue(beam).Select(l=>new DraftSegment(transform.Point(l.Start),transform.Point(l.End)))),Segments(BeamDrawing.ChannelCue(changed)));
                });
            }
        }
        test("channel cue requires verified channel and does not change reference endpoints or width",()=>{
            Eq(0,BeamDrawing.ChannelCue(b with {DesignationEvidence=null}).Length);Eq(0,BeamDrawing.ChannelCue(b with {Section="W14x22",DesignationEvidence=ApprovedDesignations.Verify("W14x22","STEEL")}).Length);Eq(0,BeamDrawing.ChannelCue(b with {BeamDetail=new()}).Length);
            Eq(P(0,0),BeamWorkflows.DrawnSegment(b).Start);Eq(P(120,0),BeamWorkflows.DrawnSegment(b).End);Eq(new DraftSegment(P(0,1.5m),P(120,1.5m)),BeamDrawing.WidthLines(b)[0]);Eq(new Length(12),(b with {BeamDetail=new(Orientation:BeamOrientation.Top)}).DisplaySectionWidth);
        });
        test("symbol choice preserves manual quantity without inventing stud positions",()=>{
            var beam=b with {BeamDetail=new(Studs:12,StudSymbol:"S1"){StudGlyph=BeamStudGlyph.Tick}};Eq(12,BeamWorkflows.StudCount(beam));Eq(0,BeamWorkflows.VisibleStuds(beam).Count());Eq("S1",beam.BeamDetail!.StudSymbol);
        });
        test("beam assembly mirror applies channel cue orientation policy",()=>{
            var w=ProjectWorkspace.FromSample(p);var transform=new OrthogonalTransform(AssemblyTransform.MirrorHorizontal,P(0,0),P(0,900));
            var preview=w.PreviewAssemblyTransform([b.Id],transform,false,true,true);var mirrored=preview.Result.Supports.Single(s=>s.Id==b.Id);Eq(BeamOrientation.Far,mirrored.BeamDetail!.Orientation);
            Eq(Segments(BeamDrawing.ChannelCue(b).Select(l=>new DraftSegment(transform.Point(l.Start),transform.Point(l.End)))),Segments(BeamDrawing.ChannelCue(mirrored)));
        });
        test("symbol edit undo and project persistence retain schema 24 and old default",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var next=b with {BeamDetail=b.BeamDetail! with {StudGlyph=BeamStudGlyph.Tick,StudSymbolRadius=new(5)}};var preview=w.PreviewBeamProperties(w.Project,next);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(next.BeamDetail,w.Supports[0].BeamDetail);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
            var saved=ProjectStorage.Deserialize(before);Eq(24,saved.SchemaVersion);Eq(p.Supports[2].BeamDetail,saved.Supports[2].BeamDetail);Eq(false,JsonSerializer.Serialize(new BeamDetail()).Contains("StudGlyph"));
        });
        test("invalid stud glyph and radius reject without mutating project",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);
            foreach(var d in new[]{b.BeamDetail! with {StudGlyph=(BeamStudGlyph)99},b.BeamDetail! with {StudSymbolRadius=new(0)},b.BeamDetail! with {StudSymbolRadius=new(121)}})Throws(()=>w.PreviewBeamProperties(w.Project,b with {BeamDetail=d}));Eq(before,ProjectStorage.Serialize(w.Project));
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("native beam drawing uses selected circles crosses and cues "+version,()=>Folder(dir=>{
            var path=Path.Combine(dir,"beam.dwg");DwgExporter.Save(path,p,new("Beam study",null){Version=version,AllowDraft=true});var d=DwgReader.Read(path);Eq(9,d.ModelSpace.Entities.OfType<Circle>().Count(c=>c.Layer.Name=="BEAMS"));Eq(51,d.ModelSpace.Entities.OfType<Line>().Count(l=>l.Layer.Name=="BEAMS"));
        }));
    }
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"beam-symbols-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"beam-symbols.xlsx"),p,ExcelBomLayout.SampleSchedule);var reports=new Dictionary<string,DwgExportReport>();
        foreach(var version in Enum.GetValues<DwgFileVersion>()){var name="beam-symbols-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,new("Beam study",null){Version=version,AllowDraft=true});}
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static string Segments(IEnumerable<DraftSegment> segments)=>string.Join(";",segments.Select(l=>new[]{l.Start.ToString(),l.End.ToString()}.Order(StringComparer.Ordinal)).Select(x=>string.Join("|",x)).Order(StringComparer.Ordinal));
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"jd-v38-beam-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
