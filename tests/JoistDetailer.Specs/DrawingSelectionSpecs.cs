using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
internal static class DrawingSelectionSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static void Run(Action<string,Action> test)
    {
        var p=BeamWorkflowSpecs.Demo();var plan=p.Plans[0].Name;
        var axes=new[]{0m,120m,240m}.Select((x,i)=>new GridAxis(Guid.NewGuid(),$"{i+1}",GridAxisFamily.X,new(x),new(0),new(360),GridBubblePlacement.Both,GridAxisDisplayState.Visible)).ToImmutableArray();
        var system=new ReferenceSystem(Guid.NewGuid(),"Selection grid",new(0),new(0),axes);
        var note=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.Note,P(20,20),P(20,20),"Check wall","",1,null,[]);
        var guide=new ConstructionLine(Guid.NewGuid(),plan,"Guide",P(0,0),P(120,120));
        p=p with {ReferenceSystems=[system],Plans=p.Plans.SetItem(0,p.Plans[0] with {ReferenceSystemId=system.Id}),Annotations=[note],ConstructionLines=[guide],GridDimensions=[new(Guid.NewGuid(),system.Id,axes[0].Id,axes[1].Id,new(-24),new(0))]};p.Validate();
        test("group selection spans model grids annotations dimensions and construction",()=>{
            var all=DrawingSelection.Find(p,new(){Plan=plan});Eq(11,all.Length);Eq(3,all.Count(i=>i.Category==DrawingCategory.Joists));Eq(3,all.Count(i=>i.Category==DrawingCategory.Axes));Eq(0,DrawingSelection.Find(p,new(){Plan="High level"}).Length);
        });
        test("group selection section designation division level and reference filters combine",()=>{
            Eq(p.Supports[0].Id,DrawingSelection.Find(p,new(){Category=DrawingCategory.Beams,Section="w14*",Division="0?",Level=new(144),ReferenceSystem=system.Id}).Single().Id);
            Eq(3,DrawingSelection.Find(p,new(){Category=DrawingCategory.Joists,Designation="24k10",AttachedTo=p.Supports[0].Id}).Length);
            Eq(0,DrawingSelection.Find(p,new(){Section="W14.*"}).Length);Eq(0,DrawingSelection.Find(p,new(){Level=new(180)}).Length);
        });
        test("missing-value selection stays category specific and temporary marks remain unissued",()=>{
            var next=p with {Joists=p.Joists.SetItem(0,p.Joists[0] with {IsTemporaryMark=true})};
            Eq(3,DrawingSelection.Find(next,new(){MissingDesignMark=true,Category=DrawingCategory.Joists}).Length);
            Eq(1,DrawingSelection.Find(next,new(){MissingErectionMark=true}).Length);Eq(3,DrawingSelection.Find(next,new(){MissingSmartSections=true}).Length);Eq(0,DrawingSelection.Find(next,new(){MissingSection=true}).Length);
        });
        test("hidden selection and additive selection follow explicit choices",()=>{
            var next=p with {HiddenDrawingLayers=["JOISTS"],ConstructionLines=[guide with {Visible=false}]};
            Eq(7,DrawingSelection.Find(next,new(){Plan=plan}).Length);Eq(11,DrawingSelection.Find(next,new(){Plan=plan,IncludeHidden=true}).Length);
            var found=DrawingSelection.Find(p,new(){Category=DrawingCategory.Joists});Eq(4,DrawingSelection.Combine([note.Id],found,true).Count);Eq(3,DrawingSelection.Combine([note.Id],found,false).Count);
            Throws(()=>DrawingSelection.Find(p,new(){Section=new string('*',257)}));Throws(()=>DrawingSelection.Find(p,new(){ReferenceSystem=Guid.NewGuid()}));
        });
        test("mixed deletion previews dependencies cancels unchanged and restores in one undo",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);
            Throws(()=>w.PreviewDeleteDrawingSelection([p.Supports[0].Id,note.Id],false));Eq(before,ProjectStorage.Serialize(w.Project));
            var preview=w.PreviewDeleteDrawingSelection([p.Supports[0].Id,note.Id],true);Eq(0,preview.Result.Joists.Length);Eq(1,preview.Result.Supports.Length);Eq(0,preview.Result.Annotations.Length);Eq(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(preview);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(0,w.Project.Joists.Length);
        });
        test("axis deletion includes its dimensions and stale mixed previews reject atomically",()=>{
            var w=ProjectWorkspace.FromSample(p);Throws(()=>w.PreviewDeleteDrawingSelection([axes[0].Id],false));
            var preview=w.PreviewDeleteDrawingSelection([axes[0].Id],true);Eq(0,preview.Result.GridDimensions.Length);Eq(2,preview.Result.ReferenceSystems[0].Axes.Length);
            w.AddConstructionLine(guide with {Id=Guid.NewGuid(),Name="Second"});var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.ApplyDetailing(preview));Eq(before,ProjectStorage.Serialize(w.Project));Throws(()=>w.PreviewDeleteDrawingSelection([Guid.NewGuid()],true));
        });
        test("automatic axis dimensions preserve existing pairs and are idempotent with undo",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewAutomaticGridDimensions(system.Id,new(24));Eq(1,preview.NewIds.Length);Eq(new Length(-24),preview.Result.GridDimensions[^1].LineCoordinate);Eq(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(preview);Eq(0,w.PreviewAutomaticGridDimensions(system.Id,new(24)).NewIds.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("automatic dimensions reject coincidence and negative clearance without mutation",()=>{
            var w=ProjectWorkspace.FromSample(p with {ReferenceSystems=[system with {Axes=axes.SetItem(2,axes[2] with {Coordinate=new(120)})}]});var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewAutomaticGridDimensions(system.Id,new(24)));Throws(()=>w.PreviewAutomaticGridDimensions(system.Id,new(-1)));Eq(before,ProjectStorage.Serialize(w.Project));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected validation failure.");}
}
