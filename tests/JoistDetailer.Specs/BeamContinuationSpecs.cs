using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class BeamContinuationSpecs
{
    private static PlanPoint P(decimal x,decimal y=0)=>new(new(x),new(y));
    private static ProjectSnapshot Base()
    {
        var c1=new SupportElement(Guid.NewGuid(),"Continuations","C1",SupportKind.Column,P(0),P(0),"01",null,null,0);var c2=c1 with {Id=Guid.NewGuid(),Name="C2",Start=P(240),End=P(240)};
        SupportElement B(string name,decimal a,decimal b)=>new(Guid.NewGuid(),"Continuations",name,SupportKind.Beam,P(a),P(b),"01","W14x22",null,0){DesignationEvidence=ApprovedDesignations.Verify("W14x22","STEEL")};
        var left=B("B1",-240,0) with {EndColumn=new(c1.Id,default)};var controller=B("B2",0,240) with {StartColumn=new(c1.Id,default),EndColumn=new(c2.Id,default)};var right=B("B3",240,480) with {StartColumn=new(c2.Id,default)};
        var lines=new[]{0m,12m,240m,760m,1000m}.Select(x=>new ConstructionLine(Guid.NewGuid(),"Continuations","X"+x,P(x,-60),P(x,60))).Append(new(Guid.NewGuid(),"Continuations","Baseline",P(-300),P(1300))).ToImmutableArray();
        var p=new ProjectSnapshot(25,"Beam continuation synthetic study",[]){Supports=[c1,c2,left,controller,right],ConstructionLines=lines};
        return p with {Supports=p.Supports.Select(s=>s.Kind==SupportKind.Column?s with {Intersection=DraftingReferences.At(p,s.PlanId,s.Start)}:s).ToImmutableArray()};
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(Base());var s=w.Supports.Single(s=>s.Name=="B2");w.ApplyDetailing(w.PreviewBeamContinuation(s.Id,true,w.Supports.Single(s=>s.Name=="B1").Id,new(36)));w.ApplyDetailing(w.PreviewBeamContinuation(s.Id,false,w.Supports.Single(s=>s.Name=="B3").Id,new(60)));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("beam continuation reproduces positive-shortens controller and extends adjoining beams",()=>
        {var p=Demo();p.Validate();var b=p.Supports.Single(s=>s.Name=="B2");Eq(P(36),b.Start);Eq(P(180),b.End);Eq(P(36),p.Supports.Single(s=>s.Name=="B1").End);Eq(P(180),p.Supports.Single(s=>s.Name=="B3").Start);Eq(P(0),b.StartContinuation!.Resolve(p,b.PlanId));Eq(P(240),b.EndContinuation!.Resolve(p,b.PlanId));Eq<ColumnLink?>(null,b.StartColumn);Eq<ColumnLink?>(null,p.Supports.Single(s=>s.Name=="B1").EndColumn);});
        test("beam cantilever group updates are absolute preserve datum and undo all shared points",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var b=p.Supports.Single(s=>s.Name=="B2");var before=ProjectStorage.Serialize(p);var preview=w.PreviewCantileverUpdate([b.Id],true,new(48),true,new(24));Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(P(48),w.Supports.Single(s=>s.Id==b.Id).Start);Eq(P(216),w.Supports.Single(s=>s.Id==b.Id).End);w.ApplyDetailing(w.PreviewCantileverUpdate([b.Id],true,new(48),false,default));Eq(P(48),w.Supports.Single(s=>s.Id==b.Id).Start);w.Undo();w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("beam continuation tracks original column datum without accumulating cantilever offsets",()=>
        {var w=ProjectWorkspace.FromSample(Demo());var c=w.Supports.Single(s=>s.Name=="C1");w.ReplaceSupport(c with {Start=P(12),End=P(12),Intersection=DraftingReferences.At(w.Project,c.PlanId,P(12))});Eq(P(48),w.Supports.Single(s=>s.Name=="B2").Start);Eq(P(48),w.Supports.Single(s=>s.Name=="B1").End);w.Undo();Eq(P(36),w.Supports.Single(s=>s.Name=="B2").Start);});
        test("beam continuation rejects negative consuming and conflicting updates atomically",()=>
        {var w=ProjectWorkspace.FromSample(Demo());var b=w.Supports.Single(s=>s.Name=="B2");var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewCantileverUpdate([b.Id],true,new(-1),false,default));Throws(()=>w.PreviewCantileverUpdate([b.Id],true,new(180),true,new(60)));var target=w.Supports.Single(s=>s.Name=="B1");Throws(()=>w.ReplaceSupport(target with {End=P(100)}));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);});
        test("beam property endpoint edits reconcile a positive length from the fixed datum",()=>
        {var w=ProjectWorkspace.FromSample(Demo());var b=w.Supports.Single(s=>s.Name=="B2");w.ApplyDetailing(w.PreviewBeamProperties(w.Project,b with {Start=P(42)}));Eq(new Length(42),w.Supports.Single(s=>s.Id==b.Id).StartContinuation!.CantileverLength);Eq(P(42),w.Supports.Single(s=>s.Name=="B1").End);Throws(()=>w.PreviewBeamProperties(w.Project,w.Supports.Single(s=>s.Id==b.Id) with {Start=P(42,12)}));});
        test("beam continuation creation rejects separated same-direction curved and self targets",()=>
        {var w=ProjectWorkspace.FromSample(Base());var b=w.Supports.Single(s=>s.Name=="B2");Throws(()=>w.PreviewBeamContinuation(b.Id,true,b.Id,new(12)));Throws(()=>w.PreviewBeamContinuation(b.Id,true,w.Supports.Single(s=>s.Name=="B3").Id,new(12)));var same=w.Supports.Single(s=>s.Name=="B1") with {Start=P(120),End=P(0),EndColumn=null};w.ReplaceSupport(same);Throws(()=>w.PreviewBeamContinuation(b.Id,true,same.Id,new(12)));});
        test("beam continuation graph rejects cycles and two controllers for the same endpoint",()=>
        {var p=Demo();var b=p.Supports.Single(s=>s.Name=="B2");var a=p.Supports.Single(s=>s.Name=="B1");var c=p.Supports.Single(s=>s.Name=="B3");Throws(()=>BeamContinuations.Recalculate(p with {Supports=p.Supports.Replace(a,a with {StartContinuation=new(b.Id,false,a.Start,new(0))})}));Throws(()=>BeamContinuations.Recalculate(p with {Supports=p.Supports.Replace(c,c with {EndContinuation=new(a.Id,false,c.End,new(0))})}));});
        test("beam continuation detaches without moving either beam and restores by undo",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var b=p.Supports.Single(s=>s.Name=="B2");w.ApplyDetailing(w.PreviewDetachBeamContinuation(b.Id,true));Eq<BeamContinuation?>(null,w.Supports.Single(s=>s.Id==b.Id).StartContinuation);Eq(b.Start,w.Supports.Single(s=>s.Id==b.Id).Start);Eq(P(36),w.Supports.Single(s=>s.Name=="B1").End);w.Undo();Eq(b.StartContinuation,w.Supports.Single(s=>s.Id==b.Id).StartContinuation);});
        test("beam continuation clipboard closes dependencies remaps datum and is independent",()=>
        {var p=Demo();var b=p.Supports.Single(s=>s.Name=="B1");var packet=SelectionClipboard.Capture(p,[b.Id],"Continuations");Eq(5,packet.Snapshot.Supports.Length);var w=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Target",[]));var pasted=w.PreviewClipboardPaste(packet,"Copied",P(1000,100)).Result;pasted.Validate();var driver=pasted.Supports.Single(s=>s.StartContinuation is not null);Eq(P(1036,100),driver.Start);Eq(false,driver.StartContinuation!.TargetBeamId==p.Supports.Single(s=>s.Name=="B1").Id);Eq(P(1000,100),driver.StartContinuation.Resolve(pasted,"Copied"));});
        test("beam continuation connected assembly mirror and plan copy retain independent links",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var b=p.Supports.Single(s=>s.Name=="B2");var copy=w.PreviewCopyPlan("Continuations","Other").Result;var driver=copy.Supports.Single(s=>s.PlanId=="Other" && s.StartContinuation is not null);Eq(true,copy.Supports.Any(s=>s.Id==driver.StartContinuation!.TargetBeamId && s.PlanId=="Other"));var mirrored=w.PreviewAssemblyTransform([b.Id],new(AssemblyTransform.MirrorVertical,default,P(1000)),true,true,true).Result;mirrored.Validate();Eq(true,mirrored.Supports.Any(s=>s.StartContinuation is not null && s.Start==P(964)));});
        test("beam continuation deleting connected group previews dependencies and undo restores links",()=>
        {var p=Demo();var w=ProjectWorkspace.FromSample(p);var b=p.Supports.Single(s=>s.Name=="B2");Throws(()=>w.PreviewDeleteDrawingSelection([b.Id],false));var preview=w.PreviewDeleteDrawingSelection([b.Id],true);Eq(2,preview.Result.Supports.Length);w.ApplyDetailing(preview);w.Undo();Eq(ProjectStorage.Serialize(p),ProjectStorage.Serialize(w.Project));});
        test("beam continuation snapshot and editable support draft retain full datum provenance",()=>
        {var p=Demo();var b=p.Supports.Single(s=>s.StartContinuation is not null);var next=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,next.SchemaVersion);Eq(b.StartContinuation,next.Supports.Single(s=>s.Id==b.Id).StartContinuation);Eq(b.StartContinuation,SupportDraft.From(b).ToSupport(b.Id).StartContinuation);});
    }
    internal static void WriteSamples(string folder)
    {Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"beam-continuation-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"beam-continuation-demo.xlsx"),p);var report=DwgExporter.Save(Path.Combine(folder,"beam-continuation-demo.dwg"),p,new("Continuations",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"beam-continuation-demo",report}},new JsonSerializerOptions{WriteIndented=true}));}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
