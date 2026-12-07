using JoistDetailer.Core;
using JoistDetailer.Workspace;
internal static class WallDetailSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var low=new DrawingPlan(Guid.NewGuid(),"Wall plan","Wall elevation study","W1",""){Elevation=new(0)};
        var high=new DrawingPlan(Guid.NewGuid(),"Roof","Roof datum","",""){Elevation=new(144)};
        var arc=new CircularArc(default,new(120),0,90);
        var wall=CurvedSupports.SetArc(new SupportElement(Guid.NewGuid(),low.Name,"W1",SupportKind.ConcreteWall,arc.Start,arc.End,"1",null,new(8),0),arc) with {WallDetail=new(TopLevelReference:new(high.Id,new(6)),BottomLevelReference:new(low.Id,new(-12)))};
        var p=new ProjectSnapshot(24,"Wall elevation study",[]){Plans=[low,high],Supports=[wall]};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var wall=p.Supports[0];
        test("wall elevation links track level edits and undo exactly",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);w.SetPlan(p.Plans[1] with {Elevation=new(156)});Eq(new Length(162),w.Supports[0].WallDetail!.Top(w.Project));Eq(new Length(-12),w.Supports[0].WallDetail!.Bottom(w.Project));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("wall elevations reject inverted bounds conflicting sources and missing levels",()=>{foreach(var bad in new[]{new WallDetail(new(0),new(10)),new WallDetail(new(0),TopLevelReference:new(p.Plans[1].Id,default)),new WallDetail(TopLevelReference:new(Guid.NewGuid(),default))})Throws(()=>(p with {Supports=[wall with {WallDetail=bad}]}).Validate());});
        test("wall level deletion and unknown elevation reject atomically",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewDeletePlan("Roof"));Throws(()=>w.SetPlan(p.Plans[1] with {Elevation=null}));Eq(before,ProjectStorage.Serialize(w.Project));});
        test("wall unknown elevations remain unknown and nonwall detail rejects",()=>{Eq(null,new WallDetail().Top(p));Throws(()=>(p with {Supports=[wall with {Kind=SupportKind.Beam}]}).Validate());});
        test("wall plan copy remaps local level and retains external roof datum",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Wall plan","Wall copy"));var d=w.Supports.Single(x=>x.PlanId=="Wall copy").WallDetail!;Eq(w.Project.Plans.Single(x=>x.Name=="Wall copy").Id,d.BottomLevelReference!.PlanId);Eq(p.Plans[1].Id,d.TopLevelReference!.PlanId);});
        test("wall drafts save and reopen retain exact arc and level fields",()=>{var draft=SupportDraft.From(wall).ToSupport(wall.Id);Eq(wall.Curve,draft.Curve);Eq(wall.WallDetail,draft.WallDetail);var reopen=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,reopen.SchemaVersion);Eq(wall.WallDetail,reopen.Supports[0].WallDetail);});
        test("wall linked elevation detachment preserves known values for crossproject paste",()=>{var detached=wall.WallDetail!.DetachLevels(p);Eq(new Length(150),detached.TopLevel);Eq(new Length(-12),detached.BottomLevel);Eq(null,detached.TopLevelReference);Eq(null,detached.BottomLevelReference);});
        test("wall arc conversion and return to line preserve recorded elevation fields",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(w.PreviewCurvedSupport(CurvedSupports.ToLine(wall)));Eq(null,w.Supports[0].Curve);Eq(wall.WallDetail,w.Supports[0].WallDetail);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected validation failure.");}
}
