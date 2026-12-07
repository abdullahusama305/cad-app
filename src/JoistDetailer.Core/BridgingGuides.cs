using System.Collections.Immutable;
namespace JoistDetailer.Core;
public sealed record BridgingGuide(Guid MemberId,int MinimumRows,ImmutableArray<Length> Stations,ImmutableArray<PlanPoint> Points);
public static class BridgingGuides
{
    public const string Scope="Green dots: SJI 2020 minimum-row reference points; chord spacing, uplift and erection require review.";
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectSnapshot,ImmutableDictionary<Guid,BridgingGuide>> cache=new();
    public static ImmutableDictionary<Guid,BridgingGuide> For(ProjectSnapshot p)=>cache.GetValue(p,Build);
    private static ImmutableDictionary<Guid,BridgingGuide> Build(ProjectSnapshot p)
    {
        var result=ImmutableDictionary.CreateBuilder<Guid,BridgingGuide>();
        foreach(var j in p.Joists.Where(j=>j.Placement is not null && !JoistGeometry.IsSpecial(j.Definition) && j.Definition.TableInputs?.SpanAdjustment.Inches is null or 0))
        {
            try
            {
                if(j.Definition.ReferenceLength.Inches>720)continue;
                var rows=BridgingReferences.MinimumRows(j.Definition.Designation,j.Definition.ReferenceLength);
                var ends=PlacementOperations.Resolve(j.Placement!,p.Supports,j.PlanId);
                var stations=Enumerable.Range(1,rows).Select(i=>new Length(j.Definition.ReferenceLength.Inches*i/(rows+1))).ToImmutableArray();
                result[j.Id]=new(j.Id,rows,stations,stations.Select(s=>JoistGeometry.AtStation(ends.Start,ends.End,s)).ToImmutableArray());
            }
            catch(ArgumentException){/* Unknown names/unsupported spans never receive invented reference points. */}
        }
        return result.ToImmutable();
    }
}
