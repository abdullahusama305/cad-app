using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
internal static class AutomaticMarkingSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo();
        p=PieceMarker.Preview(p,new()).Result;
        return AutomaticMarking.Update(p,p with {AutomaticMarking=new()});
    }
    internal static void Run(Action<string,Action> test)
    {
        test("new Phase 1 drawing enables automatic marks and pinned references",()=>{var w=ProjectWorkspace.NewDrawing("New",ProjectSettings.VideoWorkspaceDefaults,true);Eq(new AutomaticMarkingPolicy(),w.Project.AutomaticMarking);Eq(3,w.Project.Catalog!.SchemaVersion);});
        test("automatic marking preview is cancellable and enables one undo transaction",()=>{
            var w=ProjectWorkspace.FromSample(BeamWorkflowSpecs.Demo());var before=ProjectStorage.Serialize(w.Project);
            var preview=w.PreviewAutomaticMarking(new());Eq(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(preview);Eq("J2",w.Project.Joists[0].PieceMark);Eq(false,BomProjection.BuildDraft(w.Project).Any(r=>r.NeedsRemark));
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(new AutomaticMarkingPolicy(),w.Project.AutomaticMarking);
        });
        test("a first placed member gets the first available automatic label",()=>{var p=Demo();var s=new ProjectSession(p with {Joists=[]});s.Add(p.Joists[0] with {AutomaticMark=null});Eq("J1",s.Current.Joists.Single().PieceMark);});
        test("one changed piece splits while unchanged pieces retain labels",()=>{
            var p=Demo();var s=new ProjectSession(p);var j=p.Joists[0];s.Replace(j with {Definition=j.Definition with {Left=j.Definition.Left with {TopExtension=new(2)}}});
            Eq("J2",s.Current.Joists[0].PieceMark);Eq("J1",s.Current.Joists[1].PieceMark);Eq(false,BomProjection.BuildDraft(s.Current).Any(r=>r.NeedsRemark));
            var after=ProjectStorage.Serialize(s.Current);s.Undo();Eq(ProjectStorage.Serialize(p),ProjectStorage.Serialize(s.Current));s.Redo();Eq(after,ProjectStorage.Serialize(s.Current));
        });
        test("changed piece can regroup with an identical retained group",()=>{
            var p=Demo();var s=new ProjectSession(p);var first=p.Joists[0];s.Replace(first with {Definition=first.Definition with {Left=first.Definition.Left with {TopExtension=new(2)}}});
            var changed=s.Current.Joists[0];s.Replace(changed with {Definition=first.Definition});Eq("J1",s.Current.Joists[0].PieceMark);Eq(1,BomProjection.Build(s.Current).Length);
        });
        test("editing the entire group reserves its previous label",()=>{
            var p=Demo();var s=new ProjectSession(p);s.ApplyEdit(p with {Joists=p.Joists.Select(j=>j with {Definition=j.Definition with {Left=j.Definition.Left with {TopExtension=new(2)}}}).ToImmutableArray()});
            Eq(true,s.Current.Joists.All(j=>j.PieceMark=="J2"));Eq(1,BomProjection.Build(s.Current).Length);
        });
        test("a newly added matching piece joins the retained group",()=>{
            var p=Demo();var s=new ProjectSession(p);s.Add(p.Joists[0] with {Id=Guid.NewGuid(),PieceMark="TEMP",AutomaticMark=null,IsTemporaryMark=true});
            Eq("J1",s.Current.Joists[^1].PieceMark);Eq(4,BomProjection.Build(s.Current).Single().Quantity);
        });
        test("visual-only and project-name edits preserve every mark and signature",()=>{
            var p=Demo();var s=new ProjectSession(p);s.ApplyEdit(p with {ProjectName="Renamed",Joists=p.Joists.Select(j=>j with {LabelOffset=new(new(3),new(7))}).ToImmutableArray()});
            for(var i=0;i<p.Joists.Length;i++)Eq(p.Joists[i].AutomaticMark,s.Current.Joists[i].AutomaticMark);
        });
        test("tie classification uses separate prefix and reserves continuous numbers",()=>{
            var p=Demo();var s=new ProjectSession(p);s.Replace(p.Joists[0] with {IsTieJoist=true});Eq("TJ2",s.Current.Joists[0].PieceMark);Eq("J1",s.Current.Joists[1].PieceMark);
        });
        test("turning automatic mode off retains labels then flags the next change",()=>{
            var w=ProjectWorkspace.FromSample(Demo());w.ApplyDetailing(w.PreviewAutomaticMarking(null));var s=new ProjectSession(w.Project);var j=s.Current.Joists[0];
            s.Replace(j with {Definition=j.Definition with {Right=j.Definition.Right with {TopExtension=new(3)}}});Eq(j.PieceMark,s.Current.Joists[0].PieceMark);Eq(true,PieceIdentity.IsStale(s.Current.Joists[0],s.Current));
        });
        test("automatic marking protects issued labels while updating changed members",()=>{
            var p=Demo();p=p with {Issues=[IssueHistory.Record(p,"A","TEST","TEST ONLY")]};var s=new ProjectSession(p);var j=p.Joists[0];
            s.Replace(j with {Definition=j.Definition with {Left=j.Definition.Left with {TopExtension=new(1)}}});Eq("J2",s.Current.Joists[0].PieceMark);Eq("J1",s.Current.Joists[1].PieceMark);Eq(p.Issues[0],s.Current.Issues[0]);
        });
        test("linked beam geometry edits and automatic labels undo together",()=>{
            var p=Demo();var w=ProjectWorkspace.FromSample(p);var b=p.Supports[1];w.ApplyDetailing(w.PreviewBeamProperties(p,b with {Start=new(new(0),new(384)),End=new(new(120),new(384))}));
            Eq(new Length(384),w.Project.Joists[0].Definition.ReferenceLength);Eq(true,w.Project.Joists.All(j=>j.PieceMark=="J2"));w.Undo();Eq(ProjectStorage.Serialize(p),ProjectStorage.Serialize(w.Project));
        });
        test("automatic mode survives save reopen and advances only changed identities",()=>{
            var p=Demo();var restored=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(24,restored.SchemaVersion);Eq(p.AutomaticMarking,restored.AutomaticMarking);var s=new ProjectSession(restored);
            s.ApplyEdit(restored with {ProjectName="Reopened"});Eq("J1",s.Current.Joists[0].PieceMark);
        });
        test("legacy projects retain manual behavior and their schema",()=>{
            var p=PieceMarker.Preview(BeamWorkflowSpecs.Demo(),new()).Result;var s=new ProjectSession(p);var j=p.Joists[0];s.Replace(j with {Definition=j.Definition with {Left=j.Definition.Left with {TopExtension=new(2)}}});
            Eq("J1",s.Current.Joists[0].PieceMark);Eq(true,PieceIdentity.IsStale(s.Current.Joists[0],s.Current));Eq(21,ProjectStorage.Deserialize(ProjectStorage.Serialize(s.Current)).SchemaVersion);
        });
        test("automatic joist and girder changes retain a shared nonconflicting namespace",()=>{
            var p=CombinedPieceMarker.Preview(CombinedTransferSpecs.Demo(),new()).Result;p=p with {AutomaticMarking=new()};var s=new ProjectSession(p);var index=Array.FindIndex(p.Supports.ToArray(),x=>x.GirderDetail is not null);var g=p.Supports[index];var before=g.GirderMark!.PieceMark;
            s.ApplyEdit(p with {Supports=p.Supports.SetItem(index,g with {GirderDetail=g.GirderDetail! with {Depth=g.GirderDetail.Depth+new Length(1)}})});
            Eq(false,before==s.Current.Supports[index].GirderMark!.PieceMark);Eq(false,GirderDetailing.NeedsRemark(s.Current,s.Current.Supports[index]));Eq(true,s.Current.Joists.All(j=>s.Current.Supports.All(x=>x.GirderMark?.PieceMark!=j.PieceMark)));
        });
        test("enabling automatic mode clears a valid-stamped joist collision with a deleted issued girder",()=>{
            var issued=CombinedPieceMarker.Preview(CombinedTransferSpecs.Demo(),new()).Result;
            var archive=IssueHistory.Record(issued,"A","TEST","TEST ONLY");var mark=issued.Supports.First(s=>s.GirderMark is not null).GirderMark!.PieceMark;
            var imported=issued.Joists[0] with {Id=Guid.NewGuid(),PieceMark=mark,Placement=null,IsTemporaryMark=false,AutomaticMark=null};
            imported=imported with {AutomaticMark=new(mark,PieceIdentity.Signature(imported))};
            var p=issued with {Supports=[],Joists=[imported],Issues=[archive],AutomaticMarking=null};
            Eq(false,PieceIdentity.IsStale(imported,p));Eq(true,BomProjection.BuildDraft(p).Single().HasMarkConflict);
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(w.PreviewAutomaticMarking(new()));
            Eq(false,w.Project.Joists[0].PieceMark==mark);Eq(false,BomProjection.Build(w.Project).Single().NeedsRemark);Eq(archive,w.Project.Issues[0]);
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("invalid automatic policy and exhausted numbering leave project unchanged",()=>{
            var p=Demo();foreach(var policy in new[]{new AutomaticMarkingPolicy("J","j","G"),new("1J","TJ","G"),new(StartNumber:0)})Throws(()=>policy.Validate());
            var s=new ProjectSession(p with {AutomaticMarking=new(StartNumber:int.MaxValue),Joists=p.Joists.Select(j=>j with {PieceMark="J2147483647",AutomaticMark=new("J2147483647",PieceIdentity.Signature(j,p))}).ToImmutableArray()});var before=ProjectStorage.Serialize(s.Current);var j=s.Current.Joists[0];
            Throws(()=>s.Replace(j with {Definition=j.Definition with {Left=j.Definition.Left with {TopExtension=new(1)}}}));Eq(before,ProjectStorage.Serialize(s.Current));Eq(false,s.CanUndo);
        });
    }
    private static void Eq<T>(T e,T a){if(!EqualityComparer<T>.Default.Equals(e,a))throw new Exception($"Expected {e}; got {a}");}
    private static void Throws(Action a){try{a();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or OverflowException){return;}throw new Exception("Expected validation failure.");}
}
