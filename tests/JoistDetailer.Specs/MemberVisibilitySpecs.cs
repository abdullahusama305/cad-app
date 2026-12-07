using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class MemberVisibilitySpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("all structural members are eligible for display management on their owned plan",()=>{
            var p=BeamWorkflowSpecs.Demo();var girder=GirderSectionSpecs.Fixture();
            foreach(var id in p.Supports.Select(s=>s.Id).Concat(p.Joists.Select(j=>j.Id)))
            {Eq(true,DrawingVisibility.IsEligible(p,id));Eq("Beam study",DrawingVisibility.ApplicablePlans(p,id).Single());}
            foreach(var s in girder.Supports.Where(s=>s.Kind==SupportKind.JoistGirder)){Eq(true,DrawingVisibility.IsEligible(girder,s.Id));Eq(false,DrawingVisibility.Visible(DrawingVisibility.SetHidden(girder,s.Id,[s.PlanId]),s.Id,s.PlanId));}
            Throws(()=>DrawingVisibility.SetHidden(p,p.Joists[0].Id,["High level"]));
        });
        test("hiding a joist and bearing beam preserves exact members attachments marks and BOM",()=>{
            var p=BeamWorkflowSpecs.Demo();var w=ProjectWorkspace.FromSample(p);p=w.Project;var joists=JsonSerializer.Serialize(p.Joists);var supports=JsonSerializer.Serialize(p.Supports);var bom=JsonSerializer.Serialize(BomProjection.BuildDraft(p));
            w.HideOnLevel(p.Joists[1].Id,"Beam study");w.HideOnLevel(p.Supports[0].Id,"Beam study");
            Eq(joists,JsonSerializer.Serialize(w.Project.Joists));Eq(supports,JsonSerializer.Serialize(w.Project.Supports));Eq(bom,JsonSerializer.Serialize(BomProjection.BuildDraft(w.Project)));
            Eq(3,w.Bom.Sum(row=>row.Quantity));Eq(false,DrawingVisibility.Visible(w.Project,p.Joists[1].Id,"Beam study"));
        });
        test("hidden members are excluded from picking and object snaps and restored without geometry changes",()=>{
            var p=BeamWorkflowSpecs.Demo();var id=p.Joists[1].Id;p=DrawingVisibility.SetHidden(p,id,["Beam study"]);p=DrawingVisibility.SetHidden(p,p.Supports[0].Id,["Beam study"]);
            Eq(false,DrawingSelection.Find(p,new(){Plan="Beam study"}).Any(r=>r.Id==id));Eq(true,DrawingSelection.Find(p,new(){Plan="Beam study",IncludeHidden=true}).Any(r=>r.Id==id));Eq(false,CanvasDetailing.Snaps(p,"Beam study").Any(s=>s.Anchor.MemberId==id));
            var restored=DrawingVisibility.SetHidden(p,id,[]);Eq(true,CanvasDetailing.Snaps(restored,"Beam study").Any(s=>s.Anchor.MemberId==id));Eq(p.Joists,restored.Joists);Eq(false,DrawingVisibility.Visible(restored,p.Supports[0].Id,"Beam study"));
        });
        test("member visibility persists across save reopen and undo redo",()=>{
            var w=ProjectWorkspace.FromSample(BeamWorkflowSpecs.Demo());var before=ProjectStorage.Serialize(w.Project);var id=w.Project.Joists[1].Id;w.HideOnLevel(id,"Beam study");var hidden=ProjectStorage.Serialize(w.Project);var reopened=ProjectStorage.Deserialize(hidden);Eq(false,DrawingVisibility.Visible(reopened,id,"Beam study"));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(hidden,ProjectStorage.Serialize(w.Project));
        });
        test("plan copy remaps hidden joist and beam IDs while quantities remain actual quantities",()=>{
            var w=ProjectWorkspace.FromSample(BeamWorkflowSpecs.Demo());var source=w.Project.Joists[1];var beam=w.Supports[0];w.HideOnLevel(source.Id,"Beam study");w.HideOnLevel(beam.Id,"Beam study");var before=ProjectStorage.Serialize(w.Project);
            w.ApplyDetailing(w.PreviewCopyPlan("Beam study","Copied"));var added=w.Project.Joists.Where(j=>j.PlanId=="Copied").ToArray();Eq(3,added.Length);Eq(6,w.Bom.Sum(row=>row.Quantity));Eq(1,added.Count(j=>!DrawingVisibility.Visible(w.Project,j.Id,"Copied")));Eq(1,w.Supports.Count(s=>s.PlanId=="Copied"&&!DrawingVisibility.Visible(w.Project,s.Id,"Copied")));Eq(false,DrawingVisibility.Visible(w.Project,source.Id,"Beam study"));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("deleting a hidden joist prunes its display row and undo restores it",()=>{
            var w=ProjectWorkspace.FromSample(BeamWorkflowSpecs.Demo());var id=w.Project.Joists[1].Id;w.HideOnLevel(id,"Beam study");var before=ProjectStorage.Serialize(w.Project);w.Remove(id);Eq(false,w.Project.ElementVisibility.Any(r=>r.ElementId==id));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}.");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected invalid display level rejection.");}
}
