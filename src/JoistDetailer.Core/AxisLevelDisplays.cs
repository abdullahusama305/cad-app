using System.Collections.Immutable;
namespace JoistDetailer.Core;

public sealed record AxisLevelDisplay(Guid AxisId,string Plan,Length? Start,Length? End,PlanPoint? StartBubbleOffset,PlanPoint? EndBubbleOffset);
/// <summary>Plan-specific drawing extents and bubbles; structural intersections continue to use the original axis.</summary>
public static class AxisLevelDisplays
{
    public static GridAxis ForPlan(ProjectSnapshot p,GridAxis axis,string? plan)
    {
        var row=p.AxisLevelDisplays.FirstOrDefault(r=>r.AxisId==axis.Id&&r.Plan==plan);return row is null?axis:axis with {Start=row.Start??axis.Start,End=row.End??axis.End,StartBubbleOffset=row.StartBubbleOffset??axis.StartBubbleOffset,EndBubbleOffset=row.EndBubbleOffset??axis.EndBubbleOffset};
    }
    public static ProjectSnapshot Set(ProjectSnapshot p,AxisLevelDisplay row)
    {
        var rows=p.AxisLevelDisplays.Where(r=>r.AxisId!=row.AxisId||r.Plan!=row.Plan).ToImmutableArray();var next=p with {AxisLevelDisplays=rows.Add(row)};Validate(next);return next;
    }
    public static ProjectSnapshot Clear(ProjectSnapshot p,Guid id,string plan)=>p with {AxisLevelDisplays=p.AxisLevelDisplays.Where(r=>r.AxisId!=id||r.Plan!=plan).ToImmutableArray()};
    public static void Validate(ProjectSnapshot p)
    {
        if(p.AxisLevelDisplays.IsDefault)throw new ArgumentException("Axis level display rows must be initialized.");var keys=new HashSet<(Guid,string)>();var plans=DrawingPlans.Names(p);
        foreach(var row in p.AxisLevelDisplays)
        {
            if(row is null||!keys.Add((row.AxisId,row.Plan))||!plans.Contains(row.Plan,StringComparer.Ordinal))throw new ArgumentException("Axis displays need one unique row per axis and existing level.");
            var axis=p.ReferenceSystems.SelectMany(s=>s.Axes).FirstOrDefault(a=>a.Id==row.AxisId)??throw new ArgumentException("Axis display references a missing axis.");
            if(axis.Curve is not null && (row.Start is not null || row.End is not null))throw new ArgumentException("Arched axes use their arc angles for extents. Their bubble positions can vary by level.");
            ForPlan(p,axis,row.Plan).Validate();
        }
    }
    public static ProjectSnapshot Prune(ProjectSnapshot p)
    {
        if(p.AxisLevelDisplays.IsDefaultOrEmpty)return p;var ids=p.ReferenceSystems.SelectMany(s=>s.Axes).Select(a=>a.Id).ToHashSet();var plans=DrawingPlans.Names(p).ToHashSet(StringComparer.Ordinal);
        var rows=p.AxisLevelDisplays.Where(r=>ids.Contains(r.AxisId)&&plans.Contains(r.Plan)).ToImmutableArray();return rows.Length==p.AxisLevelDisplays.Length?p:p with {AxisLevelDisplays=rows};
    }
    public static ImmutableArray<AxisLevelDisplay> Remap(ProjectSnapshot p,IReadOnlyDictionary<Guid,Guid> map,string source,string destination)=>p.AxisLevelDisplays.Where(r=>r.Plan==source&&map.ContainsKey(r.AxisId)).Select(r=>r with {AxisId=map[r.AxisId],Plan=destination}).ToImmutableArray();
}
