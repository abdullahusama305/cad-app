using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class ArbitraryAssemblySpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectSnapshot Fixture()
    {
        var p=DetailingSpecs.Fixture();
        p=p with {Joists=p.Joists.Select(j=>j with {Placement=j.Placement! with {
            Start=j.Placement.Start with {NormalOffset=new(2)},End=j.Placement.End with {NormalOffset=new(-2),DistanceFromStart=j.Placement.End.DistanceFromStart+new Length(12)}}}).ToImmutableArray()};
        p=JoistGeometry.Recalculate(p);
        var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewBridgingRows(p.Joists.Select(j=>j.Id),AnnotationKind.HorizontalBridging,BridgingPlane.Top,"LINK","Entered angle","1",1,new(120),new(120),2));
        var anchors=ImmutableArray.Create(new DrawingAnchor(p.Joists[0].Id,LabelAnchor.Start,default),new DrawingAnchor(p.Joists[1].Id,LabelAnchor.Start,P(0,10)));
        var dimension=new DrawingAnnotation(Guid.NewGuid(),"Demo",AnnotationKind.PointDimension,P(0,-40),default,"Projected 200 inches","",1,null,DetailMarkup.References(anchors)){DetailAnchors=anchors};
        w.AddAnnotation(dimension);return w.Project;
    }
    private static OrthogonalTransform Turn(decimal angle=31)=>new(AssemblyTransform.RotateArbitrary,P(23.125m,-45.5m),P(1500,200),angle);
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(Fixture());w.ApplyDetailing(w.PreviewAssemblyTransform([w.Project.Joists[0].Id],Turn(),true,true,true));
        return w.Project with {ProjectName="Arbitrary assembly rotation — synthetic",Plans=[new(Guid.NewGuid(),"Demo","31 degree connected assembly copy","A1","")]};
    }
    internal static void Run(Action<string,Action> test)
    {
        test("arbitrary transform uses a fixed pivot and six decimal coordinate boundary",()=>{var t=new OrthogonalTransform(AssemblyTransform.RotateArbitrary,P(12.125m,-3),default,30);Eq(t.Pivot,t.Point(t.Pivot));NearPoint(P(20.785254m,2),t.Point(P(22.125m,-3)));Eq(75m,t.Angle(45));Throws(()=>new OrthogonalTransform(AssemblyTransform.RotateArbitrary,default,default,361).Vector(default));});
        test("arbitrary assembly preview is cancellable and in place rotation retains station links with one undo",()=>
        {
            var w=ProjectWorkspace.FromSample(Fixture());var before=w.Project;var json=ProjectStorage.Serialize(before);var t=Turn();var preview=w.PreviewAssemblyTransform([before.Joists[0].Id],t,false,true,true);
            Eq(json,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);
            foreach(var old in before.Joists){var next=w.Project.Joists.Single(j=>j.Id==old.Id);Eq(old.Placement,next.Placement);Eq(old.Definition.Left,next.Definition.Left);Eq(old.Definition.Right,next.Definition.Right);var a=PlacementOperations.Resolve(old.Placement!,before.Supports,"Demo");var b=PlacementOperations.Resolve(next.Placement!,w.Supports,"Demo");NearPoint(t.Point(a.Start),b.Start);NearPoint(t.Point(a.End),b.End);Near(old.Definition.ReferenceLength.Inches,next.Definition.ReferenceLength.Inches);}
            foreach(var row in before.Annotations.Where(a=>a.IsLinkedBridging)){var next=w.Project.Annotations.Single(a=>a.Id==row.Id);Eq(true,row.BridgingStations.SequenceEqual(next.BridgingStations));var actual=LinkedBridging.Points(w.Project,next);foreach(var point in LinkedBridging.Points(before,row).Select(t.Point))Eq(true,actual.Any(a=>Close(a,point)));}
            var dimension=w.Project.Annotations.Single(a=>a.Kind==AnnotationKind.PointDimension);Eq(31m,dimension.LinearDimensionAngleDegrees);Near(200,dimension.Geometry(w.Project).Dimensions[0].Measurement.Inches);w.Undo();Eq(json,ProjectStorage.Serialize(w.Project));w.Redo();w.Project.Validate();Throws(()=>w.ApplyDetailing(preview));
        });
        test("arbitrary assembly copies remap member and dimension references without modifying originals",()=>{var p=Fixture();var w=ProjectWorkspace.FromSample(p);var next=w.PreviewAssemblyTransform([p.Joists[0].Id],Turn(-37),true,true,true).Result;Eq(true,p.Joists.All(next.Joists.Contains));Eq(true,p.Supports.All(next.Supports.Contains));var added=next.Joists.Skip(p.Joists.Length).ToArray();Eq(true,added.All(j=>j.IsTemporaryMark && !p.Supports.Any(s=>s.Id==j.Placement!.Start.SupportId)));var dimension=next.Annotations.Last(a=>a.Kind==AnnotationKind.PointDimension);Eq(true,dimension.Members.All(id=>added.Any(j=>j.Id==id)));Near(200,dimension.Geometry(next).Dimensions[0].Measurement.Inches);});
        test("rotated parallel bridging can place repeat and reverse rows at entered stations",()=>{var w=ProjectWorkspace.FromSample(Fixture());w.ApplyDetailing(w.PreviewAssemblyTransform([w.Project.Joists[0].Id],Turn(),false,true,true));var ids=w.Project.Joists.Select(j=>j.Id).ToArray();w.ApplyDetailing(w.PreviewReverseJoistEnds([ids[1]]));var preview=w.PreviewBridgingRows(ids,AnnotationKind.HorizontalBridging,BridgingPlane.Bottom,"NEW","Entered angle","1",1,new(160),new(80),2);w.ApplyDetailing(preview);var row=w.Project.Annotations.First(a=>a.Text=="NEW-1");Eq(new Length(160),row.BridgingStations[0]);Eq(2,LinkedBridging.Points(w.Project,row).Length);var j=w.Project.Joists[0];var line=PlacementOperations.Resolve(j.Placement!,w.Supports,j.PlanId);var unit=DimensionGeometry.Unit(line.Start,line.End);var offset=LinkedBridging.At(default,unit,new(10));var copy=w.CopyAnnotation(row.Id,offset);Near(170,copy.BridgingStations[0].Inches);Throws(()=>w.CopyAnnotation(row.Id,P(10,0)));});
        test("nonparallel and nontransverse linked bridging still reject rather than projecting away errors",()=>{var p=Fixture();var row=p.Annotations.First(a=>a.IsLinkedBridging);Throws(()=>(p with {Annotations=[row with {BridgingStations=row.BridgingStations.SetItem(1,row.BridgingStations[1]+new Length(.01m))}]}).Validate());var j=p.Joists[1];var changed=j with {Placement=j.Placement! with {End=j.Placement.End with {DistanceFromStart=j.Placement.End.DistanceFromStart+new Length(1)}}};Throws(()=>JoistGeometry.Recalculate(p with {Joists=p.Joists.Replace(j,changed)}).Validate());});
        test("projected point dimension keeps projection through arbitrary rotation and later mirror",()=>{var p=Fixture();var a=p.Annotations.Single(a=>a.Kind==AnnotationKind.PointDimension);var free=a with {Members=[],DetailAnchors=a.DetailAnchors.Select(x=>new DrawingAnchor(null,LabelAnchor.Start,x.Resolve(p,a.Plan))).ToImmutableArray()};var rotated=DetailMarkup.Transform(free,Turn(47));Near(200,rotated.Geometry(p).Dimensions[0].Measurement.Inches);var mirrored=DetailMarkup.Transform(rotated,new(AssemblyTransform.MirrorHorizontal,default,default));Near(200,mirrored.Geometry(p).Dimensions[0].Measurement.Inches);Eq(313m,mirrored.LinearDimensionAngleDegrees);Eq(true,JoistGeometry.Distance(rotated.DetailAnchors[0].Position,rotated.DetailAnchors[1].Position).Inches>200.2m);});
        test("arbitrary rotation still requires explicit connected closure and destination column intersections",()=>{var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewAssemblyTransform([w.Project.Joists[0].Id],Turn(),false,false,true));Eq(before,ProjectStorage.Serialize(w.Project));var columns=ProjectWorkspace.FromSample(DetailingSpecs.Demo());Throws(()=>columns.PreviewAssemblyTransform([columns.Project.Joists[0].Id],Turn(),false,true,true));});
        test("arbitrary assembly save reopen retains angles and editable linked rows",()=>{var p=Demo();var json=ProjectStorage.Serialize(p);Eq(json,ProjectStorage.Serialize(ProjectStorage.Deserialize(json)));});
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("arbitrary assembly native export retains projected measurements and bridging "+version,()=>Temp(dir=>{var p=Demo();var file=Path.Combine(dir,"assembly.dwg");DwgExporter.Save(file,p,new("Demo",null){Version=version,AllowDraft=true});var doc=DwgReader.Read(file);Eq(true,doc.ModelSpace.Entities.OfType<DimensionLinear>().Any(d=>Math.Abs(d.Measurement-200)<.00001));foreach(var a in p.Annotations.Where(a=>a.IsLinkedBridging))foreach(var line in a.Geometry(p).Lines)Eq(true,doc.ModelSpace.Entities.OfType<Line>().Any(l=>Math.Abs(l.StartPoint.X-(double)line.Start.X.Inches)<.00001 && Math.Abs(l.EndPoint.Y-(double)line.End.Y.Inches)<.00001));}));
    }
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var w=ProjectWorkspace.FromSample(Demo());w.ApplyMarks(w.PreviewMarks(new()));var p=w.Project;ProjectStorage.Save(Path.Combine(directory,"arbitrary-assembly-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"arbitrary-assembly.xlsx"),p);var reports=new Dictionary<string,DwgExportReport>();foreach(var version in Enum.GetValues<DwgFileVersion>())reports["arbitrary-assembly-"+version]=DwgExporter.Save(Path.Combine(directory,"arbitrary-assembly-"+version+".dwg"),p,new("Demo",null){Version=version,AllowDraft=true});File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static bool Close(PlanPoint a,PlanPoint b)=>decimal.Abs(a.X.Inches-b.X.Inches)<.00001m && decimal.Abs(a.Y.Inches-b.Y.Inches)<.00001m;
    private static void NearPoint(PlanPoint a,PlanPoint b){if(!Close(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Near(decimal a,decimal b){if(decimal.Abs(a-b)>.00001m)throw new Exception($"Expected {a}; got {b}");}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"arbitrary-assembly-"+Guid.NewGuid());Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
