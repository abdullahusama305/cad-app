using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class CommandAndCopySpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static void Run(Action<string,Action> test)
    {
        var commands=new SearchableCommand[]{new("generic","Copy selected items","Edit","Ctrl+C"),new("offset","Item Offset…","Tools","O","copy joists repeat spacing"),new("joist","Copy Joist…","Edit","","duplicate repeat"),new("bridge","Place linked bridging rows…","Tools"),new("disabled","Undo","Edit","Ctrl+Z",Enabled:false)};
        test("command search ranks exact visible joist command ahead of alias and general clipboard",()=>{
            var result=CommandSearch.Find(commands,"  COPY JOIST  ");Eq("joist",result[0].Id);Eq("offset",result[1].Id);Eq(2,result.Length);
            Eq("joist",CommandSearch.Find(commands,"duplicate").Single().Id);Eq("bridge",CommandSearch.Find(commands,"tools bridging").Single().Id);
        });
        test("command search preserves availability stable ordering and explicit result limits",()=>{
            Eq(false,CommandSearch.Find(commands,"ctrl+z").Single().Enabled);Eq("generic",CommandSearch.Find(commands,"")[0].Id);Eq(2,CommandSearch.Find(commands,"",2).Length);Eq(0,CommandSearch.Find(commands,"unrelated word").Length);
            Throws(()=>CommandSearch.Find(commands,"",0));Throws(()=>CommandSearch.Find(commands,"",1001));
        });
        var p=ItemOffsetSpecs.Demo();var ids=p.Joists.Take(2).Select(j=>j.Id).ToArray();
        MemberOffsetRequest Request(int count=2,decimal spacing=10)=>new(ids[0],count,new(spacing),true){AdditionalSourceIds=[ids[1]]};
        test("multiple selected joists use one offset vector and copies exclude the original group",()=>{
            Eq(ItemOffsetRoute.Joist,MemberOffsets.Route(p,ids,null,null));var request=Request();
            var lines=MemberOffsets.PreviewLines(p,request,OffsetDirection.Negative);Eq(4,lines.Length);
            Eq(new DraftSegment(P(10,0),P(10,360)),lines[0]);Eq(new DraftSegment(P(70,0),P(70,360)),lines[1]);Eq(new DraftSegment(P(20,0),P(20,360)),lines[2]);Eq(new DraftSegment(P(80,0),P(80,360)),lines[3]);
        });
        test("group copies are independent members with retained properties bearing links and unique temporary marks",()=>{
            var original=p.Joists[0] with {LabelOffset=P(3,4),DrawnLengthPercent=80};var q=p with {Joists=p.Joists.SetItem(0,original)};
            var w=ProjectWorkspace.FromSample(q);var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewMemberOffset(w.Project,Request(),OffsetDirection.Negative);
            Eq(before,ProjectStorage.Serialize(w.Project));Eq(4,preview.NewIds.Length);Eq(4,preview.NewIds.Distinct().Count());Eq(false,preview.NewIds.Any(ids.Contains));
            var added=preview.Result.Joists.Where(j=>preview.NewIds.Contains(j.Id)).ToArray();Eq(4,added.Select(j=>j.PieceMark).Distinct(StringComparer.OrdinalIgnoreCase).Count());Eq(true,added.All(j=>j.IsTemporaryMark));
            Eq(original.Definition,added[0].Definition);Eq(original.LabelOffset,added[0].LabelOffset);Eq(original.DrawnLengthPercent,added[0].DrawnLengthPercent);
            Eq(original.Placement!.Start.SupportId,added[0].Placement!.Start.SupportId);Eq(original.Placement.End.SupportId,added[0].Placement!.End.SupportId);
            w.ApplyDetailing(preview);Eq(7,w.Project.Joists.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(7,w.Project.Joists.Length);
        });
        test("automatic marks on group copies follow fabrication identity without stale copied mark state",()=>{
            var q=AutomaticMarking.Update(p,p with {AutomaticMarking=new()});var w=ProjectWorkspace.FromSample(q);
            var preview=w.PreviewMemberOffset(w.Project,Request(),OffsetDirection.Negative);w.ApplyDetailing(preview);
            var added=w.Project.Joists.Where(j=>preview.NewIds.Contains(j.Id)).ToArray();Eq(true,added.All(j=>!j.IsTemporaryMark && j.AutomaticMark is not null));
            Eq(true,added.All(j=>!PieceIdentity.IsStale(j,w.Project)));Eq(q.Joists[0].PieceMark,added[0].PieceMark);
            // Equal fabrication pieces may intentionally share a mark; instance IDs always differ.
            Eq(w.Project.Joists.Length,w.Project.Joists.Select(j=>j.Id).Distinct().Count());
        });
        test("group offset collision bounds and invalid mixed selections reject without partial copies",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);
            Throws(()=>w.PreviewMemberOffset(w.Project,Request(1,60),OffsetDirection.Negative));
            Throws(()=>w.PreviewMemberOffset(w.Project,Request(),OffsetDirection.Positive));
            foreach(var other in new[]{ids[0],Guid.NewGuid(),p.Supports[0].Id})Throws(()=>w.PreviewMemberOffset(w.Project,Request() with {AdditionalSourceIds=[other]},OffsetDirection.Negative));
            Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("group offset rejects nonparallel selections and oversized operations before preview allocation",()=>{
            var j=p.Joists[1];var skew=JoistGeometry.Recalculate(j with {Placement=j.Placement! with {End=j.Placement!.End with {Position=.75m}}},p.Supports);
            var q=p with {Joists=p.Joists.SetItem(1,skew)};Throws(()=>MemberOffsets.Validate(q,Request()));
            var many=Enumerable.Range(0,11).Select(i=>p.Joists[0] with {Id=Guid.NewGuid()}).ToImmutableArray();q=p with {Joists=many};
            Throws(()=>MemberOffsets.Validate(q,new(many[0].Id,1000,new(1)){AdditionalSourceIds=many.Skip(1).Select(x=>x.Id).ToImmutableArray()}));
        });
        test("pending multi-copy source cannot apply after an unrelated edit",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=w.Project;var preview=w.PreviewMemberOffset(before,Request(),OffsetDirection.Negative);
            w.AddConstructionLine(new(Guid.NewGuid(),p.Joists[0].PlanId,"Guide",P(0,10),P(120,10)));var after=ProjectStorage.Serialize(w.Project);
            Throws(()=>w.PreviewMemberOffset(before,Request(),OffsetDirection.Negative));Throws(()=>w.ApplyDetailing(preview));Eq(after,ProjectStorage.Serialize(w.Project));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or NotSupportedException){return;}throw new Exception("Expected validation failure.");}
}
