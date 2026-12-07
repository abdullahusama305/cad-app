using System.Collections.Immutable;

namespace JoistDetailer.Core;

public static class JoistRunLayout
{
    public static ImmutableArray<JoistPlacement> CreateStations(SupportElement start,SupportElement end,
        Length firstStart,Length firstEnd,Length stepStart,Length stepEnd,int count)
    {
        if(count is <1 or >1000) throw new ArgumentException("Create between 1 and 1000 joists per run.");
        if(start.Kind==SupportKind.Column || end.Kind==SupportKind.Column || start.Id==end.Id || start.PlanId!=end.PlanId)
            throw new ArgumentException("Choose two different bearing segments in the same plan.");
        if(count>1 && stepStart==Length.Zero && stepEnd==Length.Zero) throw new ArgumentException("Repeated joists require a nonzero station step.");
        var placements=Enumerable.Range(0,count).Select(i=>new JoistPlacement(
            new(start.Id,0) {DistanceFromStart=firstStart+stepStart*i},
            new(end.Id,0) {DistanceFromStart=firstEnd+stepEnd*i})).ToImmutableArray();
        foreach(var placement in placements) {placement.Validate([start,end],start.PlanId); _=JoistGeometry.DeriveSkew(placement,[start,end],start.PlanId);}
        return placements;
    }
    public static ImmutableArray<JoistPlacement> Create(SupportElement start,SupportElement end,
        Length firstCoordinate,Length spacing,int count,OffsetDirection direction)
    {
        if (count is < 1 or > 1000) throw new ArgumentException("Create between 1 and 1000 joists per run.");
        if (spacing.Inches <= 0) throw new ArgumentException("Joist spacing must be positive.");
        if (!Enum.IsDefined(direction)) throw new ArgumentException("Choose a run direction.");
        if (start.Id == end.Id || start.PlanId != end.PlanId)
            throw new ArgumentException("Choose two different supports in the same plan.");
        if ((start.Start.Y == start.End.Y) != (end.Start.Y == end.End.Y))
            throw new ArgumentException("Joist runs require parallel bearing supports.");
        var placements = ImmutableArray.CreateBuilder<JoistPlacement>(count);
        for (var i = 0; i < count; i++)
        {
            var coordinate = firstCoordinate + spacing * (i * (int)direction);
            var placement = new JoistPlacement(PlacementOperations.AtCoordinate(start,coordinate),
                PlacementOperations.AtCoordinate(end,coordinate));
            // Resolves extent, skew, coincident bearing line and plan restrictions.
            placement.Validate([start,end],start.PlanId);
            placements.Add(placement);
        }
        return placements.ToImmutable();
    }
}
