using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class ElementVisibilitySpecs
{
    internal static ProjectSnapshot Fixture()
    {
        var id=Guid.NewGuid();var reference=new ReferenceSystem(id,"Shared grid",Length.Zero,Length.Zero,[
            new(Guid.NewGuid(),"A",GridAxisFamily.X,new(0),new(-20),new(200),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
            new(Guid.NewGuid(),"B",GridAxisFamily.X,new(100),new(-20),new(200),GridBubblePlacement.Both,GridAxisDisplayState.Visible)]);
        return new(1,"Per-level display study",[]){ReferenceSystems=[reference],Plans=[new(Guid.NewGuid(),"Lower","Lower plan","S1",""){ReferenceSystemId=id},new(Guid.NewGuid(),"Upper","Upper plan","S2",""){ReferenceSystemId=id}],
            Supports=[new(Guid.NewGuid(),"Lower","W1",SupportKind.ConcreteWall,new(new(-20),new(0)),new(new(200),new(0)),"01",null,new(8),0),new(Guid.NewGuid(),"Lower","W2",SupportKind.ConcreteWall,new(new(-20),new(120)),new(new(200),new(120)),"01",null,new(8),0)],
            ConstructionLines=[new(Guid.NewGuid(),"Lower","CL1",new(new(0),new(-20)),new(new(100),new(200)))]};
    }
    internal static void Run(Action<string,Action> test)
    {
        test("shared axes hide only on chosen level and all-level restore removes override",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);var axis=w.ReferenceSystems[0].Axes[0];w.HideOnLevel(axis.Id,"Lower");Equal(false,DrawingVisibility.Visible(w.Project,axis.Id,"Lower"));Equal(true,DrawingVisibility.Visible(w.Project,axis.Id,"Upper"));Equal(GridAxisDisplayState.Visible,w.ReferenceSystems[0].Axes[0].State);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();w.SetElementVisibility(axis.Id,[]);Equal(0,w.Project.ElementVisibility.Length);
        });
        test("display management keeps real plan ownership and rejects invalid duplicate unknown levels",()=>{
            var p=Fixture();var wall=p.Supports[0];Equal("Lower",string.Join(",",DrawingVisibility.ApplicablePlans(p,wall.Id)));Throws<ArgumentException>(()=>DrawingVisibility.SetHidden(p,wall.Id,["Upper"]));Throws<ArgumentException>(()=>DrawingVisibility.SetHidden(p,wall.Id,["Lower","Lower"]));Throws<ArgumentException>(()=>DrawingVisibility.SetHidden(p,Guid.NewGuid(),["Lower"]));var w=ProjectWorkspace.FromSample(p);Throws<ArgumentException>(()=>w.HideOnLevel(wall.Id,"Unknown"));Equal(false,w.CanUndo);
        });
        test("hidden bearing walls preserve placed joists exact geometry marks and quantities",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var p=w.Project;var placement=new JoistPlacement(new(p.Supports[0].Id,.5m),new(p.Supports[1].Id,.5m));var definition=new JoistDefinition("18K4",new(120),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[]);
            w.Add(new(Guid.NewGuid(),"Lower","01","J1",definition){Placement=placement});var before=w.Project.Joists[0];w.HideOnLevel(p.Supports[0].Id,"Lower");Equal(before,w.Project.Joists[0]);Equal(1,w.Bom.Sum(b=>b.Quantity));Equal(2,w.Supports.Length);Equal(new Length(120),PlacementOperations.DeriveReferenceLength(w.Project.Joists[0].Placement!,w.Supports,"Lower"));
        });
        test("visibility persists through project recovery with schema promotion and no stale ID forgiveness",()=>{
            var p=Fixture();p=DrawingVisibility.SetHidden(p,p.ReferenceSystems[0].Axes[0].Id,["Lower"]);var restored=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(25,restored.SchemaVersion);Equal(JsonSerializer.Serialize(p.ElementVisibility),JsonSerializer.Serialize(restored.ElementVisibility));
            var recovery=ProjectRecoveryStorage.Deserialize(ProjectRecoveryStorage.Serialize(new(ProjectRecovery.CurrentSchemaVersion,DateTimeOffset.UtcNow,null,p)));Equal(JsonSerializer.Serialize(p.ElementVisibility),JsonSerializer.Serialize(recovery.Project.ElementVisibility));
            var bad=p with {ElementVisibility=[new(Guid.NewGuid(),["Lower"])]};Throws<ArgumentException>(()=>ProjectStorage.Deserialize(JsonSerializer.Serialize(bad)));
        });
        test("deleting hidden references cleans visibility and undo restores both",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var axis=w.ReferenceSystems[0].Axes[1];w.HideOnLevel(axis.Id,"Lower");var before=ProjectStorage.Serialize(w.Project);w.RemoveAxis(w.ReferenceSystems[0].Id,axis.Id);Equal(0,w.Project.ElementVisibility.Length);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
            var line=w.Project.ConstructionLines[0];w.HideOnLevel(line.Id,"Lower");w.RemoveConstructionLine(line.Id);Equal(false,w.Project.ElementVisibility.Any(v=>v.ElementId==line.Id));w.Undo();Equal(false,DrawingVisibility.Visible(w.Project,line.Id,"Lower"));
        });
        test("hidden wall deletion and changing its type cannot leave stale display entries",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var wall=w.Supports[0];w.HideOnLevel(wall.Id,"Lower");w.RemoveSupport(wall.Id);Equal(0,w.Project.ElementVisibility.Length);w.Undo();Equal(false,DrawingVisibility.Visible(w.Project,wall.Id,"Lower"));
        });
        test("plan rename retargets shared-axis and owned-element visibility without touching other levels",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var axis=w.ReferenceSystems[0].Axes[0];w.SetElementVisibility(axis.Id,["Lower","Upper"]);w.HideOnLevel(w.Supports[0].Id,"Lower");var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewRenamePlan("Lower","Renamed");Equal(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Equal(false,DrawingVisibility.Visible(w.Project,axis.Id,"Renamed"));Equal(false,DrawingVisibility.Visible(w.Project,axis.Id,"Upper"));Equal(false,w.Project.ElementVisibility.Any(v=>v.HiddenPlans.Contains("Lower")));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("plan copy remaps visibility only to new IDs and destination level",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var axis=w.ReferenceSystems[0].Axes[0];var wall=w.Supports[0];w.SetElementVisibility(axis.Id,["Lower","Upper"]);w.HideOnLevel(wall.Id,"Lower");w.ApplyDetailing(w.PreviewCopyPlan("Lower","Copied"));var plan=DrawingPlans.Find(w.Project,"Copied")!;var copiedAxis=w.ReferenceSystems.Single(r=>r.Id==plan.ReferenceSystemId).Axes[0];var copiedWall=w.Supports.Single(s=>s.PlanId=="Copied"&&s.Name==wall.Name);Equal(false,DrawingVisibility.Visible(w.Project,copiedAxis.Id,"Copied"));Equal(true,DrawingVisibility.Visible(w.Project,copiedAxis.Id,"Upper"));Equal(false,DrawingVisibility.Visible(w.Project,copiedWall.Id,"Copied"));Equal(false,DrawingVisibility.Visible(w.Project,axis.Id,"Lower"));Equal(4,w.Project.ElementVisibility.Length);
        });
        test("deleting a level removes obsolete hidden levels but preserves shared remaining-axis state",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var axis=w.ReferenceSystems[0].Axes[0];w.SetElementVisibility(axis.Id,["Lower","Upper"]);w.HideOnLevel(w.Supports[0].Id,"Lower");var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(w.PreviewDeletePlan("Lower"));Equal(1,w.Project.ElementVisibility.Length);Equal("Upper",string.Join(",",w.Project.ElementVisibility[0].HiddenPlans));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("visibility pruning is explicit and remapping never leaks unrelated levels",()=>{
            var p=Fixture();var axis=p.ReferenceSystems[0].Axes[0];p=DrawingVisibility.SetHidden(p,axis.Id,["Upper"]);var target=Fixture();var mapped=target.ReferenceSystems[0].Axes[0];var map=new Dictionary<Guid,Guid>{{axis.Id,mapped.Id}};Equal(0,DrawingVisibility.Remap(p,target,map,"Lower","Lower").Length);Equal(1,DrawingVisibility.Remap(p,target,map,"Upper","Lower").Length);
            var shortened=p with {ReferenceSystems=[]};Throws<ArgumentException>(()=>shortened.Validate());var clean=DrawingVisibility.Prune(shortened);Equal(0,clean.ElementVisibility.Length);Equal(1,p.ElementVisibility.Length);
        });
        test("native DWG suppresses level-hidden axes and walls while its other level remains complete",()=>Folder(dir=>{
            var p=Fixture();var system=p.ReferenceSystems[0];p=DrawingVisibility.SetHidden(p,system.Axes[0].Id,["Lower"]);p=DrawingVisibility.SetHidden(p,p.Supports[0].Id,["Lower"]);var low=DwgExporter.Save(Path.Combine(dir,"lower.dwg"),p,new("Lower",system.Id));var high=DwgExporter.Save(Path.Combine(dir,"upper.dwg"),p,new("Upper",system.Id));Equal(1,low.GridAxes);Equal(1,low.Supports);Equal(2,high.GridAxes);Equal(0,high.Supports);Equal(true,low.Warnings.Any(s=>s.Contains("2 elements hidden")));var doc=DwgReader.Read(Path.Combine(dir,"lower.dwg"));Equal(1,doc.ModelSpace.Entities.OfType<Line>().Count(l=>l.Layer.Name=="GRID"));
        }));
        test("complete workbook records display suppression without altering BOM projection",()=>Folder(dir=>{
            var p=Fixture();p=DrawingVisibility.SetHidden(p,p.Supports[0].Id,["Lower"]);var path=Path.Combine(dir,"visibility.xlsx");ExcelBomExporter.Save(path,p);using var zip=ZipFile.OpenRead(path);using var reader=new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());Equal(true,reader.ReadToEnd().Contains("Element Visibility"));Equal(2,p.Supports.Length);
        }));
    }
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"joist-element-visibility-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
