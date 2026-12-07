using System.Collections.Immutable;

namespace JoistDetailer.Core;

public sealed record ElementVisibilityOverride(Guid ElementId,ImmutableArray<string> HiddenPlans);

/// <summary>Per-level drawing suppression. Ownership, attachment geometry, quantities and engineering inputs are unchanged.</summary>
public static class DrawingVisibility
{
    public static bool IsEligible(ProjectSnapshot p,Guid id)=>p.ReferenceSystems.Any(r=>r.Axes.Any(a=>a.Id==id))||p.ConstructionLines.Any(c=>c.Id==id)||p.Supports.Any(s=>s.Id==id)||p.Joists.Any(j=>j.Id==id);
    public static ImmutableArray<string> ApplicablePlans(ProjectSnapshot p,Guid id)
    {
        if(p.ReferenceSystems.Any(r=>r.Axes.Any(a=>a.Id==id)))return DrawingPlans.Names(p);
        if(p.ConstructionLines.FirstOrDefault(c=>c.Id==id) is {} c)return [c.PlanId];
        if(p.Supports.FirstOrDefault(s=>s.Id==id) is {} s)return [s.PlanId];
        if(p.Joists.FirstOrDefault(j=>j.Id==id) is {} j)return [j.PlanId];
        return [];
    }
    public static bool Visible(ProjectSnapshot p,Guid id,string? plan)=>plan is null||!p.ElementVisibility.Any(v=>v.ElementId==id&&v.HiddenPlans.Contains(plan,StringComparer.Ordinal));
    public static void Validate(ProjectSnapshot p)
    {
        if(p.ElementVisibility.IsDefault)throw new ArgumentException("Element visibility must be initialized.");
        var ids=new HashSet<Guid>();
        foreach(var row in p.ElementVisibility)
        {
            if(row is null||row.ElementId==Guid.Empty||!ids.Add(row.ElementId)||!IsEligible(p,row.ElementId))throw new ArgumentException("Display management must reference a unique existing axis, construction line or structural member.");
            var plans=ApplicablePlans(p,row.ElementId);
            if(row.HiddenPlans.IsDefaultOrEmpty||row.HiddenPlans.Distinct(StringComparer.Ordinal).Count()!=row.HiddenPlans.Length||row.HiddenPlans.Any(name=>!plans.Contains(name,StringComparer.Ordinal)))throw new ArgumentException("Hidden levels must be distinct existing levels applicable to the selected element.");
        }
    }
    public static ProjectSnapshot SetHidden(ProjectSnapshot p,Guid id,IEnumerable<string> hiddenPlans)
    {
        if(!IsEligible(p,id))throw new ArgumentException("Choose an axis, construction line or structural member.");
        var names=hiddenPlans.Order(StringComparer.Ordinal).ToImmutableArray();var rows=p.ElementVisibility.Where(v=>v.ElementId!=id).ToImmutableArray();
        var result=p with {ElementVisibility=names.IsEmpty?rows:rows.Add(new(id,names))};Validate(result);return result;
    }
    /// <summary>Explicit cleanup after an edit deletes/moves objects or levels. Loading a file never calls this helper.</summary>
    public static ProjectSnapshot Prune(ProjectSnapshot p)
    {
        p=AxisLevelDisplays.Prune(p);
        if(p.ElementVisibility.IsDefaultOrEmpty)return p;
        var rows=p.ElementVisibility.Where(v=>IsEligible(p,v.ElementId)).Select(v=>v with {HiddenPlans=v.HiddenPlans.Where(ApplicablePlans(p,v.ElementId).Contains).ToImmutableArray()}).Where(v=>!v.HiddenPlans.IsEmpty).ToImmutableArray();
        return rows.Length==p.ElementVisibility.Length&&rows.Zip(p.ElementVisibility).All(pair=>pair.First.HiddenPlans.SequenceEqual(pair.Second.HiddenPlans))?p:p with {ElementVisibility=rows};
    }
    /// <summary>Copies only a source level's hidden state to newly mapped IDs, not unrelated source levels.</summary>
    public static ImmutableArray<ElementVisibilityOverride> Remap(ProjectSnapshot source,ProjectSnapshot target,IReadOnlyDictionary<Guid,Guid> idMap,string sourcePlan,string destinationPlan)=>
        source.ElementVisibility.Where(v=>idMap.ContainsKey(v.ElementId)&&v.HiddenPlans.Contains(sourcePlan,StringComparer.Ordinal)&&ApplicablePlans(target,idMap[v.ElementId]).Contains(destinationPlan,StringComparer.Ordinal)).Select(v=>new ElementVisibilityOverride(idMap[v.ElementId],[destinationPlan])).ToImmutableArray();
    public static string Label(ProjectSnapshot p,Guid id)=>p.ReferenceSystems.SelectMany(r=>r.Axes).FirstOrDefault(a=>a.Id==id) is {} a?"Axis "+a.Name:p.ConstructionLines.FirstOrDefault(c=>c.Id==id) is {} c?"Construction line "+c.Name:p.Supports.FirstOrDefault(s=>s.Id==id) is {} s?s.Kind+" "+s.Name:p.Joists.FirstOrDefault(j=>j.Id==id) is {} j?"Joist "+j.PieceMark:"Missing element";
}
