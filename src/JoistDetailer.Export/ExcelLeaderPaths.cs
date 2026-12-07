using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> LeaderPathSheets(ProjectSnapshot p)
    {
        if(!p.Annotations.Any(a=>a.IsLeaderPath))yield break;
        yield return new("Continuous Leaders","Independent drafting geometry; text is optional",["ID","Plan","Text","Point index","X","Y","Font","Height","Rotation","Layer"],
            p.Annotations.Where(a=>a.IsLeaderPath).SelectMany(a=>a.LeaderPoints.Select((point,index)=>new[]{a.Id.ToString(),a.Plan,a.Text,(index+1).ToString(),L(point.X),L(point.Y),a.TextStyle?.Font??"Arial",L(a.TextStyle?.Height??a.DetailTextHeight),N(a.TextRotationDegrees),a.Layer})));
    }
}
