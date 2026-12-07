using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class BeamWorkflowSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var low=new DrawingPlan(Guid.NewGuid(),"Beam study","Beam workflow — synthetic","B1",""){Elevation=new(144)};
        var high=new DrawingPlan(Guid.NewGuid(),"High level","High level datum","",""){Elevation=new(180)};
        SupportElement Beam(string name,decimal y,string designation)=>new(Guid.NewGuid(),low.Name,name,SupportKind.Beam,new(new(0),new(y)),new(new(120),new(y)),"01",designation,null,0){DesignationEvidence=ApprovedDesignations.Verify(designation,"STEEL"),Label=MemberLabel.Defaults with {ShowWidth=true}};
        var b1=Beam("B1",0,"W14x22") with {BeamDetail=new(){StudLayout=new(new(12),new(6),new(6)),DrawnLengthPercent=80,StudSymbol="S1",LeftLevelReference=new(low.Id,new(0)),RightLevelReference=new(high.Id,new(-6))}};
        var b2=Beam("B2",360,"HSS10x6x5/8") with {BeamDetail=new(InvertHssDimensions:true){LeftLevelReference=new(low.Id,new(0)),RightLevelReference=new(low.Id,new(0))}};
        var def=new JoistDefinition("24K10",new(360),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[]){DesignationEvidence=ApprovedDesignations.Verify("24K10","K")};
        var p=new ProjectSnapshot(20,"Beam workflows — synthetic",Enumerable.Range(0,3).Select(i=>new JoistInstance(Guid.NewGuid(),low.Name,"01","J1",def){Placement=new(new(b1.Id,i*.5m),new(b2.Id,i*.5m))}).ToImmutableArray()){Supports=[b1,b2],Plans=[low,high]};
        p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var b=p.Supports[0];
        test("beam fixed spacing count and exact endpoints",()=>{var a=BeamWorkflows.Studs(b);Eq(10,a.Length);Eq(new Length(6),a[0].Station);Eq(new Length(114),a[^1].Station);Eq(new PlanPoint(new(66),new(0)),a[5].Position);});
        test("beam drawn percent is centered without changing supports or joist lengths",()=>{var a=BeamWorkflows.DrawnSegment(b);Eq(new Length(12),a.Start.X);Eq(new Length(108),a.End.X);Eq(new Length(120),b.End.X);Eq(8,BeamWorkflows.VisibleStuds(b).Count());Eq(new Length(360),p.Joists[0].Definition.ReferenceLength);});
        test("beam layout follows length changes without replacing manual quantity",()=>{var next=b with {End=new(new(132),new(0))};Eq(11,BeamWorkflows.StudCount(next));Eq(12,BeamWorkflows.StudCount(next with {BeamDetail=new(Studs:12)}));});
        test("beam layout permits one stud and does not round a remainder into another",()=>{Eq(1,BeamWorkflows.StudCount(b with {BeamDetail=new(){StudLayout=new(new(20),new(60),new(60))}}));Eq(6,BeamWorkflows.StudCount(b with {BeamDetail=new(){StudLayout=new(new(20),new(0),new(.000000000001m))}}));});
        foreach(var layout in new[]{new BeamStudLayout(new(0),new(0),new(0)),new(new(1),new(-1),new(0)),new(new(1),new(70),new(70)),new(new(.001m),new(0),new(0))})test("invalid stud spacing clearance or count rejects "+layout,()=>Throws(()=>BeamWorkflows.StudStations(b with {BeamDetail=new(){StudLayout=layout}})));
        foreach(var percent in new[]{0m,-1m,101m,80.0001m})test("invalid drawn percentage rejects "+percent,()=>Throws(()=>BeamWorkflows.DrawnSegment(b with {BeamDetail=new(){DrawnLengthPercent=percent}})));
        test("beam diagonal and reversed geometry retain station order",()=>{var d=b with {Start=new(new(30),new(40)),End=default,BeamDetail=new(){StudLayout=new(new(10),new(0),new(0))}};var a=BeamWorkflows.Studs(d);Eq(6,a.Length);Eq(new PlanPoint(new(24),new(32)),a[1].Position);Eq(default(PlanPoint),a[^1].Position);});
        test("beam unknowns remain unknown and manual counts produce no invented positions",()=>{var d=b with {BeamDetail=new(Studs:0)};Eq(0,BeamWorkflows.StudCount(d));Eq(0,BeamWorkflows.Studs(d).Length);Eq(null,BeamWorkflows.Elevation(p,d,true));Eq(null,BeamWorkflows.StudCount(d with {BeamDetail=null}));});
        test("published gauge and HSS rotated width preserve explicit overrides",()=>{Eq(new Length(2.75m),BeamWorkflows.Gauge(b));Eq(new Length(10),p.Supports[1].DisplaySectionWidth);Eq(new Length(6),(p.Supports[1] with {BeamDetail=new()}).DisplaySectionWidth);Eq(new Length(4),(p.Supports[1] with {SectionWidth=new(4)}).DisplaySectionWidth);Eq(new Length(3),BeamWorkflows.Gauge(b with {BeamDetail=new(Gauge:new(3))}));});
        test("channel top and bottom use published depth and missing references stay unknown",()=>{var c=b with {Section="C12x20.7",DesignationEvidence=ApprovedDesignations.Verify("C12x20.7","STEEL"),BeamDetail=new(Orientation:BeamOrientation.Top)};Eq(new Length(12),c.DisplaySectionWidth);Eq(new Length(3),(c with {BeamDetail=new(Orientation:BeamOrientation.Near)}).DisplaySectionWidth);Eq(null,(c with {DesignationEvidence=null}).DisplaySectionWidth);});
        test("beam level links resolve and track a changed plan elevation",()=>{Eq(new Length(144),BeamWorkflows.Elevation(p,b,true));Eq(new Length(174),BeamWorkflows.Elevation(p,b,false));var w=ProjectWorkspace.FromSample(p);w.SetPlan(p.Plans[1] with {Elevation=new(192)});Eq(new Length(186),BeamWorkflows.Elevation(w.Project,w.Supports[0],false));w.Undo();Eq(new Length(174),BeamWorkflows.Elevation(w.Project,w.Supports[0],false));});
        test("removing or clearing a referenced level rejects atomically",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewDeletePlan("High level"));Throws(()=>w.SetPlan(p.Plans[1] with {Elevation=null}));Eq(before,ProjectStorage.Serialize(w.Project));});
        test("plan copy remaps its own beam level and preserves external level references",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Beam study","Copy"));var copied=w.Supports.Single(x=>x.Name=="B1" && x.PlanId=="Copy");Eq(w.Project.Plans.Single(x=>x.Name=="Copy").Id,copied.BeamDetail!.LeftLevelReference!.PlanId);Eq(p.Plans[1].Id,copied.BeamDetail.RightLevelReference!.PlanId);});
        test("beam workflow save reopen and support draft preserve schema and inputs",()=>{var json=ProjectStorage.Serialize(p);var next=ProjectStorage.Deserialize(json);Eq(21,next.SchemaVersion);Eq(b.BeamDetail,next.Supports[0].BeamDetail);Eq(b.BeamDetail,SupportDraft.From(b).ToSupport(b.Id).BeamDetail);Eq(20,ProjectStorage.Deserialize(ProjectStorage.Serialize(PhaseOneSpecs.Demo() with {SchemaVersion=20})).SchemaVersion);});
        test("conflicting manual and calculated beam fields reject",()=>{Throws(()=>(p with {Supports=p.Supports.SetItem(0,b with {BeamDetail=b.BeamDetail! with {Studs=10}})}).Validate());Throws(()=>(p with {Supports=p.Supports.SetItem(0,b with {BeamDetail=b.BeamDetail! with {LeftLevel=new(144)}})}).Validate());});
        test("beam endpoints update connected free-support joists and undo together",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var old=w.Supports[1];w.ApplyDetailing(w.PreviewBeamProperties(w.Project,old with {Start=new(new(0),new(384)),End=new(new(120),new(384))}));Eq(new Length(384),w.Project.Joists[0].Definition.ReferenceLength);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("beam properties failed layout edit and stale preview preserve project",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewBeamProperties(w.Project,b with {End=new(new(10),new(0))}));Eq(before,ProjectStorage.Serialize(w.Project));var change=w.PreviewBeamProperties(w.Project,b with {BeamDetail=b.BeamDetail! with {DrawnLengthPercent=60}});w.SetPlan(p.Plans[0] with {Elevation=new(150)});Throws(()=>w.ApplyDetailing(change));});
    }
    internal static void WriteSamples(string path)
    {
        Directory.CreateDirectory(path);var p=Demo();ProjectStorage.Save(Path.Combine(path,"beam-workflows-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(path,"beam-workflows.xlsx"),p,ExcelBomLayout.SampleSchedule);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["beam-workflows-"+v]=DwgExporter.Save(Path.Combine(path,"beam-workflows-"+v+".dwg"),p,new("Beam study",null){Version=v,AllowDraft=true});
        File.WriteAllText(Path.Combine(path,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Eq<T>(T e,T a){if(!EqualityComparer<T>.Default.Equals(e,a))throw new Exception($"Expected {e}; got {a}");}
    private static void Throws(Action a){try{a();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or OverflowException){return;}throw new Exception("Expected validation failure.");}
}
