using System.Collections.Immutable;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class DraftShapeSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var rectangle=DraftPrimitives.Create("Shapes",AnnotationKind.DraftRectangle,P(0,0),P(100,50));rectangle=DraftShapes.RotateRectangle(rectangle,30,DraftShapes.Center(rectangle));
        var ellipse=DraftShapes.Ellipse(DraftPrimitives.Create("Shapes",AnnotationKind.DraftEllipse,P(200,0),P(300,100)),P(250,50),new(50),new(30));
        var circle=DraftPrimitives.Create("Shapes",AnnotationKind.DraftEllipse,P(350,0),DraftShapes.CircleCorner(P(350,0),P(400,30)));
        var p=new ProjectSnapshot(1,"Rotated rectangle and ellipse editor — synthetic",[]){Plans=[new(Guid.NewGuid(),"Shapes","Drawing shapes","S1","")],Annotations=[rectangle,ellipse,circle]};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("rectangle rotation around center retains dimensions and center",()=>{var p=Demo();var a=p.Annotations[0];Eq(P(50,25),DraftShapes.Center(a));var lines=a.Geometry(p).Lines;Near(100,JoistGeometry.Distance(lines[0].Start,lines[0].End).Inches);Near(50,JoistGeometry.Distance(lines[1].Start,lines[1].End).Inches);Near(0,Dot(lines[0],lines[1]));Eq(new Length(0),a.Start.X);Eq(30m,a.DraftRotationDegrees);});
        test("rectangle rotation around a corner fixes that world corner",()=>{var a=DraftPrimitives.Create("Shapes",AnnotationKind.DraftRectangle,P(0,0),P(100,50));var next=DraftShapes.RotateRectangle(a,90,a.Start);var c=DraftShapes.RectangleCorners(next);Eq(P(0,0),c[0]);Eq(P(-50,100),c[2]);Eq(P(-25,50),DraftShapes.Center(next));});
        test("rotated rectangle corner grip keeps the opposite corner fixed",()=>{var a=Demo().Annotations[0];var corners=DraftShapes.RectangleCorners(a);var changed=DraftPrimitives.SetGrip(a,0,P(-20,-30));var next=DraftShapes.RectangleCorners(changed);Near(corners[2].X.Inches,next[2].X.Inches);Near(corners[2].Y.Inches,next[2].Y.Inches);Near(-20,next[0].X.Inches);Near(-30,next[0].Y.Inches);Eq(30m,changed.DraftRotationDegrees);});
        test("rotated rectangle orthogonal copy and mirrors preserve all world vertices",()=>{var a=Demo().Annotations[0];var corners=DraftShapes.RectangleCorners(a);foreach(var operation in Enum.GetValues<AssemblyTransform>()){var t=new OrthogonalTransform(operation,P(20,30),P(5,7));var next=DetailMarkup.Transform(a,t);var actual=DraftShapes.RectangleCorners(next);foreach(var expected in corners.Select(t.Point))Eq(true,actual.Any(c=>decimal.Abs((c.X-expected.X).Inches)<.000002m && decimal.Abs((c.Y-expected.Y).Inches)<.000002m));}});
        test("rectangle angular move retains id and one undo restores its orientation",()=>{var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var a=w.Project.Annotations[0];w.ApplyDetailing(w.PreviewAngularOffset(w.Project,new(a.Id,1,60,default,false)));var next=w.Project.Annotations.Single(x=>x.Id==a.Id);Eq(90m,next.DraftRotationDegrees);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("ellipse center and radii editing preserves exact dimensions",()=>{var a=Demo().Annotations[1];var next=DraftShapes.Ellipse(a,P(-100,200),new(20),new(35));Eq(P(-120,165),next.Start);Eq(P(-80,235),next.End);Eq(P(-100,200),next.Geometry(Demo()).Ellipses[0].Center);Throws(()=>DraftShapes.Ellipse(a,default,new(0),new(1)));});
        test("Shift circle uses equal signed corner spans in every quadrant",()=>{foreach(var cursor in new[]{P(10,20),P(-10,20),P(-10,-20),P(10,-20)}){var corner=DraftShapes.CircleCorner(default,cursor);Eq(20m,decimal.Abs(corner.X.Inches));Eq(20m,decimal.Abs(corner.Y.Inches));Eq(Math.Sign(cursor.X.Inches),Math.Sign(corner.X.Inches));Eq(Math.Sign(cursor.Y.Inches),Math.Sign(corner.Y.Inches));}});
        test("ellipse reference frame supports common rotated origin and rejects independently transformed axes",()=>{var x=new GridAxis(Guid.NewGuid(),"X1",GridAxisFamily.X,new(0),new(0),new(100),GridBubblePlacement.Both,GridAxisDisplayState.Visible){Transform=new(90,P(10,20))};var s=new ReferenceSystem(Guid.NewGuid(),"Rotated",new(100),new(50),[x]);var frame=DraftShapes.CoordinateFrame(s);Eq(P(-43,122),GridGeometry.Round(frame.Apply(P(2,3))));Eq(P(2,3),GridGeometry.Round(frame.Inverse(P(-43,122))));Throws(()=>DraftShapes.CoordinateFrame(s with {Axes=[x,x with {Id=Guid.NewGuid(),Name="X2",Transform=PlanTransform.Identity}]}));});
        test("shape orientation save reopen and preview cancellation preserve state",()=>{var p=Demo();var json=ProjectStorage.Serialize(p);Eq(json,ProjectStorage.Serialize(ProjectStorage.Deserialize(json)));var w=ProjectWorkspace.FromSample(p);_ = w.PreviewAngularOffset(w.Project,new(p.Annotations[0].Id,1,15,default));Eq(json,ProjectStorage.Serialize(w.Project));});
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("rotated rectangle and ellipse native export preserves geometry "+version,()=>Temp(dir=>{var p=Demo();var path=Path.Combine(dir,"shapes.dwg");DwgExporter.Save(path,p,new("Shapes",null){Version=version,AllowDraft=true});var doc=DwgReader.Read(path);var expected=p.Annotations[0].Geometry(p).Lines;foreach(var edge in expected)Eq(true,doc.ModelSpace.Entities.OfType<Line>().Any(l=>NearPoint(l.StartPoint,edge.Start)&&NearPoint(l.EndPoint,edge.End)));Eq(2,doc.ModelSpace.Entities.OfType<Ellipse>().Count());}));
    }
    internal static void WriteSamples(string directory){Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"draft-shapes-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"draft-shapes.xlsx"),p);var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["draft-shapes-"+v]=DwgExporter.Save(Path.Combine(directory,"draft-shapes-"+v+".dwg"),p,new("Shapes",null){Version=v,AllowDraft=true});File.WriteAllText(Path.Combine(directory,"export-reports.json"),System.Text.Json.JsonSerializer.Serialize(reports,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));}
    private static bool NearPoint(CSMath.XYZ a,PlanPoint b)=>Math.Abs(a.X-(double)b.X.Inches)<.000002 && Math.Abs(a.Y-(double)b.Y.Inches)<.000002;
    private static decimal Dot(DraftSegment a,DraftSegment b){var (x,y)=DimensionGeometry.Unit(a.Start,a.End);var (u,v)=DimensionGeometry.Unit(b.Start,b.End);return x*u+y*v;}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Near(decimal a,decimal b){if(decimal.Abs(a-b)>.000002m)throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"shape-spec-"+Guid.NewGuid());Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
