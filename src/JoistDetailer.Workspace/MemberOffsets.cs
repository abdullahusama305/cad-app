using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public enum ItemOffsetRoute { None, Axis, Construction, Beam, Joist }
public sealed record MemberOffsetRequest(Guid SourceId,int Count,Length Spacing,bool ToJoists=false,
    Guid? StartBearing=null,Guid? EndBearing=null,JoistDefinition? JoistProperties=null)
{
    // Transient selection, never persisted. All selected sources share the reference member's offset vector.
    public ImmutableArray<Guid> AdditionalSourceIds { get; init; } = [];
}

public static class MemberOffsets
{
    public static ItemOffsetRoute Route(ProjectSnapshot p,IReadOnlyCollection<Guid> selected,Guid? axis,Guid? construction)
    {
        if(selected.Count>1)return selected.All(id=>p.Joists.Any(j=>j.Id==id && j.Placement is not null))?ItemOffsetRoute.Joist:ItemOffsetRoute.None;
        if(selected.Count==1)
        {
            var id=selected.Single();
            if(p.Joists.Any(j=>j.Id==id && j.Placement is not null))return ItemOffsetRoute.Joist;
            return p.Supports.Any(s=>s.Id==id && s.Kind==SupportKind.Beam)?ItemOffsetRoute.Beam:ItemOffsetRoute.None;
        }
        if(construction is {} c && p.ConstructionLines.Any(l=>l.Id==c))return ItemOffsetRoute.Construction;
        return axis is {} a && p.ReferenceSystems.Any(s=>s.Axes.Any(x=>x.Id==a))?ItemOffsetRoute.Axis:ItemOffsetRoute.None;
    }
    public static (PlanPoint Start,PlanPoint End,string Plan,string Name,bool IsJoist) Source(ProjectSnapshot p,Guid id)
    {
        if(p.Joists.FirstOrDefault(j=>j.Id==id && j.Placement is not null) is {} joist)
        {var e=PlacementOperations.Resolve(joist.Placement!,p.Supports,joist.PlanId);return(e.Start,e.End,joist.PlanId,joist.PieceMark,true);}
        var beam=p.Supports.SingleOrDefault(s=>s.Id==id && s.Kind==SupportKind.Beam)??throw new ArgumentException("Select one placed joist or beam for Item Offset.");
        if(beam.Curve is not null)throw new ArgumentException("Use Move/Copy or Angular Offset for curved beams; parallel Item Offset requires a straight reference line.");
        return(beam.Start,beam.End,beam.PlanId,beam.Name,false);
    }
    public static void Validate(ProjectSnapshot p,MemberOffsetRequest request)
    {
        var source=Source(p,request.SourceId);
        if(request.Count is <1 or >1000 || request.Spacing.Inches<=0)throw new ArgumentException("Enter 1–1000 items and a positive distance between items.");
        var ids=Sources(request);
        if((long)ids.Length*request.Count>10000)throw new ArgumentException("Limit each offset to 10,000 new members.");
        if(ids.Length>1)
        {
            if(!source.IsJoist)throw new ArgumentException("Select only placed joists for a group offset.");
            var (x,y)=DimensionGeometry.Unit(source.Start,source.End);
            foreach(var id in ids.Skip(1))
            {
                var other=Source(p,id);var (ox,oy)=DimensionGeometry.Unit(other.Start,other.End);
                if(!other.IsJoist || other.Plan!=source.Plan || decimal.Abs(x*oy-y*ox)>.000001m)
                    throw new ArgumentException("Select parallel joists in one plan for Item Offset. Use Move / copy members for another arrangement.");
            }
        }
        if(request.ToJoists && !source.IsJoist)
        {
            if(request.JoistProperties is null || request.StartBearing is null || request.EndBearing is null)throw new ArgumentException("Choose both bearing supports and the new joist properties.");
            if(request.StartBearing==request.EndBearing || request.StartBearing==request.SourceId || request.EndBearing==request.SourceId)throw new ArgumentException("Choose two different supports other than the source beam.");
            foreach(var id in new[]{request.StartBearing,request.EndBearing})
                if(!p.Supports.Any(s=>s.Id==id && s.Kind!=SupportKind.Column && s.PlanId==source.Plan))throw new ArgumentException("Both bearings must be existing beam or wall segments in the source plan.");
        }
    }
    public static ImmutableArray<Guid> Sources(MemberOffsetRequest request)
    {
        if(request.AdditionalSourceIds.IsDefault)throw new ArgumentException("Choose a valid offset selection.");
        var ids=ImmutableArray.Create(request.SourceId).AddRange(request.AdditionalSourceIds);
        if(ids.Any(id=>id==Guid.Empty) || ids.Distinct().Count()!=ids.Length)throw new ArgumentException("Choose each offset source once.");
        return ids;
    }
    public static decimal SideDistance(ProjectSnapshot p,Guid id,PlanPoint point)
    {var s=Source(p,id);var (x,y)=DimensionGeometry.Unit(s.Start,s.End);return -(point.X-s.Start.X).Inches*y+(point.Y-s.Start.Y).Inches*x;}
    public static PlanPoint Step(ProjectSnapshot p,MemberOffsetRequest request,OffsetDirection side)
    {
        Validate(p,request);if(!Enum.IsDefined(side))throw new ArgumentException("Choose a known offset side.");
        var s=Source(p,request.SourceId);var (x,y)=DimensionGeometry.Unit(s.Start,s.End);
        return GridGeometry.Round(new(new(-y*request.Spacing.Inches*(int)side),new(x*request.Spacing.Inches*(int)side)));
    }
    public static ImmutableArray<DraftSegment> PreviewLines(ProjectSnapshot p,MemberOffsetRequest request,OffsetDirection side)
    {
        var d=Step(p,request,side);
        var sources=Sources(request).Select(id=>Source(p,id)).ToArray();
        PlanPoint At(PlanPoint q,int i)=>new(q.X+d.X*i,q.Y+d.Y*i);
        return Enumerable.Range(1,request.Count).SelectMany(i=>sources.Select(s=>new DraftSegment(At(s.Start,i),At(s.End,i)))).ToImmutableArray();
    }
}

