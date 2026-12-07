using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class BeamSplitSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var plan=new DrawingPlan(Guid.NewGuid(),"Beam split","Beam split study","S1","");
        var columns=new[]{0m,120m,240m,360m}.Select((x,i)=>new SupportElement(Guid.NewGuid(),plan.Name,"C"+(i+1),SupportKind.Column,new(new(x),new(0)),new(new(x),new(0)),"1",null,null,0)).ToArray();
        var beam=new SupportElement(Guid.NewGuid(),plan.Name,"B1",SupportKind.Beam,columns[0].Start,columns[^1].Start,"1",null,null,0){StartColumn=new(columns[0].Id,default),EndColumn=new(columns[^1].Id,default),BeamDetail=new(LeftLevel:new(0),RightLevel:new(36)){StudLayout=new(new(24),new(0),new(0))}};
        var far=new SupportElement(Guid.NewGuid(),plan.Name,"B2",SupportKind.Beam,new(new(0),new(240)),new(new(360),new(240)),"1",null,null,0);
        var d=new JoistDefinition("18K4",new(238),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[]){DesignationEvidence=ApprovedDesignations.Verify("18K4","K")};
        var joists=new[]{60m,120m,180m,300m}.Select((at,i)=>new JoistInstance(Guid.NewGuid(),plan.Name,"1","P"+(i+1),d){IsTemporaryMark=true,Placement=new(new(beam.Id,0){DistanceFromStart=new(at),NormalOffset=new(2)},new(far.Id,0){DistanceFromStart=new(at)})}).ToImmutableArray();
        var dimension=new DrawingAnnotation(Guid.NewGuid(),plan.Name,AnnotationKind.PointDimension,new(new(0),new(-24)),default,"","",1,null,[beam.Id]){DetailAnchors=[new(beam.Id,LabelAnchor.Start,default),new(beam.Id,LabelAnchor.End,default)],DimensionDirection=DimensionDirection.Aligned};
        var p=new ProjectSnapshot(25,"Beam split study",joists){Plans=[plan],Supports=[..columns,beam,far],Annotations=[dimension]};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var beam=p.Supports.Single(x=>x.Name=="B1");
        test("split beam creates column-linked spans with unique names and conserved length",()=>{var parts=BeamSplitting.Segments(p,beam.Id);Eq(3,parts.Length);Eq(beam.Id,parts[0].Beam.Id);Eq("B1",parts[0].Beam.Name);Eq(3,parts.Select(x=>x.Beam.Name).Distinct().Count());Eq(360m,parts.Sum(x=>CurvedSupports.Length(x.Beam).Inches));Eq(p.Supports[1].Id,parts[0].Beam.EndColumn!.ColumnId);Eq(p.Supports[1].Id,parts[1].Beam.StartColumn!.ColumnId);});
        test("split beam remaps exact and boundary joist stations while retaining normal offsets",()=>{var w=ProjectWorkspace.FromSample(p);var before=p.Joists.Select(j=>PlacementOperations.Resolve(j.Placement!,p.Supports,j.PlanId)).ToArray();w.ApplyDetailing(w.PreviewSplitBeam(beam.Id));var after=w.Project.Joists.Select(j=>PlacementOperations.Resolve(j.Placement!,w.Supports,j.PlanId)).ToArray();Eq(true,before.SequenceEqual(after));Eq(beam.Id,w.Project.Joists[1].Placement!.Start.SupportId);Eq(new Length(120),w.Project.Joists[1].Placement!.Start.DistanceFromStart);Eq(true,w.Project.Joists.All(j=>j.Placement!.Start.NormalOffset==new Length(2)));});
        test("split beam calculated stud positions partition exactly without duplicates",()=>{var old=BeamWorkflows.Studs(beam).Select(x=>x.Position).ToArray();var parts=BeamSplitting.Segments(p,beam.Id);var next=parts.SelectMany(x=>BeamWorkflows.Studs(x.Beam)).Select(x=>x.Position).ToArray();Eq(true,old.SequenceEqual(next));Eq(old.Length,next.Distinct().Count());});
        test("split beam interpolates recorded endpoint levels and retains unknowns",()=>{var parts=BeamSplitting.Segments(p,beam.Id);Eq(new Length(12),parts[0].Beam.BeamDetail!.RightLevel);Eq(new Length(12),parts[1].Beam.BeamDetail!.LeftLevel);Eq(new Length(24),parts[1].Beam.BeamDetail!.RightLevel);var unknown=beam with {BeamDetail=new(LeftLevel:new(0))};var other=BeamSplitting.Segments(p with {Supports=p.Supports.Replace(beam,unknown)},beam.Id);Eq(null,other[0].Beam.BeamDetail!.RightLevel);});
        test("split beam preview undo redo and linked dimensions preserve whole-span geometry",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var old=p.Annotations[0].Geometry(p).Dimensions[0].Measurement;var preview=w.PreviewSplitBeam(beam.Id);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(old,w.Project.Annotations[0].Geometry(w.Project).Dimensions[0].Measurement);Eq(2,w.Project.Annotations[0].Members.Length);Throws(()=>w.ApplyDetailing(preview));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(8,w.Supports.Length);});
        test("split beam rejects manual stud allocation curved members and absent cut columns",()=>{foreach(var bad in new[]{beam with {BeamDetail=new(Studs:8)},beam with {StartColumn=null},CurvedSupports.ConvertThrough(beam,new(new(180),new(30)))})Throws(()=>BeamSplitting.Segments(p with {Supports=p.Supports.Replace(beam,bad)},beam.Id));Throws(()=>BeamSplitting.Segments(p with {Supports=p.Supports.RemoveAt(2).RemoveAt(1)},beam.Id));});
        test("split beam reversed axis preserves ordered cuts and geometry",()=>{var reversed=beam with {Start=beam.End,End=beam.Start,StartColumn=beam.EndColumn,EndColumn=beam.StartColumn};var parts=BeamSplitting.Segments(p with {Supports=p.Supports.Replace(beam,reversed)},beam.Id);Eq(new Length(240),parts[0].Beam.End.X);Eq(new Length(120),parts[1].Beam.End.X);Eq(new Length(0),parts[2].Beam.End.X);});
        test("split beam retains spacing dimension reference without duplicate stations",()=>{var spacing=MemberDimensionChain.Create(p,beam.PlanId,beam.Id,p.Supports.Single(x=>x.Name=="B2").Id,new(new(-24),new(0)));var source=p with {Annotations=p.Annotations.Add(spacing)};var w=ProjectWorkspace.FromSample(source);var before=spacing.Geometry(source).Dimensions[0].Measurement;w.ApplyDetailing(w.PreviewSplitBeam(beam.Id));var after=w.Project.Annotations.Single(a=>a.Id==spacing.Id);Eq(2,after.Members.Length);Eq(before,after.Geometry(w.Project).Dimensions[0].Measurement);});
        test("split beam save reopen retains new bearings dimensions and exact lengths",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewSplitBeam(beam.Id));var json=ProjectStorage.Serialize(w.Project);var reopened=ProjectStorage.Deserialize(json);Eq(json,ProjectStorage.Serialize(reopened));Eq(4,reopened.Joists.Length);Eq(360m,reopened.Supports.Where(s=>s.Kind==SupportKind.Beam && s.Name!="B2").Sum(s=>CurvedSupports.Length(s).Inches));});
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var w=ProjectWorkspace.FromSample(Demo());w.ApplyDetailing(w.PreviewSplitBeam(w.Supports.Single(x=>x.Name=="B1").Id));w.ApplyMarks(w.PreviewMarks(new()));var p=w.Project;ProjectStorage.Save(Path.Combine(folder,"split-beam.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"split-beam.xlsx"),p,ExcelBomLayout.SampleSchedule);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var version in Enum.GetValues<DwgFileVersion>()){var name="split-beam-"+version;reports[name]=DwgExporter.Save(Path.Combine(folder,name+".dwg"),p,new("Beam split",null){Version=version,AllowDraft=true});}File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
}
