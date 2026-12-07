using System.Collections.Immutable;
using System.Globalization;
namespace JoistDetailer.Core;

/// <summary>V05-intro@0:00. Captured on each newly created dimension; later defaults do not rewrite it.</summary>
public sealed record DimensionCreationPreferences
{
    public int LengthDenominator {get;init;}=16;
    public decimal AngleAccuracy {get;init;}=.0001m;
    public int EquidistantThreshold {get;init;}=3;
    public bool ShowQuantity {get;init;}=true;
    public bool AutomaticLeader {get;init;}=true;
    public Length MinimumLeaderSpace {get;init;}=new(6);
    public bool ShowMetric {get;init;}
    public void Validate()
    {
        if(LengthDenominator is <1 or >1024 || (LengthDenominator&(LengthDenominator-1))!=0 || !new[]{1m,.1m,.01m,.001m,.0001m}.Contains(AngleAccuracy) || EquidistantThreshold is <2 or >10000 || MinimumLeaderSpace.Inches is <0 or >100000)throw new ArgumentException("Choose a power-of-two length accuracy through 1/1024, angle accuracy from 1 to 0.0001, at least two equidistant elements, and nonnegative leader space.");
    }
    public string Format(Length value)=>ShowMetric?(decimal.Round(value.Inches*25.4m,3,MidpointRounding.AwayFromZero).ToString("0.###",CultureInfo.InvariantCulture)+" mm"):value.Format(LengthDenominator,MidpointRounding.AwayFromZero);
    public string FormatAngle(decimal value)=>(decimal.Round(value/AngleAccuracy,0,MidpointRounding.AwayFromZero)*AngleAccuracy).ToString("0."+new string('0',decimal.GetBits(AngleAccuracy)[3]>>16&255),CultureInfo.InvariantCulture).TrimEnd('.')+"°";
}
public static class DimensionPreferences
{
    public static bool Applies(AnnotationKind k)=>k is AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions or AnnotationKind.PointDimension or AnnotationKind.LinkedLinearDimension or AnnotationKind.AngularDimension or AnnotationKind.WallThicknessDimension;
    public static ProjectSnapshot CaptureNew(ProjectSnapshot before,ProjectSnapshot next)
    {
        if(next.DimensionCreationPreferences is not {} defaults)return next;
        var axes=before.GridDimensions.Select(d=>d.Id).ToHashSet();var annotations=before.Annotations.Select(a=>a.Id).ToHashSet();
        return next with {GridDimensions=next.GridDimensions.Select(d=>!axes.Contains(d.Id)&&d.CreationPreferences is null&&!d.CreationPreferencesCaptured?d with {CreationPreferences=defaults,CreationPreferencesCaptured=true}:d).ToImmutableArray(),Annotations=next.Annotations.Select(a=>!annotations.Contains(a.Id)&&Applies(a.Kind)&&a.DimensionPreferences is null&&!a.DimensionPreferencesCaptured?a with {DimensionPreferences=defaults,DimensionPreferencesCaptured=true}:a).ToImmutableArray()};
    }
    // A copy of a legacy dimension intentionally retains its null/legacy formatting even
    // when the destination now has creation defaults. Ordinary new dimensions still capture.
    public static GridDimension PreserveCopy(ProjectSnapshot destination,GridDimension dimension)=>destination.DimensionCreationPreferences is null?dimension:dimension with {CreationPreferencesCaptured=true};
    public static DrawingAnnotation PreserveCopy(ProjectSnapshot destination,DrawingAnnotation annotation)=>destination.DimensionCreationPreferences is null || !Applies(annotation.Kind)?annotation:annotation with {DimensionPreferencesCaptured=true};
    public static AnnotationGeometry Format(DrawingAnnotation a,AnnotationGeometry geometry)=>a.DimensionPreferences is not {} prefs?geometry:geometry with {Dimensions=geometry.Dimensions.Select(d=>d.TextOverride is null?d with {TextOverride=prefs.Format(d.Measurement)}:d).ToImmutableArray()};
    public static string GridText(ReferenceSystem system,GridDimension dimension)=>dimension.TextOverride??dimension.CreationPreferences?.Format(GridDimensionOperations.Measure(system,dimension))??GridDimensionOperations.Measure(system,dimension).ToArchitecturalExact();
    public static DraftSegment? Leader(ReferenceSystem system,GridDimension d)
    {
        if(d.CreationPreferences is not {AutomaticLeader:true} p || JoistGeometry.Distance(default,new(d.LabelOffset,d.LabelNormalOffset)).Inches<p.MinimumLeaderSpace.Inches)return null;
        var g=GridGeometry.Dimension(system,d);var middle=new PlanPoint((g.Start.X+g.End.X)*.5m,(g.Start.Y+g.End.Y)*.5m);return middle==g.Label?null:new(middle,g.Label);
    }
}
