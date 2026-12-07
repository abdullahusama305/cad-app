using System.Collections.Immutable;

namespace JoistDetailer.Core;
public sealed record GridAttachment(Guid ReferenceSystemId,Guid XAxisId,Guid YAxisId,PlanPoint Offset)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int IntersectionIndex {get;init;}
    public PlanPoint Resolve(ProjectSnapshot project)
    {
        var system = project.ReferenceSystems.SingleOrDefault(s => s.Id == ReferenceSystemId)
            ?? throw new ArgumentException("A support is attached to this reference system. Detach it before deleting the system.");
        var x = system.Axes.SingleOrDefault(a => a.Id == XAxisId && a.Family == GridAxisFamily.X);
        var y = system.Axes.SingleOrDefault(a => a.Id == YAxisId && a.Family == GridAxisFamily.Y);
        if (x is null || y is null) throw new ArgumentException("A support is attached to these axes. Detach it before deleting the axes.");
        var points=GridGeometry.Intersections(x,y,false);var point=IntersectionIndex>=0 && IntersectionIndex<points.Length?points[IntersectionIndex]:throw new ArgumentException("Attached grid axes must retain the selected intersection branch.");
        var offset=GridGeometry.Round(new PlanTransform(x.Transform.Degrees,default).Apply(Offset));
        return new(point.X+offset.X,point.Y+offset.Y);
    }
}
public static class GridAttachments
{
    public static ProjectSnapshot Recalculate(ProjectSnapshot project)
    {
        if (!project.Supports.Any(s => s.StartContinuation is not null || s.EndContinuation is not null || s.Intersection is not null || s.StartGrid is not null || s.EndGrid is not null || s.StartColumn is not null || s.EndColumn is not null)) return project;
        var supports = project.Supports.Select(s =>
        {
            var start = s.Intersection?.Resolve(project,s.PlanId) ?? s.StartGrid?.Resolve(project) ?? s.Start;
            var end = s.Kind == SupportKind.Column ? start : s.EndGrid?.Resolve(project) ?? s.End;
            return s with { Start = start,End = end };
        }).ToImmutableArray();
        supports = supports.Select(s => s with { Start = s.StartColumn?.Resolve(supports,s.PlanId) ?? s.Start,End = s.EndColumn?.Resolve(supports,s.PlanId) ?? s.End }).ToImmutableArray();
        supports = BeamContinuations.Recalculate(project with {Supports=supports}).Supports;
        var joists = project.Joists.Select(j => JoistGeometry.Recalculate(j,supports)).ToImmutableArray();
        return project with { Supports = supports,Joists = joists };
    }
}
