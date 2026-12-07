using System.Collections.Immutable;
namespace JoistDetailer.Core;
/// <summary>V15/V16 continuation: the selected beam shortens inward from a shared datum; the adjoining beam follows its endpoint.</summary>
public sealed record BeamContinuation(Guid TargetBeamId,bool TargetAtStart,PlanPoint Datum,Length CantileverLength)
{
    public ColumnLink? DatumColumn {get;init;}
    public GridAttachment? DatumGrid {get;init;}
    public PlanPoint Resolve(ProjectSnapshot p,string plan)=>DatumColumn?.Resolve(p.Supports,plan)??DatumGrid?.Resolve(p)??Datum;
}
public static class BeamContinuations
{
    public static IEnumerable<(bool Start,BeamContinuation Connection)> Ends(SupportElement s)
    {if(s.StartContinuation is {} l)yield return(true,l);if(s.EndContinuation is {} r)yield return(false,r);}
    public static IEnumerable<Guid> Related(ProjectSnapshot p,Guid id)=>p.Supports.SelectMany(s=>Ends(s).Where(e=>s.Id==id || e.Connection.TargetBeamId==id).Select(e=>s.Id==id?e.Connection.TargetBeamId:s.Id));
    public static bool Driven(ProjectSnapshot p,Guid id,bool start)=>p.Supports.Any(s=>Ends(s).Any(e=>e.Connection.TargetBeamId==id && e.Connection.TargetAtStart==start));
    public static PlanPoint Datum(ProjectSnapshot p,SupportElement s,bool start)=>(start?s.StartContinuation:s.EndContinuation)?.Resolve(p,s.PlanId)??(start?s.Start:s.End);
    public static ProjectSnapshot Recalculate(ProjectSnapshot p)
    {
        if(!p.Supports.Any(s=>Ends(s).Any()))return p;
        var byId=p.Supports.ToDictionary(s=>s.Id);var driven=new HashSet<(Guid,bool)>();var indegree=byId.Keys.ToDictionary(id=>id,_=>0);
        foreach(var s in p.Supports)foreach(var (start,c) in Ends(s))
        {
            if(s.Kind!=SupportKind.Beam || s.Curve is not null || c.TargetBeamId==s.Id || c.CantileverLength.Inches<0 || c.DatumColumn is not null && c.DatumGrid is not null)throw new ArgumentException("A continuation requires different straight beams, one datum reference and a nonnegative cantilever length.");
            if(!byId.TryGetValue(c.TargetBeamId,out var t) || t.Kind!=SupportKind.Beam || t.Curve is not null || t.PlanId!=s.PlanId)throw new ArgumentException("Continuation target must be an existing straight beam in the same plan.");
            if((start?s.StartColumn:s.EndColumn) is not null || (start?s.StartGrid:s.EndGrid) is not null)throw new ArgumentException("A continuation stores its original column/grid inside the datum; clear the ordinary endpoint link.");
            if((c.TargetAtStart?t.StartColumn:t.EndColumn) is not null || (c.TargetAtStart?t.StartGrid:t.EndGrid) is not null || (c.TargetAtStart?t.StartContinuation:t.EndContinuation) is not null || !driven.Add((t.Id,c.TargetAtStart)))throw new ArgumentException("A beam endpoint can have only one continuation driver and no conflicting endpoint attachment.");
            _=c.Resolve(p,s.PlanId);indegree[t.Id]++;
        }
        var queue=new Queue<Guid>(indegree.Where(k=>k.Value==0).Select(k=>k.Key));var visited=0;
        while(queue.TryDequeue(out var id))
        {
            visited++;var s=byId[id];var a=Datum(p,s,true);var b=Datum(p,s,false);var controls=Ends(s).ToArray();
            if(controls.Length>0)
            {
                var length=JoistGeometry.Distance(a,b);var left=s.StartContinuation?.CantileverLength.Inches??0;var right=s.EndContinuation?.CantileverLength.Inches??0;
                if(left+right>=length.Inches)throw new ArgumentException($"Cantilever lengths remove the whole span of {s.Name}. Reduce them.");
                var (x,y)=DimensionGeometry.Unit(a,b);PlanPoint At(PlanPoint point,decimal inches)=>GridGeometry.Round(new(new(point.X.Inches+x*inches),new(point.Y.Inches+y*inches)));
                s=s with {Start=s.StartContinuation is null?s.Start:At(a,left),End=s.EndContinuation is null?s.End:At(b,-right)};byId[id]=s;
            }
            foreach(var (start,c) in controls)
            {
                var t=byId[c.TargetBeamId];var point=start?s.Start:s.End;byId[t.Id]=c.TargetAtStart?t with {Start=point}:t with {End=point};
                if(--indegree[t.Id]==0)queue.Enqueue(t.Id);
            }
        }
        if(visited!=byId.Count)throw new ArgumentException("Beam continuation links form a cycle. Detach one connection before proceeding.");
        return p with {Supports=p.Supports.Select(s=>byId[s.Id]).ToImmutableArray()};
    }
    public static void Validate(ProjectSnapshot p)
    {
        var resolved=Recalculate(p);if(ReferenceEquals(resolved,p))return;var byId=resolved.Supports.ToDictionary(s=>s.Id);foreach(var s in p.Supports)
        {var next=byId[s.Id];if(s.Start!=next.Start || s.End!=next.End)throw new ArgumentException("Beam continuation coordinates disagree with their recorded datum/length. Recalculate the connection before saving.");}
    }
    public static ProjectSnapshot ReconcileEdits(ProjectSnapshot before,ProjectSnapshot candidate)
    {
        if(!candidate.Supports.Any(s=>Ends(s).Any()))return candidate;
        var oldById=before.Supports.ToDictionary(s=>s.Id);
        var supports=candidate.Supports.Select(s=>
        {
            var old=oldById.GetValueOrDefault(s.Id);if(old is null || !Ends(s).Any())return s;
            var a=Datum(candidate,s,true);var b=Datum(candidate,s,false);var (x,y)=DimensionGeometry.Unit(a,b);
            BeamContinuation? End(bool start)
            {
                var c=start?s.StartContinuation:s.EndContinuation;var oldC=start?old.StartContinuation:old.EndContinuation;var point=start?s.Start:s.End;var oldPoint=start?old.Start:old.End;
                if(c is null || c!=oldC || point==oldPoint)return c;
                var datum=start?a:b;var dx=(point.X-datum.X).Inches;var dy=(point.Y-datum.Y).Inches;
                if(decimal.Abs(-dx*y+dy*x)>.00001m)throw new ArgumentException("Move the continuation endpoint along its datum baseline, or detach the connection first.");
                var length=JoistGeometry.Round((dx*x+dy*y)*(start?1:-1));if(length<0)throw new ArgumentException("Cantilever length must be nonnegative; positive values shorten the selected beam.");return c with {CantileverLength=new(length)};
            }
            return s with {StartContinuation=End(true),EndContinuation=End(false)};
        }).ToImmutableArray();candidate=candidate with {Supports=supports};
        var expected=Recalculate(candidate).Supports.ToDictionary(s=>s.Id);var driven=candidate.Supports.SelectMany(s=>Ends(s).Select(e=>(e.Connection.TargetBeamId,e.Connection.TargetAtStart))).ToHashSet();
        foreach(var s in candidate.Supports)
        {
            var old=oldById.GetValueOrDefault(s.Id);if(old is null)continue;var resolved=expected[s.Id];
            if(driven.Contains((s.Id,true)) && s.Start!=old.Start && s.Start!=resolved.Start || driven.Contains((s.Id,false)) && s.End!=old.End && s.End!=resolved.End)throw new ArgumentException("This endpoint follows another beam. Edit its controlling continuation or detach the link before moving it directly.");
        }
        return candidate;
    }
    public static BeamContinuation? Remap(BeamContinuation? c,IReadOnlyDictionary<Guid,Guid> ids,Func<PlanPoint,PlanPoint> point,Func<ColumnLink?,ColumnLink?> column,Func<GridAttachment?,GridAttachment?> grid)=>c is null?null:c with {TargetBeamId=ids.TryGetValue(c.TargetBeamId,out var target)?target:throw new ArgumentException("Copy the complete connected beam continuation group."),Datum=point(c.Datum),DatumColumn=column(c.DatumColumn),DatumGrid=grid(c.DatumGrid)};
}
