using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class BridgingOrientationSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static DrawingAnnotation Row(BridgingVerticalOrientation orientation)=>new(Guid.NewGuid(),"Beam study",AnnotationKind.CrossBridging,P(0,0),P(60,0),"V","Entered test material",1,null,[])
        {BridgingStyle=new(){TypeCode="001",VerticalOrientation=orientation,SymbolHalfHeight=new(10)}};
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo() with {ProjectName="H and V bridging symbols — synthetic drafting study"};p=p with {Supports=p.Supports.Select(s=>s with {BeamDetail=null}).ToImmutableArray()};
        var rows=new List<DrawingAnnotation>();
        for(var i=0;i<5;i++)
        {
            var row=Row((BridgingVerticalOrientation)i) with {Start=P(0,60+i*60),End=P(120,60+i*60),Text=i==0?"H1":"V"+i};
            if(i==0)row=row with {Kind=AnnotationKind.HorizontalBridging,BridgingPlane=BridgingPlane.Both,BridgingStyle=row.BridgingStyle! with {TypeCode="",SymbolPattern=BridgingSymbolPattern.H}};
            rows.Add(BridgingDrawing.Link(p,row));
        }
        p=p with {Annotations=rows.ToImmutableArray()};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();
        foreach(var orientation in Enum.GetValues<BridgingVerticalOrientation>().Where(o=>o!=BridgingVerticalOrientation.Regular))
        {
            var o=orientation;
            test("V corner symbol matches rail and diagonal endpoints "+o,()=>{
                var g=Row(o).Geometry(p);var top=o is BridgingVerticalOrientation.TopFalling or BridgingVerticalOrientation.TopRising;var falling=o is BridgingVerticalOrientation.TopFalling or BridgingVerticalOrientation.BottomFalling;
                Eq(2,g.Lines.Length);Eq(new DraftSegment(P(0,top?10:-10),P(60,top?10:-10)),g.Lines[0]);Eq(new DraftSegment(P(0,falling?10:-10),P(60,falling?-10:10)),g.Lines[1]);
            });
            foreach(var operation in Enum.GetValues<AssemblyTransform>())
            {
                var op=operation;
                test("oriented linked bridging follows assembly "+o+" / "+op,()=>{
                    var original=p with {Annotations=[p.Annotations[(int)o]]};var w=ProjectWorkspace.FromSample(original);var transform=new OrthogonalTransform(op,P(50,90),P(800,900));
                    var before=original.Annotations[0].Geometry(original).Lines.Select(l=>new DraftSegment(transform.Point(l.Start),transform.Point(l.End)));
                    var preview=w.PreviewAssemblyTransform([original.Joists[0].Id],transform,false,true,true);
                    Eq(Segments(before),Segments(preview.Result.Annotations[0].Geometry(preview.Result).Lines));
                });
            }
        }
        test("H linked bays share end legs and retain a solid center bar",()=>{
            var row=p.Annotations[0];var g=row.Geometry(p);Eq(5,g.Lines.Length);Eq(new DraftSegment(P(0,50),P(0,70)),g.Lines[0]);Eq(new DraftSegment(P(60,50),P(60,70)),g.Lines[1]);Eq(new DraftSegment(P(120,50),P(120,70)),g.Lines[2]);Eq(new DraftSegment(P(0,60),P(60,60)),g.Lines[3]);Eq("Continuous",BridgingDrawing.LineType(row));Eq("H",BridgingDrawing.PatternCode(row));
        });
        test("free H symbols work on vertical and angled rows",()=>{
            var row=p.Annotations[0] with {Members=[],BridgingStations=[],Start=P(0,0),End=P(0,60)};var g=row.Geometry(p);Eq(new DraftSegment(P(10,0),P(-10,0)),g.Lines[0]);Eq(3,g.Lines.Length);
            row=row with {End=P(30,40)};g=row.Geometry(p);Eq(new DraftSegment(P(8,-6),P(-8,6)),g.Lines[0]);Eq(new DraftSegment(P(0,0),P(30,40)),g.Lines[^1]);
        });
        test("V direction follows free pick order while linked end reversal preserves its symbol",()=>{
            var row=Row(BridgingVerticalOrientation.TopFalling) with {Start=P(60,0),End=P(0,0)};Eq(new DraftSegment(P(60,-10),P(0,-10)),row.Geometry(p).Lines[0]);
            var w=ProjectWorkspace.FromSample(p);var before=Segments(w.Project.Annotations[1].Geometry(w.Project).Lines);w.ApplyDetailing(w.PreviewReverseJoistEnds(w.Project.Joists.Select(j=>j.Id)));Eq(before,Segments(w.Project.Annotations[1].Geometry(w.Project).Lines));
        });
        test("linking a reverse picked V row preserves its directed corners",()=>{
            var row=Row(BridgingVerticalOrientation.TopFalling) with {Start=P(60,0),End=P(0,0)};var linked=BridgingDrawing.Link(p,row);Eq(p.Joists[1].Id,linked.Members[0]);Eq(Segments(row.Geometry(p).Lines),Segments(linked.Geometry(p).Lines));
        });
        test("standard X and horizontal symbols are backward compatible",()=>{
            var g=Row(BridgingVerticalOrientation.Regular).Geometry(p);Eq(2,g.Lines.Length);Eq(new DraftSegment(P(0,10),P(60,-10)),g.Lines[0]);Eq(new DraftSegment(P(0,-10),P(60,10)),g.Lines[1]);
            var row=p.Annotations[0] with {BridgingStyle=p.Annotations[0].BridgingStyle! with {SymbolPattern=BridgingSymbolPattern.Standard}};Eq(1,row.Geometry(p).Lines.Length);Eq("JD_BRIDGE_HORIZONTAL",BridgingDrawing.LineType(row));Eq("",BridgingDrawing.PatternCode(row));
        });
        test("H and V edit preview undo persistence and schema 24",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var old=p.Annotations[1];var next=old with {BridgingStyle=old.BridgingStyle! with {VerticalOrientation=BridgingVerticalOrientation.BottomFalling}};
            var preview=w.PreviewBridgingDrawing(w.Project,next);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(next.BridgingStyle,w.Project.Annotations[1].BridgingStyle);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
            var saved=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(24,saved.SchemaVersion);Eq(p.Annotations[4].BridgingStyle,saved.Annotations[4].BridgingStyle);
        });
        test("incompatible patterns invalid enums and chord planes reject atomically",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var h=p.Annotations[0];var v=p.Annotations[1];
            foreach(var row in new[]{h with {BridgingPlane=BridgingPlane.Top},h with {BridgingStyle=h.BridgingStyle! with {VerticalOrientation=BridgingVerticalOrientation.TopFalling}},v with {BridgingStyle=v.BridgingStyle! with {SymbolPattern=BridgingSymbolPattern.H}},v with {BridgingStyle=v.BridgingStyle! with {VerticalOrientation=(BridgingVerticalOrientation)99}}})Throws(()=>w.PreviewBridgingDrawing(w.Project,row));
            Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("opt-in piece identity distinguishes oriented symbols while legacy rows stay drawing only",()=>{
            var a=p.Annotations[1];var q=p with {Annotations=[a with {BridgingStyle=a.BridgingStyle! with {AffectsPieceMarks=true}}]};var r=q with {Annotations=[q.Annotations[0] with {BridgingStyle=q.Annotations[0].BridgingStyle! with {VerticalOrientation=BridgingVerticalOrientation.TopRising}}]};
            Eq(false,PieceIdentity.Signature(q.Joists[0],q)==PieceIdentity.Signature(r.Joists[0],r));Eq(PieceIdentity.Signature(p.Joists[0]),PieceIdentity.Signature(p.Joists[0],p));
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())
        test("native H and V symbols preserve editable line geometry "+version,()=>Folder(dir=>{
            var path=Path.Combine(dir,"orientations.dwg");DwgExporter.Save(path,p,new("Beam study",null){Version=version,AllowDraft=true});var d=DwgReader.Read(path);var lines=d.ModelSpace.Entities.OfType<Line>().Where(l=>l.Layer.Name=="BRIDGING").ToArray();Eq(21,lines.Length);Eq(true,lines.All(l=>l.LineType.Name=="Continuous"));
        }));
    }
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"bridging-orientations-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"bridging-orientations.xlsx"),p,ExcelBomLayout.SampleSchedule);var reports=new Dictionary<string,DwgExportReport>();
        foreach(var version in Enum.GetValues<DwgFileVersion>()){var name="bridging-orientations-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,new("Beam study",null){Version=version,AllowDraft=true});}
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static string Segments(IEnumerable<DraftSegment> segments)=>string.Join(";",segments.Select(l=>new[]{l.Start.ToString(),l.End.ToString()}.Order(StringComparer.Ordinal)).Select(x=>string.Join("|",x)).Order(StringComparer.Ordinal));
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"jd-v38-bridge-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
