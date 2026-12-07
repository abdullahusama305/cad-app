using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> DraftPathSheets(ProjectSnapshot p)
    {
        var paths=p.Annotations.Where(a=>!a.DraftIntermediatePoints.IsEmpty || !a.CloudVertices.IsEmpty).ToArray();if(paths.Length==0)yield break;
        yield return new("Drafting Paths","Stored drawing vertices and layers; independent of framing quantities",["ID","Plan","Kind","Layer","Closed","Vertex","X","Y","Cloud segment length"],paths.SelectMany(a=>(a.Kind==AnnotationKind.RevisionCloud?a.CloudVertices:DraftPrimitives.Vertices(a)).Select((point,i)=>new[]{a.Id.ToString(),a.Plan,a.Kind.ToString(),a.Layer,(a.Kind==AnnotationKind.RevisionCloud||a.DraftClosed).ToString(),(i+1).ToString(),L(point.X),L(point.Y),a.Kind==AnnotationKind.RevisionCloud?L(a.CloudArcSpan):""})));
    }
}
