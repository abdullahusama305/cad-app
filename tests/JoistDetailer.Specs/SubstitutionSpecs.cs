using JoistDetailer.Core;
using JoistDetailer.Workspace;
internal static class SubstitutionSpecs
{
    internal static void Run(Action<string,Action> test)
    {
        var p=ItemOffsetSpecs.Demo();var free=p.Supports[^1];var joist=p.Joists[1];
        test("substitution beam to joist keeps endpoints division and explicit end properties",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var properties=joist.Definition with {Left=new(new(2)),Right=new(new(-1))};
            var preview=w.PreviewMemberSubstitution(new(free.Id,MemberSubstitutionTarget.Joist,"","",p.Supports[0].Id,p.Supports[1].Id,properties));Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);var result=w.Project.Joists.Single(j=>j.Id==free.Id);
            Eq((free.Start,free.End),PlacementOperations.Resolve(result.Placement!,w.Supports,free.PlanId));Eq(free.DivisionId,result.SequenceId);Eq(true,result.IsTemporaryMark);Eq(new Length(2),result.Definition.Left.TopExtension);Eq(new Length(-1),result.Definition.Right.TopExtension);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        foreach(var target in new[]{MemberSubstitutionTarget.Beam,MemberSubstitutionTarget.JoistGirder})test("substitution placed joist to "+target+" preserves exact coordinates and can undo",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var ends=PlacementOperations.Resolve(joist.Placement!,w.Supports,joist.PlanId);
            var preview=w.PreviewMemberSubstitution(new(joist.Id,target,"Replacement",target==MemberSubstitutionTarget.Beam?"W14x22":"MANUAL",UnverifiedReason:target==MemberSubstitutionTarget.JoistGirder?"Synthetic drafting fixture":null));w.ApplyDetailing(preview);var result=w.Supports.Single(s=>s.Id==joist.Id);Eq(ends,(result.Start,result.End));Eq(target==MemberSubstitutionTarget.Beam?ReferenceVerificationStatus.Verified:ReferenceVerificationStatus.Unverified,result.DesignationEvidence!.Status);Eq(false,w.Project.Joists.Any(j=>j.Id==joist.Id));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("beam girder substitutions retain dependent joist bearing IDs without transferring details",()=>{
            var w=ProjectWorkspace.FromSample(p);var old=p.Supports[0];w.ApplyDetailing(w.PreviewMemberSubstitution(new(old.Id,MemberSubstitutionTarget.JoistGirder,"G1","MANUAL",UnverifiedReason:"Synthetic drafting fixture")));var girder=w.Supports.Single(s=>s.Id==old.Id);Eq(SupportKind.JoistGirder,girder.Kind);Eq(null,girder.BeamDetail);Eq(joist.Placement,w.Project.Joists.Single(j=>j.Id==joist.Id).Placement);
            w.ApplyDetailing(w.PreviewMemberSubstitution(new(old.Id,MemberSubstitutionTarget.Beam,"B1","W14x22")));Eq(SupportKind.Beam,w.Supports.Single(s=>s.Id==old.Id).Kind);
        });
        test("substitution requires explicit annotation removal and undo restores linked items",()=>{
            var bar=new DrawingAnnotation(Guid.NewGuid(),joist.PlanId,AnnotationKind.GroupMark,default,default,"","",1,null,[joist.Id,p.Joists[0].Id]);var w=ProjectWorkspace.FromSample(p with {Annotations=[bar]});var before=ProjectStorage.Serialize(w.Project);var request=new MemberSubstitutionRequest(joist.Id,MemberSubstitutionTarget.Beam,"Bnew","W14x22");Throws(()=>w.PreviewMemberSubstitution(request));Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(w.PreviewMemberSubstitution(request with {RemoveLinkedAnnotations=true}));Eq(0,w.Project.Annotations.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("substitution rejects active bearing removal invalid endpoints and stale previews",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewMemberSubstitution(new(p.Supports[0].Id,MemberSubstitutionTarget.Joist,"","",p.Supports[1].Id,free.Id,joist.Definition)));Throws(()=>w.PreviewMemberSubstitution(new(free.Id,MemberSubstitutionTarget.Joist,"","",p.Supports[1].Id,p.Supports[0].Id,joist.Definition)));Eq(before,ProjectStorage.Serialize(w.Project));
            var preview=w.PreviewMemberSubstitution(new(free.Id,MemberSubstitutionTarget.JoistGirder,"G1","MANUAL",UnverifiedReason:"Synthetic drafting fixture"));w.AddConstructionLine(new(Guid.NewGuid(),joist.PlanId,"Guide",new(new(0),new(0)),new(new(1),new(1))));before=ProjectStorage.Serialize(w.Project);Throws(()=>w.ApplyDetailing(preview));Eq(before,ProjectStorage.Serialize(w.Project));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected validation failure.");}
}
