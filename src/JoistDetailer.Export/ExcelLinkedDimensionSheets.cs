using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> LinkedDimensionSheets(ProjectSnapshot p)
    {
        if(p.Annotations.Any(a=>a.IsLinkedDimension))yield return new("Linked Dimensions","Live drawing references and measured geometry; no structural sizing",["ID","Plan","Kind","Reference index","Reference ID","Segment index (zero based)","Reference name","Label/station X","Label/station Y","Current labels","Current measurements","Text height","Tracking angle degrees","Free start X","Free start Y"],
            p.Annotations.Where(a=>a.IsLinkedDimension).SelectMany(a=>a.DimensionLineReferences.Select((r,i)=>new[]{a.Id.ToString(),a.Plan,a.Kind.ToString(),(i+1).ToString(),r.ElementId.ToString(),r.SegmentIndex.ToString(),LinkedDimensions.Resolve(p,a.Plan,r).Name,L(a.Start.X),L(a.Start.Y),string.Join("; ",a.Geometry(p).Labels.Select(l=>l.Text)),string.Join("; ",a.Geometry(p).Dimensions.Select(d=>d.DisplayText)),L(a.DetailTextHeight),a.LinearDimensionAngleDegrees?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"",a.LinearDimensionFreeStart is {} start?L(start.X):"",a.LinearDimensionFreeStart is {} end?L(end.Y):""})));
        if(p.Annotations.Any(a=>a.GroupEqualSpacing))yield return new("Spacing Chains","Equal-interval labels retain full dimension spans",["ID","Plan","Group equal intervals","Interval/run","Measured span","Displayed label","Start X","Start Y","End X","End Y"],
            p.Annotations.Where(a=>a.Kind is AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions).SelectMany(a=>a.Geometry(p).Dimensions.Select((d,i)=>new[]{a.Id.ToString(),a.Plan,a.GroupEqualSpacing?"Yes":"No",(i+1).ToString(),L(d.Measurement),d.DisplayText,L(d.Start.X),L(d.Start.Y),L(d.End.X),L(d.End.Y)})));
    }
}
