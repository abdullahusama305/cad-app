using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class SupportElevationSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var bottom=new DrawingPlan(Guid.NewGuid(),"Foundation","Foundation","F1",""){Elevation=new(-24)};var roof=new DrawingPlan(Guid.NewGuid(),"Roof","Roof","R1",""){Elevation=new(144)};
        var column=new SupportElement(Guid.NewGuid(),"Roof","C1",SupportKind.Column,P(0,0),P(0,0),"01","W14x22",null,45){DesignationEvidence=ApprovedDesignations.Verify("W14x22","STEEL"),ColumnDetail=new(null,null,new(roof.Id,new(12)),new(bottom.Id,new(-6)))};
        var wall=new SupportElement(Guid.NewGuid(),"Roof","CW1",SupportKind.ConcreteWall,P(0,120),P(240,120),"01",null,new(8),0){WallDetail=new(null,null,new(roof.Id,new(0)),new(bottom.Id,new(0))){IndependentTopEnds=true,RightTopLevelReference=new(roof.Id,new(24))}};
        var p=new ProjectSnapshot(25,"Recorded column and wall elevations",[]){Plans=[bottom,roof],Supports=[column,wall],ConstructionLines=[new(Guid.NewGuid(),"Roof","X0",P(0,-60),P(0,60)),new(Guid.NewGuid(),"Roof","X12",P(12,-60),P(12,60)),new(Guid.NewGuid(),"Roof","Y0",P(-60,0),P(300,0))]};
        return p with {Supports=p.Supports.Replace(column,column with {Intersection=DraftingReferences.At(p,"Roof",column.Start)})};
    }
    internal static void Run(Action<string,Action> test)
    {
        test("column and wall elevations retain independent entered level offsets and unknowns",()=>
        {var p=Demo();p.Validate();Eq(new Length(156),p.Supports[0].ColumnDetail!.Top(p));Eq(new Length(-30),p.Supports[0].ColumnDetail!.Bottom(p));var wall=p.Supports[1].WallDetail!;Eq(new Length(144),wall.Top(p));Eq(new Length(168),wall.Top(p,true));Eq(new Length(-24),wall.Bottom(p));Eq<Length?>(null,(wall with {RightTopLevelReference=null}).Top(p,true));});
        test("linked support elevations follow plan datum changes while plan geometry remains fixed",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);w.SetPlan(p.Plans[1] with {Elevation=new(180)});Eq(new Length(192),w.Supports[0].ColumnDetail!.Top(w.Project));Eq(new Length(204),w.Supports[1].WallDetail!.Top(w.Project,true));Eq(p.Supports[1].Start,w.Supports[1].Start);w.Undo();Eq(ProjectStorage.Serialize(p),ProjectStorage.Serialize(w.Project));});
        test("support elevation inversions conflicting references and missing levels reject atomically",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(p);Throws(()=>w.SetPlan(p.Plans[1] with {Elevation=new(-100)}));var c=p.Supports[0];Throws(()=>w.ReplaceSupport(c with {ColumnDetail=c.ColumnDetail! with {TopLevel=new(200)}}));var wall=p.Supports[1];Throws(()=>w.ReplaceSupport(wall with {WallDetail=wall.WallDetail! with {RightTopLevelReference=new(Guid.NewGuid(),default)}}));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);});
        test("attached column level edits lock while geometry and linked plan elevation remain editable",()=>
        {var p=Demo();var c=p.Supports[0];var beam=new SupportElement(Guid.NewGuid(),"Roof","B1",SupportKind.Beam,c.Start,P(240,0),"01",null,null,0){StartColumn=new(c.Id,default)};p=p with {Supports=p.Supports.Add(beam)};var w=ProjectWorkspace.FromSample(p);Throws(()=>w.ReplaceSupport(c with {ColumnDetail=new(new(200),new(0))}));w.ReplaceSupport(c with {Start=P(12,0),End=P(12,0),Intersection=DraftingReferences.At(w.Project,c.PlanId,P(12,0))});Eq(P(12,0),w.Supports.Single(s=>s.Id==beam.Id).Start);w.SetPlan(p.Plans[1] with {Elevation=new(180)});Eq(new Length(192),w.Supports.Single(s=>s.Id==c.Id).ColumnDetail!.Top(w.Project));});
        test("attached wall level mutation rejects without blocking drafting thickness edits",()=>
        {var p=BeamWorkflowSpecs.Demo();var s=p.Supports[0];var wall=s with {Kind=SupportKind.ConcreteWall,Section=null,DesignationEvidence=null,Thickness=new(8),BeamDetail=null,WallDetail=new(new(144),new(0))};p=p with {Supports=p.Supports.Replace(s,wall)};p.Validate();var w=ProjectWorkspace.FromSample(p);Throws(()=>w.ReplaceSupport(wall with {WallDetail=wall.WallDetail! with {TopLevel=new(150)}}));w.ReplaceSupport(wall with {Thickness=new(10)});Eq(new Length(10),w.Supports[0].Thickness);});
        test("support elevation plan copy remaps own level and preserves external foundation",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var q=w.PreviewCopyPlan("Roof","Copied Roof").Result;var plan=q.Plans.Single(x=>x.Name=="Copied Roof");var c=q.Supports.Single(s=>s.PlanId==plan.Name && s.Kind==SupportKind.Column);var wall=q.Supports.Single(s=>s.PlanId==plan.Name && s.Kind==SupportKind.ConcreteWall);Eq(plan.Id,c.ColumnDetail!.TopLevelReference!.PlanId);Eq(p.Plans[0].Id,c.ColumnDetail.BottomLevelReference!.PlanId);Eq(plan.Id,wall.WallDetail!.RightTopLevelReference!.PlanId);});
        test("support elevation clipboard freezes resolved values without importing source levels",()=>
        {var p=Demo();var packet=SelectionClipboard.Capture(p,p.Supports.Select(s=>s.Id),"Roof");var w=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Target",[]));var q=w.PreviewClipboardPaste(packet,"Copied",P(1000,0)).Result;var c=q.Supports.Single(s=>s.Kind==SupportKind.Column);var wall=q.Supports.Single(s=>s.Kind==SupportKind.ConcreteWall);Eq<BeamLevelReference?>(null,c.ColumnDetail!.TopLevelReference);Eq(new Length(156),c.ColumnDetail.Top(q));Eq<BeamLevelReference?>(null,wall.WallDetail!.RightTopLevelReference);Eq(new Length(168),wall.WallDetail.Top(q,true));Eq(false,q.Plans.Any(x=>x.Name=="Foundation"));});
        test("support elevation exact storage and editable support draft retain all fields",()=>
        {var p=Demo();var q=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,q.SchemaVersion);Eq(p.Supports[0].ColumnDetail,q.Supports[0].ColumnDetail);Eq(p.Supports[1].WallDetail,q.Supports[1].WallDetail);Eq(p.Supports[0].ColumnDetail,SupportDraft.From(p.Supports[0]).ToSupport(p.Supports[0].Id).ColumnDetail);});
    }
    internal static void WriteSamples(string folder)
    {Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"support-elevation-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"support-elevation-demo.xlsx"),p);var report=DwgExporter.Save(Path.Combine(folder,"support-elevation-demo.dwg"),p,new("Roof",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"support-elevation-demo",report}},new JsonSerializerOptions{WriteIndented=true}));}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
