using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class AxisLevelDisplaySpecs
{
    internal static ProjectSnapshot Demo()
    {
        var p=ElementVisibilitySpecs.Fixture();var a=p.ReferenceSystems[0].Axes[0];
        return AxisLevelDisplays.Set(p,new(a.Id,"Lower",new(-50),new(250),new(new(-12),new(6)),new(new(18),new(12))));
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var axis=p.ReferenceSystems[0].Axes[0];var row=p.AxisLevelDisplays[0];
        test("axis level display changes only the requested plan's extents and bubbles",()=>{var lower=AxisLevelDisplays.ForPlan(p,axis,"Lower");var upper=AxisLevelDisplays.ForPlan(p,axis,"Upper");Eq(new Length(-50),lower.Start);Eq(new Length(250),lower.End);Eq(new PlanPoint(new(-12),new(6)),lower.StartBubbleOffset);Eq(axis,upper);Eq(new Length(-20),axis.Start);});
        test("axis level display preserves actual structural grid intersections",()=>{var cross=new GridAxis(Guid.NewGuid(),"1",GridAxisFamily.Y,new(100),new(-100),new(300),GridBubblePlacement.Both,GridAxisDisplayState.Visible);var before=GridGeometry.Intersections(axis,cross,false);var w=ProjectWorkspace.FromSample(p);w.SetAxisLevelDisplay(row with {Start=new(-999),End=new(999)});var after=GridGeometry.Intersections(w.ReferenceSystems[0].Axes[0],cross,false);Eq(true,before.SequenceEqual(after));Eq(axis,w.ReferenceSystems[0].Axes[0]);});
        test("axis level edits replace one override and undo redo exactly",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);w.SetAxisLevelDisplay(row with {Start=new(-70)});Eq(1,w.Project.AxisLevelDisplays.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(new Length(-70),w.Project.AxisLevelDisplays[0].Start);w.ResetAxisLevelDisplay(axis.Id,"Lower");Eq(axis,AxisLevelDisplays.ForPlan(w.Project,axis,"Lower"));});
        test("axis null override fields inherit later base presentation changes",()=>{var minimal=AxisLevelDisplays.Set(p,row with {Start=null,End=null,StartBubbleOffset=null,EndBubbleOffset=null});var changed=axis with {Start=new(-30),EndBubbleOffset=new(new(2),new(3))};Eq(changed,AxisLevelDisplays.ForPlan(minimal,changed,"Lower"));});
        test("axis invalid extents missing levels duplicate rows and missing axes reject",()=>{foreach(var bad in new[]{row with {Start=new(300),End=new(20)},row with {Plan="Missing"},row with {AxisId=Guid.NewGuid()}})Throws(()=>AxisLevelDisplays.Set(p,bad));Throws(()=>(p with {AxisLevelDisplays=[row,row]}).Validate());});
        test("axis display strict deserialization does not forgive stale rows",()=>{var bad=p with {AxisLevelDisplays=[row with {AxisId=Guid.NewGuid()}]};Throws(()=>ProjectStorage.Deserialize(JsonSerializer.Serialize(bad)));Eq(1,p.AxisLevelDisplays.Length);});
        test("axis level save and recovery retain exact overrides and promote schema",()=>{var json=ProjectStorage.Serialize(p);var reopen=ProjectStorage.Deserialize(json);Eq(25,reopen.SchemaVersion);Eq(JsonSerializer.Serialize(p.AxisLevelDisplays),JsonSerializer.Serialize(reopen.AxisLevelDisplays));var recovery=new ProjectRecovery(ProjectRecovery.CurrentSchemaVersion,DateTimeOffset.UtcNow,null,p);var restored=ProjectRecoveryStorage.Deserialize(ProjectRecoveryStorage.Serialize(recovery));Eq(JsonSerializer.Serialize(p.AxisLevelDisplays),JsonSerializer.Serialize(restored.Project.AxisLevelDisplays));});
        test("axis level rename retargets overrides and undo restores source names",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(w.PreviewRenamePlan("Lower","Renamed"));Eq("Renamed",w.Project.AxisLevelDisplays[0].Plan);Eq(new Length(-50),AxisLevelDisplays.ForPlan(w.Project,axis,"Renamed").Start);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("axis plan copy remaps only copied axes and destination level",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Lower","Copy"));var plan=w.Project.Plans.Single(x=>x.Name=="Copy");var copied=w.ReferenceSystems.Single(s=>s.Id==plan.ReferenceSystemId).Axes[0];Eq(2,w.Project.AxisLevelDisplays.Length);Eq(new Length(-50),AxisLevelDisplays.ForPlan(w.Project,copied,"Copy").Start);Eq(copied,AxisLevelDisplays.ForPlan(w.Project,copied,"Upper"));Eq(axis.Id,w.Project.AxisLevelDisplays.Single(x=>x.Plan=="Lower").AxisId);});
        test("axis deletion and plan deletion prune only affected overrides",()=>{var w=ProjectWorkspace.FromSample(p);w.SetAxisLevelDisplay(row with {Plan="Upper",Start=new(-75)});w.ApplyDetailing(w.PreviewDeletePlan("Lower"));Eq(1,w.Project.AxisLevelDisplays.Length);Eq("Upper",w.Project.AxisLevelDisplays[0].Plan);w.RemoveAxis(p.ReferenceSystems[0].Id,axis.Id);Eq(0,w.Project.AxisLevelDisplays.Length);w.Undo();Eq(1,w.Project.AxisLevelDisplays.Length);});
        test("arched axis permits per-level bubbles but rejects chord-like extents",()=>{var arc=new CircularArc(default,new(100),0,90);var curved=axis with {Curve=arc,Coordinate=Length.Zero,Start=Length.Zero,End=arc.Length};var source=p with {AxisLevelDisplays=[],ReferenceSystems=[p.ReferenceSystems[0] with {Axes=[curved]}]};var bubbles=new AxisLevelDisplay(axis.Id,"Lower",null,null,new(new(5),new(8)),null);var next=AxisLevelDisplays.Set(source,bubbles);Eq(arc,AxisLevelDisplays.ForPlan(next,curved,"Lower").Curve);Throws(()=>AxisLevelDisplays.Set(next,bubbles with {Start=new(0)}));});
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("native DWG uses selected level axis extents and bubbles "+version,()=>Folder(folder=>
        {
            foreach(var plan in new[]{"Lower","Upper"})
            {
                var path=Path.Combine(folder,plan+".dwg");DwgExporter.Save(path,p,new(plan,p.ReferenceSystems[0].Id){Version=version});var doc=DwgReader.Read(path);var displayed=AxisLevelDisplays.ForPlan(p,axis,plan);var ends=GridGeometry.Ends(displayed);var center=GridPresentationOperations.BubbleCenter(displayed,false);
                Eq(true,doc.ModelSpace.Entities.OfType<Line>().Where(x=>x.Layer.Name=="GRID").Any(x=>Near(x.StartPoint.X,ends.Start.X.Inches)&&Near(x.StartPoint.Y,ends.Start.Y.Inches)&&Near(x.EndPoint.X,ends.End.X.Inches)&&Near(x.EndPoint.Y,ends.End.Y.Inches)));
                Eq(true,doc.ModelSpace.Entities.OfType<Circle>().Any(x=>Near(x.Center.X,center.X.Inches)&&Near(x.Center.Y,center.Y.Inches)));
            }
        }));
    }
    private static bool Near(double actual,decimal expected)=>Math.Abs(actual-(double)expected)<.0001;
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"axis-level-spec-"+Guid.NewGuid());Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
}
