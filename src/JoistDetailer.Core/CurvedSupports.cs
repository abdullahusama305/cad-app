using System.Collections.Immutable;
namespace JoistDetailer.Core;
/// <summary>Plan circular centerline drafting. Stations follow arc length; no arch strength or camber calculation.</summary>
public static class CurvedSupports
{
    public static void Validate(SupportElement s)
    {
        if(s.Curve is not {} arc)return;arc.Validate();
        if(s.Kind is not (SupportKind.Beam or SupportKind.ConcreteWall) || decimal.Abs(arc.SweepDegrees)>=360)throw new ArgumentException("A curved beam or wall needs a circular segment smaller than a full circle.");
        if(JoistGeometry.Distance(s.Start,arc.Start).Inches>.00001m || JoistGeometry.Distance(s.End,arc.End).Inches>.00001m)throw new ArgumentException("The linked endpoints no longer lie at this arc's ends. Edit the arc geometry or detach the endpoint before changing its bearing; the curve was not replaced by a chord.");
        var width=s.Kind==SupportKind.ConcreteWall?s.Thickness:s.Label?.ShowWidth==true?s.DisplaySectionWidth:null;
        if(width is {} w && w.Inches>=arc.Radius.Inches*2)throw new ArgumentException("The displayed beam or wall width must be smaller than its arc diameter.");
    }
    public static SupportElement SetArc(SupportElement s,CircularArc arc)
    {
        arc.Validate();var result=s with {Curve=arc,Start=arc.Start,End=arc.End};Validate(result);return result;
    }
    public static SupportElement ConvertThrough(SupportElement s,PlanPoint through)=>SetArc(s,CircularArc.FromThreePoints(s.Start,through,s.End));
    public static SupportElement ToLine(SupportElement s)=>s with {Curve=null};
    public static Length Length(SupportElement s)=>s.Curve?.Length??JoistGeometry.Distance(s.Start,s.End);
    public static PlanPoint AtFraction(SupportElement s,decimal fraction)
    {
        if(fraction is <0 or >1)throw new ArgumentException("The bearing position must be inside the support.");
        return s.Curve?.Point(fraction)??new(s.Start.X+(s.End.X-s.Start.X)*fraction,s.Start.Y+(s.End.Y-s.Start.Y)*fraction);
    }
    public static PlanPoint AtStation(SupportElement s,Length station)
    {
        var length=Length(s);if(length.Inches<=0 || station.Inches<0 || station.Inches>length.Inches)throw new ArgumentException("Station must be inside the support centerline.");
        return s.Curve is null?JoistGeometry.AtStation(s.Start,s.End,station):AtFraction(s,station.Inches/length.Inches);
    }
    public static decimal Fraction(SupportElement s,SupportAttachment a)=>a.DistanceFromStart is {} distance?distance.Inches/Length(s).Inches:a.Position;
    public static (decimal X,decimal Y) Tangent(SupportElement s,decimal fraction)=>s.Curve?.UnitTangent(fraction)??DimensionGeometry.Unit(s.Start,s.End);
    public static PlanPoint Attachment(SupportElement s,SupportAttachment a)
    {
        var fraction=Fraction(s,a);var p=AtFraction(s,fraction);if(a.NormalOffset.Inches==0)return p;var (x,y)=Tangent(s,fraction);
        return GridGeometry.Round(new(new(p.X.Inches-y*a.NormalOffset.Inches),new(p.Y.Inches+x*a.NormalOffset.Inches)));
    }
    public static decimal NearestFraction(SupportElement s,PlanPoint point)
    {
        if(s.Curve is not {} arc){var (x,y)=DimensionGeometry.Unit(s.Start,s.End);return decimal.Clamp(((point.X-s.Start.X).Inches*x+(point.Y-s.Start.Y).Inches*y)/Length(s).Inches,0,1);}
        return point==arc.Center?0:arc.Fraction(point,true);
    }
    public static SupportAttachment AttachmentAt(SupportElement s,PlanPoint point,Length normalOffset=default)
    {
        var fraction=NearestFraction(s,point);var a=new SupportAttachment(s.Id,fraction){NormalOffset=normalOffset};
        if(JoistGeometry.Distance(Attachment(s,a),point).Inches>.00001m)throw new ArgumentException("The point must lie on the entered curved bearing and normal offset.");return a;
    }
    public static CircularArc? DrawnArc(SupportElement s)
    {
        if(s.Curve is not {} arc)return null;var part=(s.BeamDetail?.DrawnLengthPercent??100m)/100m;
        return arc with {StartAngleDegrees=PlanTransform.Normalize(arc.StartAngleDegrees+arc.SweepDegrees*(1-part)/2),SweepDegrees=arc.SweepDegrees*part};
    }
    public static ImmutableArray<PlanPoint> Points(SupportElement s,bool drawn=false)
    {
        if((drawn?DrawnArc(s):s.Curve) is not {} arc){var line=drawn?BeamWorkflows.DrawnSegment(s):(s.Start,s.End);return [line.Item1,line.Item2];}
        var count=Math.Max(2,(int)Math.Ceiling((double)decimal.Abs(arc.SweepDegrees)/2));return Enumerable.Range(0,count+1).Select(i=>arc.Point((decimal)i/count)).ToImmutableArray();
    }
    public static ImmutableArray<DraftSegment> Segments(SupportElement s,bool drawn=false)
    {var points=Points(s,drawn);return points.Zip(points.Skip(1),(a,b)=>new DraftSegment(a,b)).ToImmutableArray();}
    public static bool SameShape(SupportElement a,SupportElement b)
    {
        if(!((a.Start==b.Start && a.End==b.End)||(a.Start==b.End && a.End==b.Start)))return false;
        if(a.Curve is null || b.Curve is null)return a.Curve is null && b.Curve is null;
        return a.Curve.Center==b.Curve.Center && a.Curve.Radius==b.Curve.Radius && a.Curve.Point(.5m)==b.Curve.Point(.5m);
    }
    public static PlanPoint LabelPosition(SupportElement s,PlanPoint extra=default)
    {
        var label=s.Label??MemberLabel.Defaults;if(s.Curve is null)return label.Position(s.Start,s.End,extra);
        var p=AtFraction(s,label.Anchor switch{LabelAnchor.Start=>0,LabelAnchor.End=>1,_=>.5m});return new(p.X+label.Offset.X+extra.X,p.Y+label.Offset.Y+extra.Y);
    }
}