public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewMemberOffset(ProjectSnapshot source,MemberOffsetRequest request,OffsetDirection side)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The drawing changed. Start Item Offset again.");
        var step=MemberOffsets.Step(Project,request,side);var member=MemberOffsets.Source(Project,request.SourceId);
        return request.ToJoists && !member.IsJoist
            ?PreviewBeamToJoists(request.SourceId,request.StartBearing!.Value,request.EndBearing!.Value,request.JoistProperties!,step,step,request.Count,false)
            :PreviewModelTransform(MemberOffsets.Sources(request),step,true,request.Count,false);
    }
}

public static class JoistRepeatDraft
{
    public static JoistRunDraft FromSelection(ProjectSnapshot p,JoistRunDraft previous,JoistInstance joist)
    {
        var placement=joist.Placement??throw new ArgumentException("Place the selected joist before repeating it.");
        var a=p.Supports.Single(s=>s.Id==placement.Start.SupportId);var b=p.Supports.Single(s=>s.Id==placement.End.SupportId);
        var draft=previous with {StartSupportId=a.Id,EndSupportId=b.Id,TemplateJoistId=joist.Id,
            StartNormalOffset=placement.Start.NormalOffset.ToArchitecturalExact(),EndNormalOffset=placement.End.NormalOffset.ToArchitecturalExact()};
        if(previous.UseStations)
        {
            Length Station(SupportElement s,SupportAttachment at)=>at.DistanceFromStart??CurvedSupports.Length(s)*at.Position;
            draft.StartStation=(Station(a,placement.Start)+Length.Parse(previous.StartStep)).ToArchitecturalExact();
            draft.EndStation=(Station(b,placement.End)+Length.Parse(previous.EndStep)).ToArchitecturalExact();
        }
        else
        {
            var e=PlacementOperations.Resolve(placement,p.Supports,joist.PlanId);
            if(a.Curve is not null || b.Curve is not null)throw new ArgumentException("Repeat curved bearings with Separate support stations / skew run.");
            var horizontal=a.Start.Y==a.End.Y && b.Start.Y==b.End.Y;var vertical=a.Start.X==a.End.X && b.Start.X==b.End.X;
            if(!horizontal && !vertical)throw new ArgumentException("Repeat angled bearings with Separate support stations / skew run.");
            var start=horizontal?e.Start.X:e.Start.Y;var end=horizontal?e.End.X:e.End.Y;
            if(start!=end)throw new ArgumentException("Repeat this skew joist with Separate support stations / skew run to preserve both end positions.");
            draft.FirstCoordinate=(start+Length.Parse(previous.Spacing)*(int)previous.Direction).ToArchitecturalExact();
        }
        return draft;
    }
}
