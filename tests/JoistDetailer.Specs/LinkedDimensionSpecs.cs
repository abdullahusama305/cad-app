using System.Collections.Immutable;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class LinkedDimensionSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        const string plan="Dimension tools";var horizontal=DraftPrimitives.Create(plan,AnnotationKind.DraftLine,P(0,0),P(200,0));var diagonal=DraftPrimitives.Create(plan,AnnotationKind.DraftLine,P(0,0),P(200,200));
        var wall=new SupportElement(Guid.NewGuid(),plan,"W1",SupportKind.ConcreteWall,P(0,-100),P(200,-100),"1",null,new(12),0);
        var beams=Enumerable.Range(0,7).Select(i=>new SupportElement(Guid.NewGuid(),plan,"B"+(i+1),SupportKind.Beam,P(i<5?i*36:144+(i-4)*48,-200),P(i<5?i*36:144+(i-4)*48,-150),"1","W14x22",null,0){DesignationEvidence=ApprovedDesignations.Verify("W14x22","STEEL")}).ToImmutableArray();
        var p=new ProjectSnapshot(1,"Linked dimension tools — synthetic",[]){Plans=[new(Guid.NewGuid(),plan,plan,"D1","")],Supports=[wall,..beams],Annotations=[horizontal,diagonal]};
        var angle=LinkedDimensions.Create(p,plan,AnnotationKind.AngularDimension,[new(horizontal.Id),new(diagonal.Id)],P(75,25));p=p with {Annotations=p.Annotations.Add(angle)};
        var thickness=LinkedDimensions.Create(p,plan,AnnotationKind.WallThicknessDimension,[new(wall.Id)],P(100,-100));
        var spacing=MemberDimensionChain.Create(p,plan,beams[0].Id,beams[^1].Id,P(0,-175),groupEqualSpacing:true);
        p=p with {Annotations=p.Annotations.Add(thickness).Add(spacing)};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("source spacing tool groups exact equal runs and retains true span measurements",()=>{var p=Demo();var a=p.Annotations[^1];var d=a.Geometry(p).Dimensions;Eq(2,d.Length);Eq("4 @ 3'-0\"",d[0].DisplayText);Eq(new Length(144),d[0].Measurement);Eq("2 @ 4'-0\"",d[1].DisplayText);Eq(new Length(96),d[1].Measurement);Eq(6,(a with {GroupEqualSpacing=false}).Geometry(p).Dimensions.Length);});
        test("equal spacing leaves unequal intervals individual and regroups on geometry edits",()=>{var p=Demo();var b=p.Supports[2];p=p with {Supports=p.Supports.Replace(b,b with {Start=P(37,-200),End=P(37,-150)})};var d=p.Annotations[^1].Geometry(p).Dimensions;Eq(4,d.Length);Eq("3'-1\"",d[0].DisplayText);Eq("2'-11\"",d[1].DisplayText);Eq("2 @ 3'-0\"",d[2].DisplayText);});
        test("equal spacing does not combine across different element types",()=>{var p=Demo();var b=p.Supports[3];p=p with {Supports=p.Supports.Replace(b,b with {Kind=SupportKind.ConcreteWall,Section=null,Thickness=new(8),DesignationEvidence=null})};p.Validate();Eq(5,p.Annotations[^1].Geometry(p).Dimensions.Length);});
        test("linked angle selects the actual acute and obtuse sectors",()=>{var p=Demo();var a=p.Annotations.Single(a=>a.Kind==AnnotationKind.AngularDimension);Eq("45.0000°",a.Geometry(p).Labels[0].Text);Eq("135.0000°",(a with {Start=P(-25,75)}).Geometry(p).Labels[0].Text);Eq("45.0000°",(a with {Start=P(-75,-25)}).Geometry(p).Labels[0].Text);Eq(P(0,0),a.Geometry(p).Arcs[0].Center);});
        test("linked angle updates when the referenced line changes and blocks parallel or missing references",()=>{var p=Demo();var line=p.Annotations[1];var a=p.Annotations[2];var changed=p with {Annotations=p.Annotations.Replace(line,line with {End=P(0,200)})};changed.Validate();Eq("90.0000°",a.Geometry(changed).Labels[0].Text);Throws(()=>(p with {Annotations=p.Annotations.Replace(line,line with {Start=P(0,10),End=P(200,10)})}).Validate());Throws(()=>(p with {Annotations=p.Annotations.Remove(line)}).Validate());});
        test("wall thickness dimension follows recorded thickness and station without altering the wall",()=>{var p=Demo();var a=p.Annotations.Single(a=>a.Kind==AnnotationKind.WallThicknessDimension);var d=a.Geometry(p).Dimensions.Single();Eq(P(100,-106),d.Start);Eq(P(100,-94),d.End);Eq(new Length(12),d.Measurement);var wall=p.Supports[0];var changed=p with {Supports=p.Supports.Replace(wall,wall with {Thickness=new(10)})};Eq(new Length(10),a.Geometry(changed).Dimensions.Single().Measurement);Eq(P(200,-106),(a with {Start=P(300,-100)}).Geometry(p).Dimensions.Single().Start);});
        test("linked wall thickness respects an arbitrary wall direction and rejects wrong references",()=>{var p=Demo();var a=p.Annotations.Single(a=>a.Kind==AnnotationKind.WallThicknessDimension);var wall=p.Supports[0];var changed=p with {Supports=p.Supports.Replace(wall,wall with {Start=P(0,0),End=P(100,100)})};var d=(a with {Start=P(50,50)}).Geometry(changed).Dimensions.Single();Near(12,JoistGeometry.Distance(d.Start,d.End).Inches);Throws(()=>LinkedDimensions.Create(p,"Dimension tools",AnnotationKind.WallThicknessDimension,[new(p.Supports[1].Id)],default));Throws(()=>(p with {Supports=p.Supports.Replace(wall,wall with {Thickness=null})}).Validate());});
        test("linked dimensions remain live through save copy plan and undo",()=>{var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var a=w.Project.Annotations[2];var preview=w.PreviewCanvasDetail(w.Project,a with {Start=P(-25,75)});Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq("135.0000°",w.Project.Annotations[2].Geometry(w.Project).Labels[0].Text);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));var copy=w.PreviewCopyPlan("Dimension tools","Copied").Result;var next=copy.Annotations.Single(a=>a.Plan=="Copied" && a.Kind==AnnotationKind.AngularDimension);Eq(false,next.DimensionLineReferences.Any(r=>a.DimensionLineReferences.Contains(r)));Eq("45.0000°",next.Geometry(copy).Labels[0].Text);Eq(ProjectStorage.Serialize(copy),ProjectStorage.Serialize(ProjectStorage.Deserialize(ProjectStorage.Serialize(copy))));});
        test("linked polyline segment references track the chosen segment",()=>{var p=Demo();var line=p.Annotations[0] with {DraftIntermediatePoints=[P(100,0)],End=P(100,100)};p=p with {Annotations=[line,p.Annotations[1]]};var a=LinkedDimensions.Create(p,"Dimension tools",AnnotationKind.AngularDimension,[new(line.Id,1),new(p.Annotations[1].Id)],P(110,120));Eq(P(100,100),a.Geometry(p).Arcs.Single().Center);Eq("45.0000°",a.Geometry(p).Labels.Single().Text);Throws(()=>LinkedDimensions.Resolve(p,"Dimension tools",new(line.Id,2)));});
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("linked angle wall and collapsed spacing export native drawing geometry "+version,()=>Temp(dir=>{var p=Demo();var path=Path.Combine(dir,"linked.dwg");DwgExporter.Save(path,p,new("Dimension tools",null){Version=version,AllowDraft=true});var doc=DwgReader.Read(path);Eq(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value.Contains("45.0000")));Eq(true,doc.ModelSpace.Entities.OfType<Arc>().Any(a=>Math.Abs(a.EndAngle-a.StartAngle-Math.PI/4)<.000001));Eq(true,doc.ModelSpace.Entities.OfType<DimensionLinear>().Any(d=>d.Text=="4 @ 3'-0\""));Eq(true,doc.ModelSpace.Entities.OfType<DimensionLinear>().Any(d=>Math.Abs(d.Measurement-12)<.000001));}));
    }
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"linked-dimensions-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"linked-dimensions.xlsx"),p);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var version in Enum.GetValues<DwgFileVersion>()){var name="linked-dimensions-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,new("Dimension tools",null){Version=version,AllowDraft=true});}
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),System.Text.Json.JsonSerializer.Serialize(reports,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Near(decimal a,decimal b){if(decimal.Abs(a-b)>.000002m)throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"linked-dim-spec-"+Guid.NewGuid());Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
