using JoistDetailer.Core;
using JoistDetailer.Workspace;
internal static class TieJoistPreferencesSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var x=new GridAxis(Guid.NewGuid(),"A",GridAxisFamily.X,new(0),new(-20),new(380),GridBubblePlacement.Both,GridAxisDisplayState.Visible);
        var y1=new GridAxis(Guid.NewGuid(),"1",GridAxisFamily.Y,new(0),new(-140),new(140),GridBubblePlacement.Both,GridAxisDisplayState.Visible);
        var y2=y1 with {Id=Guid.NewGuid(),Name="2",Coordinate=new(360)};
        var reference=new ReferenceSystem(Guid.NewGuid(),"Tie support grid",Length.Zero,Length.Zero,[x,y1,y2]);
        var plan=new DrawingPlan(Guid.NewGuid(),"Roof","Tie study","T1",""){ReferenceSystemId=reference.Id};
        SupportElement Column(string name,decimal y)=>new(Guid.NewGuid(),plan.Name,name,SupportKind.Column,new(new(0),new(y)),new(new(0),new(y)),"1",null,null,0);
        var c1=Column("C1",0) with {Intersection=new(x.Id,y1.Id)};var c2=Column("C2",360) with {Intersection=new(x.Id,y2.Id)};
        SupportElement Girder(string name,SupportElement c,decimal x)=>new(Guid.NewGuid(),plan.Name,name,SupportKind.JoistGirder,c.Start,new(new(x),c.Start.Y),"1",null,null,0){StartColumn=new(c.Id,default)};
        var left1=Girder("GL1",c1,-120);var right1=Girder("GR1",c1,120);var left2=Girder("GL2",c2,-120);var right2=Girder("GR2",c2,120);
        var d=new JoistDefinition("24K10",new(360),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[]){DesignationEvidence=ApprovedDesignations.Verify("24K10","K")};
        var j=new JoistInstance(Guid.NewGuid(),plan.Name,"1","P1",d){IsTieJoist=true,IsTemporaryMark=true,Placement=new(new(c1.Id,0),new(c2.Id,0))};
        var p=new ProjectSnapshot(24,"Tie preferences study",[j]){Plans=[plan],ReferenceSystems=[reference],Supports=[c1,c2,left1,right1,left2,right2],TieJoistPreferences=new(TieJoistBearing.LeftGirder,[plan.Id])};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var j=p.Joists[0];
        test("tie left side resolves exactly one column-linked girder at each end",()=>{var next=TieJoists.Apply(p,j);Eq(p.Supports[2].Id,next.Placement!.Start.SupportId);Eq(p.Supports[4].Id,next.Placement.End.SupportId);Eq(j.Definition.ReferenceLength,next.Definition.ReferenceLength);});
        test("tie right side and directed reversal select opposite physical side",()=>{var right=TieJoists.Apply(p with {TieJoistPreferences=p.TieJoistPreferences! with {Bearing=TieJoistBearing.RightGirder}},j);Eq(p.Supports[3].Id,right.Placement!.Start.SupportId);var reversed=TieJoists.Apply(p,j with {Placement=new(j.Placement!.End,j.Placement.Start)});Eq(p.Supports[5].Id,reversed.Placement!.Start.SupportId);});
        test("tie column mode returns girder endpoints to recorded parent columns",()=>{var girder=TieJoists.Apply(p,j);var columns=TieJoists.Apply(p with {TieJoistPreferences=p.TieJoistPreferences! with {Bearing=TieJoistBearing.Column}},girder);Eq(j.Placement,columns.Placement);});
        test("tie ordinary joists excluded levels and missing preferences stay exact",()=>{Eq(j with {IsTieJoist=false},TieJoists.Apply(p,j with {IsTieJoist=false}));Eq(j,TieJoists.Apply(p with {TieJoistPreferences=null},j));Eq(j,TieJoists.Apply(p with {TieJoistPreferences=p.TieJoistPreferences! with {PlanIds=[]}},j));});
        test("tie ambiguous and missing left girders reject without mutation",()=>{foreach(var supports in new[]{p.Supports.RemoveAt(2),p.Supports.Add(p.Supports[2] with {Id=Guid.NewGuid(),Name="Other left",End=new(new(-240),new(0))})}){var source=p with {Supports=supports};var w=ProjectWorkspace.FromSample(source);var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewTieJoistPreferences([j.Id]));Eq(before,ProjectStorage.Serialize(w.Project));}});
        test("tie apply preview cancel undo redo and stale preview are atomic",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewTieJoistPreferences([j.Id]);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(p.Supports[2].Id,w.Project.Joists[0].Placement!.Start.SupportId);Throws(()=>w.ApplyDetailing(preview));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(p.Supports[2].Id,w.Project.Joists[0].Placement!.Start.SupportId);});
        test("tie creation applies preferences and save reopen preserves exact target",()=>{var w=ProjectWorkspace.FromSample(p with {Joists=[]});w.Add(j);Eq(p.Supports[2].Id,w.Project.Joists[0].Placement!.Start.SupportId);var reopen=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project));Eq(25,reopen.SchemaVersion);Eq(p.TieJoistPreferences!.Bearing,reopen.TieJoistPreferences!.Bearing);Eq(w.Project.Joists[0].Placement,reopen.Joists[0].Placement);});
        test("tie unplaced members apply preferences when first placed",()=>{var w=ProjectWorkspace.FromSample(p with {Joists=[j with {Placement=null}]});w.PlaceJoist(j.Id,j.Placement!);Eq(p.Supports[2].Id,w.Project.Joists[0].Placement!.Start.SupportId);});
        test("tie preferences plan copy delete and invalid references are consistent",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Roof","Copy"));var id=w.Project.Plans.Single(x=>x.Name=="Copy").Id;Eq(true,w.Project.TieJoistPreferences!.PlanIds.Contains(id));w.ApplyDetailing(w.PreviewDeletePlan("Copy"));Eq(false,w.Project.TieJoistPreferences!.PlanIds.Contains(id));Throws(()=>(p with {TieJoistPreferences=new(TieJoistBearing.Column,[Guid.NewGuid()])}).Validate());});
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
}
