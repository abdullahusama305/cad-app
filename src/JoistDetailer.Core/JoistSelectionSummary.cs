namespace JoistDetailer.Core;

public static class JoistSelectionSummary
{
    /// <summary>Measured perpendicular spacing to a parallel joist on the same bearings; not a design spacing.</summary>
    public static Length? NearestSpacing(ProjectSnapshot project,JoistInstance joist)
    {
        if(joist.Placement is not {} p)return null;
        var supports=project.Supports.ToDictionary(s=>s.Id);
        var (a,b)=DrawingDuplicates.Resolve(joist,supports);var (ux,uy)=DimensionGeometry.Unit(a,b);
        Length? nearest=null;
        foreach(var other in project.Joists)
        {
            if(other.Id==joist.Id || other.PlanId!=joist.PlanId || other.Placement is not {} q)continue;
            if(!((q.Start.SupportId==p.Start.SupportId && q.End.SupportId==p.End.SupportId)||(q.End.SupportId==p.Start.SupportId && q.Start.SupportId==p.End.SupportId)))continue;
            var (c,d)=DrawingDuplicates.Resolve(other,supports);var (vx,vy)=DimensionGeometry.Unit(c,d);
            if(Math.Abs(ux*vy-uy*vx)>.000001m)continue;
            var distance=new Length(JoistGeometry.Round(Math.Abs((c.X-a.X).Inches*uy-(c.Y-a.Y).Inches*ux)));
            if(nearest is null || distance.Inches<nearest.Value.Inches)nearest=distance;
        }
        return nearest;
    }
}
