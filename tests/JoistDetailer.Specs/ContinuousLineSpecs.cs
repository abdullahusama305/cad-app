using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
internal static class ContinuousLineSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static void Run(Action<string,Action> test)
    {
        test("continuous line keeps the last point as the next start and undo removes one segment",()=>{
            var w=ProjectWorkspace.New("Polyline");var first=new DraftPrimitiveSession(w.Project,"plan_1",AnnotationKind.DraftLine);Eq(null,first.Pick(P(0,0)));var line=first.Pick(P(120,0))!;w.ApplyDraftPrimitive(first.Source,line);var before=ProjectStorage.Serialize(w.Project);
            var next=new DraftPrimitiveSession(w.Project,"plan_1",AnnotationKind.DraftLine,continueLine:line);Eq(P(120,0),next.First);var preview=next.Preview(P(120,120))!;Eq(2,preview.Geometry(w.Project).Lines.Length);Eq(before,ProjectStorage.Serialize(w.Project));var committed=next.Pick(P(120,120))!;w.ApplyDraftPrimitive(next.Source,committed);Eq(1,w.Project.Annotations.Length);Eq(line.Id,w.Project.Annotations[0].Id);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("continuous line cancellation retains committed geometry and rejects stale extension",()=>{
            var w=ProjectWorkspace.New("Polyline");var line=DraftPrimitives.Create("plan_1",AnnotationKind.DraftLine,P(0,0),P(120,0));w.ApplyDraftPrimitive(w.Project,line);var before=ProjectStorage.Serialize(w.Project);var next=new DraftPrimitiveSession(w.Project,"plan_1",AnnotationKind.DraftLine,continueLine:line);_=next.Preview(P(120,120));next.Cancel();Eq(before,ProjectStorage.Serialize(w.Project));Throws(()=>next.Pick(P(120,120)));
            var stale=w.Project;w.ApplyDraftPrimitive(stale,line with {End=P(150,0)});before=ProjectStorage.Serialize(w.Project);Throws(()=>w.ApplyDraftPrimitive(stale,line));Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("closed line grips translation copy and orthogonal transforms include every vertex",()=>{
            var line=DraftPrimitives.Create("plan_1",AnnotationKind.DraftLine,P(0,0),P(0,120)) with {DraftIntermediatePoints=[P(120,0),P(120,120)],DraftClosed=true,DraftLayer="BEAMS"};var p=ProjectWorkspace.New("Closed").Project with {Annotations=[line]};p.Validate();Eq(4,line.Geometry(p).Lines.Length);
            var moved=DraftPrimitives.Move(line,P(10,20));Eq(P(130,20),moved.DraftIntermediatePoints[0]);Eq(P(10,140),moved.End);var grip=DraftPrimitives.SetGrip(moved,2,P(140,30));Eq(P(140,30),grip.DraftIntermediatePoints[0]);Eq(moved.End,grip.End);
            var rotated=DetailMarkup.Transform(line,new(AssemblyTransform.Rotate90,default,default));Eq(P(0,120),rotated.DraftIntermediatePoints[0]);Eq(P(-120,120),rotated.DraftIntermediatePoints[1]);
            var w=ProjectWorkspace.FromSample(p);var copy=w.CopyAnnotation(line.Id,P(12,24));Eq(P(132,24),w.Project.Annotations.Single(a=>a.Id==copy.Id).DraftIntermediatePoints[0]);
            var round=ProjectStorage.Deserialize(ProjectStorage.Serialize(p with {SchemaVersion=1}));Eq(25,round.SchemaVersion);Eq("BEAMS",round.Annotations[0].Layer);Eq(4,round.Annotations[0].Geometry(round).Lines.Length);
        });
        test("closed single segments and repeated vertices reject without partial edits",()=>{
            var line=DraftPrimitives.Create("plan_1",AnnotationKind.DraftLine,P(0,0),P(120,0));Throws(()=>DraftPrimitives.Validate(line with {DraftClosed=true}));Throws(()=>DraftPrimitives.Validate(line with {DraftIntermediatePoints=[P(0,0)]}));Throws(()=>DraftPrimitives.SetGrip(line with {DraftIntermediatePoints=[P(120,120)]},2,P(120,0)));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected validation failure.");}
}
