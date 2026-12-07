using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;

internal static class VideoDraftingSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var p=TextBarSpecs.Demo();var joists=p.Joists.Select((j,i)=>j with {PieceMark=i<2?"J1":i<5?"J2":i==5?"TJ3":"J4"}).ToImmutableArray();
        p=p with {Joists=joists};var bar=p.Annotations[0] with {UsePieceMarkBars=true};bar=DesignationBars.MoveRun(p,bar,1,P(0,35));
        var s=p.ReferenceSystems[0];var x=s.Axes.First(a=>a.Family==GridAxisFamily.X);var y=s.Axes.First(a=>a.Family==GridAxisFamily.Y);
        var x2=x with {Id=Guid.NewGuid(),Name="X2",Coordinate=new(720)};var y2=y with {Id=Guid.NewGuid(),Name="Y2",Coordinate=new(360)};s=s with {Axes=s.Axes.Add(x2).Add(y2)};
        var d=new GridDimension(Guid.NewGuid(),s.Id,x.Id,x2.Id,new(-140),new(0)){LabelHeight=new(18),LabelRotationDegrees=90};
        var d2=new GridDimension(Guid.NewGuid(),s.Id,y.Id,y2.Id,new(-120),new(0)){LabelHeight=new(10),LabelRotationDegrees=30};
        p=p with {ReferenceSystems=p.ReferenceSystems.SetItem(0,s),GridDimensions=[d,d2],Annotations=p.Annotations.SetItem(0,bar)};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("video mark bars group adjacent piece marks and use source quantity format",()=>{var p=Demo();var g=p.Annotations[0].Geometry(p);Eq("2 - J1|3 - J2|TJ3|5 - J4",string.Join('|',g.Labels.Select(l=>l.Text)));Eq(3,g.Lines.Length);Eq(6,g.Triangles.Length);Eq(P(180,165),g.Lines[1].Start);});
        test("mark bar creation uses separate mode and never combines nonadjacent equal marks",()=>{var p=Demo();var j=p.Joists[5];p=p with {Joists=p.Joists.Replace(j,j with {PieceMark="J1"})};var a=MemberDimensionChain.Create(p,"Text and bars",p.Joists[0].Id,p.Joists[^1].Id,P(660,200),true,true);Eq("2 - J1|3 - J2|J1|5 - J4",string.Join('|',a.Geometry(p).Labels.Select(l=>l.Text)));});
        test("one moved run preserves other runs linked members and BOM and undo",()=>{var w=ProjectWorkspace.FromSample(Demo());var a=w.Project.Annotations[0];var old=a.Geometry(w.Project);var before=ProjectStorage.Serialize(w.Project);var bom=JsonSerializer.Serialize(w.Bom);var next=DesignationBars.MoveRun(w.Project,a,0,P(12,-20));w.ReplaceAnnotation(next);var g=next.Geometry(w.Project);Eq(P(72,110),g.Lines[0].Start);Eq(old.Lines[1],g.Lines[1]);Eq(old.Labels[3],g.Labels[3]);Eq(bom,JsonSerializer.Serialize(w.Bom));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("run offsets survive label split and do not merge manually separated runs",()=>{var p=Demo();var a=p.Annotations[0];var j=p.Joists[3];var q=p with {Joists=p.Joists.Replace(j,j with {PieceMark="J9"})};var runs=DesignationBars.Runs(q,a);Eq(6,runs.Length);Eq(P(0,35),runs[1].Offset);Eq(P(0,35),runs[2].Offset);Eq(P(0,35),runs[3].Offset);q=q with {Joists=q.Joists.Select(x=>x with {PieceMark="J1"}).ToImmutableArray()};Eq(3,DesignationBars.Runs(q,a).Length);});
        test("bar offsets remap member IDs and mirror as vectors",()=>{var p=Demo();var a=p.Annotations[0];var map=a.Members.ToDictionary(id=>id,_=>Guid.NewGuid());var remapped=DetailMarkup.Remap(a,map);Eq(map[a.GroupBarOffsets[0].MemberId],remapped.GroupBarOffsets[0].MemberId);var t=new OrthogonalTransform(AssemblyTransform.MirrorHorizontal,default,P(50,90));var mirrored=DetailMarkup.Transform(a,t);Eq(P(0,-35),mirrored.GroupBarOffsets[0].Offset);Eq(t.Point(a.Start),mirrored.Start);});
        test("copy plan retains independent bar positions with remapped references",()=>{var w=ProjectWorkspace.FromSample(Demo());w.ApplyDetailing(w.PreviewCopyPlan("Text and bars","Copy"));var a=w.Project.Annotations.First(x=>x.Plan=="Copy" && x.UsePieceMarkBars);Eq(3,a.GroupBarOffsets.Length);Eq(true,a.GroupBarOffsets.All(o=>a.Members.Contains(o.MemberId)));Eq(false,a.GroupBarOffsets.Any(o=>w.Project.Annotations[0].Members.Contains(o.MemberId)));});
        test("invalid bar positions reject duplicate foreign and incompatible entries",()=>{var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var a=w.Project.Annotations[0];Throws(()=>w.ReplaceAnnotation(a with {GroupBarOffsets=[new(Guid.NewGuid(),P(1,2))]}));Throws(()=>w.ReplaceAnnotation(a with {GroupBarOffsets=[a.GroupBarOffsets[0],a.GroupBarOffsets[0]]}));Throws(()=>w.ReplaceAnnotation(a with {UseNumericDepth=true}));Throws(()=>DesignationBars.MoveRun(w.Project,a,99,P(1,2)));Eq(before,ProjectStorage.Serialize(w.Project));});
        test("equidistance tool retains individual unequal interval labels from source",()=>{var p=Demo();var a=MemberDimensionChain.Create(p,"Text and bars",p.Joists[0].Id,p.Joists[3].Id,P(240,250));var middle=p.Joists[1];middle=JoistGeometry.Recalculate(middle with {Placement=new(new(p.Supports[0].Id,0){DistanceFromStart=new(121)},new(p.Supports[1].Id,0){DistanceFromStart=new(121)})},p.Supports);p=p with {Joists=p.Joists.SetItem(1,middle)};Eq("5'-1\"|4'-11\"|5'-0\"",string.Join('|',a.Geometry(p).Dimensions.Select(d=>d.DisplayText)));});
        test("grid label rotation and height preserve measurements and support atomic undo",()=>{var w=ProjectWorkspace.FromSample(Demo());var d=w.GridDimensions[0];var before=ProjectStorage.Serialize(w.Project);var measure=GridDimensionOperations.Measure(w.ReferenceSystems[0],d);w.ReplaceGridDimension(d with {LabelHeight=new(24),LabelRotationDegrees=-45,LabelOffset=new(30)});Eq(measure,GridDimensionOperations.Measure(w.ReferenceSystems[0],w.GridDimensions[0]));Eq(-45m,GridDimensionLabels.Rotation(w.ReferenceSystems[0],w.GridDimensions[0]));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("grid label explicit rotation follows rotated grids and is relative to readable direction",()=>{var p=Demo();var s=p.ReferenceSystems[0];var d=p.GridDimensions[0];var rotated=s with {Axes=s.Axes.Select(a=>a with {Transform=new(30,default)}).ToImmutableArray()};Near(120,(double)GridDimensionLabels.Rotation(rotated,d));Near(120,(double)GridDimensionLabels.Rotation(s,p.GridDimensions[1]));});
        test("grid label invalid text heights and rotations reject without mutation",()=>{var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var d=w.GridDimensions[0];foreach(var h in new[]{0m,.1m,121m})Throws(()=>w.ReplaceGridDimension(d with {LabelHeight=new(h)}));foreach(var r in new[]{-361m,361m})Throws(()=>w.ReplaceGridDimension(d with {LabelRotationDegrees=r}));Eq(before,ProjectStorage.Serialize(w.Project));});
        test("new video drafting fields round trip exactly",()=>{var p=Demo();var q=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(p.GridDimensions[0],q.GridDimensions[0]);Eq(true,q.Annotations[0].UsePieceMarkBars);Eq(string.Join('|',p.Annotations[0].GroupBarOffsets),string.Join('|',q.Annotations[0].GroupBarOffsets));Eq(string.Join('|',p.Annotations[0].Geometry(p).Labels),string.Join('|',q.Annotations[0].Geometry(q).Labels));});
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("native grid label style rotation and mark bars round trip "+version,()=>Folder(dir=>{
            var p=Demo();var file=Path.Combine(dir,"drafting.dwg");DwgExporter.Save(file,p,new("Text and bars",p.ReferenceSystems[0].Id){Version=version,AllowDraft=true});var doc=DwgReader.Read(file);var dimensions=doc.ModelSpace.Entities.OfType<DimensionLinear>().ToArray();Eq(2,dimensions.Length);var horizontal=dimensions.Single(d=>Math.Abs(d.Rotation)<1e-6);Near(18,horizontal.Style.TextHeight);Near(Math.PI/2,horizontal.TextRotation);var text=horizontal.Block.Entities.OfType<MText>().Single();Near(0,text.AlignmentPoint.X);Near(1,text.AlignmentPoint.Y);Near(18,text.Height);Eq(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value=="3 - J2"));
        }));
    }
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"video-drafting-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"video-drafting.xlsx"),p);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var version in Enum.GetValues<DwgFileVersion>()){var name="video-drafting-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,new("Text and bars",p.ReferenceSystems[0].Id){Version=version,AllowDraft=true});}
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
        File.WriteAllText(Path.Combine(directory,"geometry-manifest.json"),JsonSerializer.Serialize(new {Project=p.ProjectName,Dimensions=p.GridDimensions.Select(d=>new {d.Id,d.LabelHeight,d.LabelRotationDegrees,WorldRotation=GridDimensionLabels.Rotation(p.ReferenceSystems[0],d)}),Bar=p.Annotations[0].Geometry(p)},new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Folder(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"jd-v40-drafting-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Near(double a,double b){if(Math.Abs(a-b)>.000001)throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action a){try{a();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
