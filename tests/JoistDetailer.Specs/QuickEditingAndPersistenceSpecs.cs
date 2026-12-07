using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class QuickEditingAndPersistenceSpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("background save captures immutable state and retains later edits dirty",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("Before",applicationVersion:"0.41.0");w.ReplaceInformation("Captured",w.Project.Information);
            var operation=w.BeginSave(Path.Combine(dir,"project.json"),"0.42.0");var source=w.Project;
            w.ReplaceInformation("While writing",w.Project.Information);Task.Run(operation.Write).GetAwaiter().GetResult();
            Eq("While writing",w.Project.ProjectName);Eq<string?>(null,w.FilePath);Eq(source.DocumentHistory,w.Project.DocumentHistory);
            w.CompleteSave(operation);Eq("Captured",ProjectStorage.Load(w.FilePath!).ProjectName);Eq("While writing",w.Project.ProjectName);Eq(true,w.IsDirty);Eq("0.42.0",w.Project.DocumentHistory!.LastSavedApplicationVersion);
            w.Undo();Eq("Captured",w.Project.ProjectName);Eq(false,w.IsDirty);w.Redo();Eq("While writing",w.Project.ProjectName);Eq(true,w.IsDirty);
        }));
        test("background save with no edits has a clean checkpoint and no extra undo entry",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("Saved",applicationVersion:"0.41.0");var operation=w.BeginSave(Path.Combine(dir,"saved.json"),"0.42.0");
            Task.Run(operation.Write).GetAwaiter().GetResult();Eq<string?>(null,w.Project.DocumentHistory!.LastSavedApplicationVersion);w.CompleteSave(operation);Eq(false,w.IsDirty);Eq(false,w.CanUndo);Eq("0.42.0",w.Project.DocumentHistory!.LastSavedApplicationVersion);
        }));
        test("unfinished foreign repeated and overlapping saves cannot advance provenance",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("One");var other=ProjectWorkspace.New("Two");var job=w.BeginSave(Path.Combine(dir,"one.json"),"0.42.0");
            Throws(()=>w.CompleteSave(job));Throws(()=>other.CompleteSave(job));Throws(()=>w.BeginSave(Path.Combine(dir,"two.json")));job.Write();Throws(job.Write);
            w.CompleteSave(job);Throws(()=>w.CompleteSave(job));Eq(false,w.IsDirty);Eq<string?>(null,other.FilePath);
        }));
        test("failed background write preserves edits path history and retry",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("One",applicationVersion:"0.41.0");w.Save(Path.Combine(dir,"good.json"),"0.41.0");w.ReplaceInformation("Unsaved",w.Project.Information);
            var before=w.Project;var path=w.FilePath;var job=w.BeginSave(Path.Combine(dir,"missing","bad.json"),"0.42.0");Throws(job.Write);Throws(()=>w.CompleteSave(job));w.AbandonSave(job);
            Eq(true,ReferenceEquals(before,w.Project));Eq(path,w.FilePath);Eq(true,w.IsDirty);Eq("0.41.0",w.Project.DocumentHistory!.LastSavedApplicationVersion);
            w.Save(path!,"0.42.0");Eq(false,w.IsDirty);Eq("Unsaved",ProjectStorage.Load(path!).ProjectName);
        }));
        test("abandoned unstarted save cannot later overwrite the file",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("Before");var path=Path.Combine(dir,"save.json");var abandoned=w.BeginSave(path);w.AbandonSave(abandoned);w.ReplaceInformation("After",w.Project.Information);w.Save(path);
            Throws(abandoned.Write);Eq("After",ProjectStorage.Load(path).ProjectName);Eq(false,w.IsDirty);
        }));
        test("undo and redo during a pending save preserve the written checkpoint",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("Zero");w.ReplaceInformation("One",w.Project.Information);w.ReplaceInformation("Two",w.Project.Information);
            var job=w.BeginSave(Path.Combine(dir,"save.json"),"0.42.0");w.Undo();job.Write();w.CompleteSave(job);Eq("One",w.Project.ProjectName);Eq(true,w.IsDirty);
            w.Redo();Eq("Two",w.Project.ProjectName);Eq(false,w.IsDirty);w.Undo();Eq("One",w.Project.ProjectName);Eq(true,w.IsDirty);
        }));
        test("single joist deletion is direct and one undo restores the same identity",()=>
        {
            var w=ProjectWorkspace.FromSample(BeamWorkflowSpecs.Demo());var before=w.Project;var id=before.Joists[0].Id;
            var preview=w.PreviewDeleteDrawingSelection([id],true);var impact=DrawingDeletionImpact.Between(before,preview.Result,[id]);Eq(false,impact.RequiresConfirmation);Eq(1,impact.Removed);
            w.ApplyDetailing(preview);Eq(false,w.Project.Joists.Any(j=>j.Id==id));w.Undo();Eq(true,ReferenceEquals(before,w.Project));w.Redo();Eq(false,w.Project.Joists.Any(j=>j.Id==id));
        });
        test("deleting a bearing confirms cascaded joists and remains atomic",()=>
        {
            var w=ProjectWorkspace.FromSample(BeamWorkflowSpecs.Demo());var source=w.Project;var id=source.Supports[0].Id;var preview=w.PreviewDeleteDrawingSelection([id],true);
            var impact=DrawingDeletionImpact.Between(source,preview.Result,[id]);Eq(true,impact.RequiresConfirmation);Eq(3,impact.StructuralDependents);Eq(true,ReferenceEquals(source,w.Project));
            w.ApplyDetailing(preview);Eq(0,w.Project.Joists.Length);w.Undo();Eq(true,ReferenceEquals(source,w.Project));
        });
        test("small associated label deletes quietly while shared bridging confirms",()=>
        {
            var p=BeamWorkflowSpecs.Demo();var first=p.Joists[0].Id;var label=new DrawingAnnotation(Guid.NewGuid(),p.Joists[0].PlanId,AnnotationKind.LeaderNote,P(20,20),default,"Single member note","",1,null,[first]){DetailAnchors=[new(first,LabelAnchor.Start,default)]};
            var w=ProjectWorkspace.FromSample(p with {Annotations=[label]});var preview=w.PreviewDeleteDrawingSelection([first],true);Eq(false,DrawingDeletionImpact.Between(w.Project,preview.Result,[first]).RequiresConfirmation);
            var shared=label with {Id=Guid.NewGuid(),Kind=AnnotationKind.GroupMark,DetailAnchors=[],Members=p.Joists.Select(j=>j.Id).ToImmutableArray()};w=ProjectWorkspace.FromSample(p with {Annotations=[shared]});preview=w.PreviewDeleteDrawingSelection([first],true);
            var impact=DrawingDeletionImpact.Between(w.Project,preview.Result,[first]);Eq(true,impact.RequiresConfirmation);Eq(1,impact.SharedDependents);
        });
        test("deletion confirms twenty or more total removed items but not nineteen",()=>
        {
            var items=Enumerable.Range(0,20).Select(i=>Line(i*20)).ToImmutableArray();var p=new ProjectSnapshot(25,"Delete",[]){Annotations=items};var w=ProjectWorkspace.FromSample(p);
            foreach(var count in new[]{19,20}){var ids=items.Take(count).Select(i=>i.Id).ToArray();var preview=w.PreviewDeleteDrawingSelection(ids,true);Eq(count==20,DrawingDeletionImpact.Between(p,preview.Result,ids).RequiresConfirmation);}
        });
        test("construction and independent column delete use the same direct policy",()=>
        {
            var guide=new ConstructionLine(Guid.NewGuid(),"Plan","Guide",P(0,0),P(100,0));var column=new SupportElement(Guid.NewGuid(),"Plan","C1",SupportKind.Column,P(10,10),P(10,10),"01",null,null,0);
            var p=new ProjectSnapshot(25,"Delete",[]){Supports=[column],ConstructionLines=[guide]};var w=ProjectWorkspace.FromSample(p);
            foreach(var id in new[]{guide.Id,column.Id}){var preview=w.PreviewDeleteDrawingSelection([id],true);Eq(false,DrawingDeletionImpact.Between(p,preview.Result,[id]).RequiresConfirmation);w.ApplyDetailing(preview);w.Undo();Eq(true,ReferenceEquals(p,w.Project));}
        });
        test("extend preserves drawing identity style and projects to the original direction",()=>
        {
            var line=Line();var w=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Extend",[]){Annotations=[line]});var preview=w.PreviewExtendLine(line.Id,P(150,20));
            Eq(line.Id,preview.Result.Annotations[0].Id);Eq(P(150,0),preview.Result.Annotations[0].End);Eq(line.Start,preview.Result.Annotations[0].Start);Eq(line.Text,preview.Result.Annotations[0].Text);
            w.ApplyDetailing(preview);w.Undo();Eq(line,w.Project.Annotations[0]);var backward=w.PreviewExtendLine(line.Id,P(-30,4));Eq(P(-30,0),backward.Result.Annotations[0].Start);
            Throws(()=>w.PreviewExtendLine(line.Id,P(50,0)));Eq(line,w.Project.Annotations[0]);
        });
        test("extend a construction line and reject unsupported closed drafting shapes",()=>
        {
            var guide=new ConstructionLine(Guid.NewGuid(),"Plan","Guide",P(0,0),P(0,100));var rect=Line() with {DraftClosed=true,DraftIntermediatePoints=[P(100,100),P(0,100)]};
            var w=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Extend",[]){ConstructionLines=[guide],Annotations=[rect]});var preview=w.PreviewExtendLine(guide.Id,P(10,180),true);
            Eq(P(0,180),preview.Result.ConstructionLines[0].End);Eq(guide.Id,preview.Result.ConstructionLines[0].Id);Throws(()=>w.PreviewExtendLine(rect.Id,P(200,0)));
        });
        test("selected joist summary measures actual nearest parallel spacing",()=>
        {
            var p=BeamWorkflowSpecs.Demo();var j=p.Joists[0];var points=PlacementOperations.Resolve(j.Placement!,p.Supports,j.PlanId);
            var other=PlacementOperations.Resolve(p.Joists[1].Placement!,p.Supports,j.PlanId);Eq(JoistGeometry.Distance(points.Start,other.Start),JoistSelectionSummary.NearestSpacing(p,j));
            Eq<Length?>(null,JoistSelectionSummary.NearestSpacing(p with {Joists=[j]},j));Eq<Length?>(null,JoistSelectionSummary.NearestSpacing(p,j with {Placement=null}));
        });
    }
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static DrawingAnnotation Line(decimal y=0)=>new(Guid.NewGuid(),"Plan",AnnotationKind.DraftLine,P(0,y),P(100,y),"","",1,null,[]);
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"quick-edit-spec-"+Guid.NewGuid());Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
