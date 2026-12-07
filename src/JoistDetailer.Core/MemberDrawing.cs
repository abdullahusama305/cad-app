using System.Globalization;
using System.Collections.Immutable;
namespace JoistDetailer.Core;
/// <summary>Presentation-only centered shortening. Physical spans, bearings and piece identities remain exact.</summary>
public static class MemberDrawing
{
    public static void Validate(decimal? percent)
    {if(percent is {} p && (p is <=0 or >100 || decimal.Round(p,3)!=p))throw new ArgumentException("Drawn length must be greater than 0% and at most 100%, with up to three decimal places.");}
    public static decimal? Parse(string text)
    {if(string.IsNullOrWhiteSpace(text))return null;var p=decimal.Parse(text.Trim().TrimEnd('%').Trim(),CultureInfo.InvariantCulture);Validate(p);return p==100?null:p;}
    public static (PlanPoint Start,PlanPoint End) Trim(PlanPoint start,PlanPoint end,decimal? percent)
    {Validate(percent);var inset=(100m-(percent??100m))/200m;PlanPoint At(decimal t)=>new(start.X+(end.X-start.X)*t,start.Y+(end.Y-start.Y)*t);return(At(inset),At(1-inset));}
    public static (PlanPoint Start,PlanPoint End) Joist(JoistInstance j,ImmutableArray<SupportElement> supports)
    {var points=PlacementOperations.Resolve(j.Placement??throw new ArgumentException("Place this joist before drawing it."),supports,j.PlanId);return Trim(points.Start,points.End,j.DrawnLengthPercent);}
    public static bool VisibleStation(SupportElement s,Length station)
    {var span=GirderDetailing.Span(s);var inset=span*((100m-(s.DrawnLengthPercent??100m))/200m);return station.Inches>=inset.Inches && station.Inches<=(span-inset).Inches;}
}
