using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>Sheet organization and recorded elevations, separate from structural geometry.</summary>
public sealed record DrawingPlan(Guid Id,string Name,string Title,string SheetNumber,string Revision)
{
    public Guid? ReferenceSystemId { get; init; }
    public Length? Elevation { get; init; }
    public int? ScaleDenominator { get; init; }
    public SheetSize? SheetSize { get; init; }
    public SheetOrientation? Orientation { get; init; }
    public ProjectSettings Settings(ProjectSettings defaults)=>defaults with {
        DrawingScaleDenominator=ScaleDenominator ?? defaults.DrawingScaleDenominator,
        SheetSize=SheetSize ?? defaults.SheetSize,SheetOrientation=Orientation ?? defaults.SheetOrientation };
    internal void Validate(ProjectSnapshot project,HashSet<Guid> ids)
    {
        if(Id==Guid.Empty || !ids.Add(Id)) throw new ArgumentException("Every plan needs a unique nonempty ID.");
        foreach(var value in new[] {Name,Title,SheetNumber,Revision})
            if(value is null || value.Length>200 || value.Any(char.IsControl)) throw new ArgumentException("Plan fields must be at most 200 characters without control characters.");
        if(string.IsNullOrWhiteSpace(Name) || Name!=Name.Trim() || string.Equals(Name,"All plans",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Enter a plan name without leading/trailing whitespace.");
        if(ReferenceSystemId is {} id && !project.ReferenceSystems.Any(s=>s.Id==id)) throw new ArgumentException("A plan uses this reference system. Change its sheet settings before deleting it.");
        Settings(project.Settings).Validate();
    }
}
public static class DrawingPlans
{
    public static ImmutableArray<string> Names(ProjectSnapshot p)=>p.Plans.Select(x=>x.Name).Concat(p.Joists.Select(x=>x.PlanId))
        .Concat(p.ConstructionLines.Select(x=>x.PlanId)).Concat(p.Supports.Select(x=>x.PlanId)).Concat(p.Annotations.Select(x=>x.Plan)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToImmutableArray();
    public static DrawingPlan? Find(ProjectSnapshot p,string? name)=>p.Plans.FirstOrDefault(x=>x.Name==name);
}
