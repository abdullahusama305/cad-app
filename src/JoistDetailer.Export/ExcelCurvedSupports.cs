using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> CurvedSupportSheets(ProjectSnapshot p)
    {
        var rows=p.Supports.Where(s=>s.Curve is not null).ToArray();if(rows.Length==0)yield break;
        yield return new("Curved Supports","Circular plan drafting; signed sweep CCW positive. Stations follow centerline arc length. No arch capacity check.",
            ["Plan","Member","Kind","Center X","Center Y","Radius","Start degrees","Sweep degrees","Arc length","Chord length","Left bearing","Right bearing"],
            rows.Select(s=>{var a=s.Curve!;return new[]{s.PlanId,s.Name,s.Kind.ToString(),L(a.Center.X),L(a.Center.Y),L(a.Radius),N(a.StartAngleDegrees),N(a.SweepDegrees),L(a.Length),L(JoistGeometry.Distance(s.Start,s.End)),s.StartColumn?.ColumnId.ToString()??s.StartGrid?.ReferenceSystemId.ToString()??"Free",s.EndColumn?.ColumnId.ToString()??s.EndGrid?.ReferenceSystemId.ToString()??"Free"};}));
    }
}
