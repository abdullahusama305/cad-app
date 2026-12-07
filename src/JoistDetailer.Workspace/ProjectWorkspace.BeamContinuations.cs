using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewBeamContinuation(Guid controllerId,bool start,Guid targetId,Length length)
    {
        var s=Supports.Single(x=>x.Id==controllerId);var target=Supports.Single(x=>x.Id==targetId);var existing=start?s.StartContinuation:s.EndContinuation;
        if(s.Kind!=SupportKind.Beam || target.Kind!=SupportKind.Beam || s.Curve is not null || target.Curve is not null || s.PlanId!=target.PlanId || s.Id==target.Id || length.Inches<0)throw new ArgumentException("Choose two different straight beams in the same plan and a nonnegative cantilever length.");
        if(existing is not null && existing.TargetBeamId!=targetId)throw new ArgumentException("Detach the existing continuation before choosing another target beam.");
        var datum=BeamContinuations.Datum(Project,s,start);bool Same(PlanPoint point)=>JoistGeometry.Distance(point,datum).Inches<=.00001m;
        var atStart=existing?.TargetAtStart??(Same(target.Start)?true:Same(target.End)?false:throw new ArgumentException("The beams must share the original endpoint/column before creating a continuation."));
        if(existing is null)
        {
            var other=start?s.End:s.Start;var opposite=atStart?target.End:target.Start;var (x,y)=DimensionGeometry.Unit(datum,other);var dx=(opposite.X-datum.X).Inches;var dy=(opposite.Y-datum.Y).Inches;
            if(decimal.Abs(-dx*y+dy*x)>.00001m || dx*x+dy*y>=0)throw new ArgumentException("The adjoining beam must continue along the opposite side of the shared endpoint.");
        }
        var c=existing is null?new BeamContinuation(targetId,atStart,datum,length){DatumColumn=start?s.StartColumn:s.EndColumn,DatumGrid=start?s.StartGrid:s.EndGrid}:existing with {CantileverLength=length};
        s=start?s with {StartContinuation=c,StartColumn=null,StartGrid=null}:s with {EndContinuation=c,EndColumn=null,EndGrid=null};
        target=atStart?target with {StartColumn=null,StartGrid=null}:target with {EndColumn=null,EndGrid=null};
        return ContinuationPreview(Project with {Supports=Supports.Select(x=>x.Id==s.Id?s:x.Id==target.Id?target:x).ToImmutableArray()},$"Attach {s.Name} {(start?"left/start":"right/end")} to {target.Name}. Positive {length.ToArchitecturalExact()} shortens {s.Name}; {target.Name} follows its shared endpoint. The original datum remains recorded.");
    }
    public DetailingPreview PreviewCantileverUpdate(IEnumerable<Guid> ids,bool left,Length leftLength,bool right,Length rightLength)
    {
        var selected=ids.ToHashSet();if(selected.Count==0 || selected.Except(Supports.Where(s=>s.Kind==SupportKind.Beam).Select(s=>s.Id)).Any() || !left&&!right || left&&leftLength.Inches<0 || right&&rightLength.Inches<0)throw new ArgumentException("Select beams, check at least one end and enter nonnegative cantilever lengths.");
        var count=0;var supports=Supports.Select(s=>{if(!selected.Contains(s.Id))return s;var l=s.StartContinuation;var r=s.EndContinuation;if(left&&l is not null){l=l with {CantileverLength=leftLength};count++;}if(right&&r is not null){r=r with {CantileverLength=rightLength};count++;}return s with {StartContinuation=l,EndContinuation=r};}).ToImmutableArray();
        if(count==0)throw new ArgumentException("The selected ends have no beam continuations. Attach an adjoining beam first.");
        return ContinuationPreview(Project with {Supports=supports},$"Update {count} connected ends. Positive values shorten the selected beam from its original datum; adjoining beam endpoints follow. Unconnected ends remain unchanged.");
    }
    public DetailingPreview PreviewDetachBeamContinuation(Guid controllerId,bool start)
    {
        var s=Supports.Single(s=>s.Id==controllerId);if((start?s.StartContinuation:s.EndContinuation) is null)throw new ArgumentException("This endpoint has no continuation.");
        var next=start?s with {StartContinuation=null}:s with {EndContinuation=null};return ContinuationPreview(Project with {Supports=Supports.Replace(s,next)},"Detach the continuation. Both current endpoints remain fixed as free geometry; the prior datum link is removed.");
    }
    private DetailingPreview ContinuationPreview(ProjectSnapshot candidate,string description)
    {var result=NormalizeGeometry(candidate);result.Validate();_=BomProjection.BuildDraft(result);return new(Project,result,description+" Connected joists and review status recalculate; one Undo restores the complete edit.",[]);}
}
