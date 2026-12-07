using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewConnections(IEnumerable<Guid> ids,bool left,bool right,SeatConnection? connection)
    {
        if(!left && !right) throw new ArgumentException("Choose at least one end.");
        connection?.Validate(); var selected=ids.ToHashSet();
        var known=Project.Joists.Select(j=>j.Id).Concat(Supports.Where(s=>s.GirderDetail is not null).Select(s=>s.Id)).ToHashSet();
        if(selected.Count==0 || !selected.IsSubsetOf(known)) throw new ArgumentException("Select joists or detailed girders.");
        EndDetail End(EndDetail e)=>e with {Connection=connection};
        var result=Project with {
            Joists=Project.Joists.Select(j=>!selected.Contains(j.Id)?j:j with {Definition=j.Definition with {
                Left=left?End(j.Definition.Left):j.Definition.Left,Right=right?End(j.Definition.Right):j.Definition.Right,
                LeftTemplate=left?null:j.Definition.LeftTemplate,RightTemplate=right?null:j.Definition.RightTemplate},
                FollowLeftTemplate=left?false:j.FollowLeftTemplate,FollowRightTemplate=right?false:j.FollowRightTemplate}).ToImmutableArray(),
            Supports=Supports.Select(s=>!selected.Contains(s.Id) || s.GirderDetail is null?s:s with {GirderDetail=s.GirderDetail with {Left=left?End(s.GirderDetail.Left):s.GirderDetail.Left,Right=right?End(s.GirderDetail.Right):s.GirderDetail.Right,LeftSection=left?null:s.GirderDetail.LeftSection,RightSection=right?null:s.GirderDetail.RightSection}}).ToImmutableArray()};
        result.Validate();
        return new(Project,result,$"{(connection is null?"Clear":"Replace")} connection records on {selected.Count} members ({(left?"start ":"")}{(right?"end":"")}). Other end values are retained; changed ends detach from templates. Re-mark affected pieces.\n"+(connection is null?"":SeatConnections.Summary(connection)),[]);
    }
    public DetailingPreview PreviewSeatDepthReferences(IEnumerable<Guid> ids,bool left,bool right,SeatDepthRequest request,bool replaceExisting)
    {
        if(!left && !right) throw new ArgumentException("Choose at least one end.");
        var selected=ReferenceMembers(ids); var descriptions=new List<string>();
        var result=Project with {Joists=Project.Joists.Select(j=>
        {
            if(!selected.Contains(j.Id)) return j;
            var d=j.Definition; var changedLeft=false; var changedRight=false;
            foreach(var start in new[] {true,false})
            {
                if(start?!left:!right) continue;
                var end=start?d.Left:d.Right;
                if(!replaceExisting && end.BearingDepth is not null) continue;
                var reference=SeatDepthReferences.Evaluate(d,start,request,Project.Catalog);
                end=end with {BearingDepth=reference.Depth,DepthReference=reference};
                d=start?d with {Left=end,LeftTemplate=null}:d with {Right=end,RightTemplate=null};
                changedLeft|=start; changedRight|=!start;
                descriptions.Add($"{j.PieceMark} {(start?"start":"end")}: {reference.Depth.ToArchitecturalExact()} — {reference.Source}");
            }
            return j with {Definition=d,FollowLeftTemplate=changedLeft?false:j.FollowLeftTemplate,FollowRightTemplate=changedRight?false:j.FollowRightTemplate};
        }).ToImmutableArray()};
        if(descriptions.Count==0) throw new ArgumentException("No ends need changing; enable replacement to revise existing depths.");
        result.Validate();
        return new(Project,result,string.Join("\n",descriptions)+"\nReference depth only; actual bearing condition, connection strength and clearance require review. Changed ends detach from templates. One Undo restores all changes.",[]);
    }
}
