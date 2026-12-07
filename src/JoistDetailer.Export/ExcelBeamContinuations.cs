using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> BeamContinuationSheets(ProjectSnapshot p)
    {
        if(!p.Supports.Any(s=>BeamContinuations.Ends(s).Any()))yield break;
        yield return new("Beam Continuations","Positive inward lengths shorten the controller; the adjoining beam endpoint follows. Entered drafting connection, no capacity check.",
            ["Plan","Controller","End","Following beam","Following end","Cantilever length","Datum X","Datum Y","Actual X","Actual Y","Datum column","Datum grid"],
            p.Supports.SelectMany(s=>BeamContinuations.Ends(s).Select(e=>{var c=e.Connection;var datum=c.Resolve(p,s.PlanId);var point=e.Start?s.Start:s.End;return new[]{s.PlanId,s.Name,e.Start?"Left/start":"Right/end",p.Supports.Single(t=>t.Id==c.TargetBeamId).Name,c.TargetAtStart?"Start":"End",L(c.CantileverLength),L(datum.X),L(datum.Y),L(point.X),L(point.Y),c.DatumColumn?.ColumnId.ToString()??"",c.DatumGrid?.ReferenceSystemId.ToString()??""};})));
    }
}
