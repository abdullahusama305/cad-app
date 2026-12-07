using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>Directed circular plan geometry. Positive sweep is counterclockwise. Coordinates/radii use six decimal inches; calculated angles use twelve decimal degrees.</summary>
public sealed record CircularArc(PlanPoint Center,Length Radius,decimal StartAngleDegrees,decimal SweepDegrees)
{
    private const decimal Pi=3.1415926535897932384626433833m;
    public PlanPoint Start=>Point(0);
    public PlanPoint End=>Point(1);
    public Length Length=>new(JoistGeometry.Round(Radius.Inches*decimal.Abs(SweepDegrees)*Pi/180));
    public void Validate()
    {
        if(Radius.Inches<=0 || StartAngleDegrees is <0 or >=360 || SweepDegrees==0 || decimal.Abs(SweepDegrees)>360)throw new ArgumentException("An arc needs a positive radius, normalized start angle and a nonzero signed sweep of at most 360 degrees.");
        if(Length.Inches==0)throw new ArgumentException("Arc length is below the supported drawing precision.");
    }
    public PlanPoint Point(decimal fraction)
    {
        if(fraction is <0 or >1)throw new ArgumentException("Arc position must be from 0 through 1.");
        var(x,y)=PlanTransform.Trig(StartAngleDegrees+SweepDegrees*fraction);
        return GridGeometry.Round(new(new(Center.X.Inches+Radius.Inches*x),new(Center.Y.Inches+Radius.Inches*y)));
    }
    public (decimal X,decimal Y) UnitTangent(decimal fraction)
    {
        if(fraction is <0 or >1)throw new ArgumentException("Arc position must be from 0 through 1.");
        var(x,y)=PlanTransform.Trig(StartAngleDegrees+SweepDegrees*fraction);var sign=Math.Sign(SweepDegrees);return(-y*sign,x*sign);
    }
    public decimal Fraction(PlanPoint point,bool clamp=false)
    {
        var angle=Angle(point.X.Inches-Center.X.Inches,point.Y.Inches-Center.Y.Inches);
        var delta=SweepDegrees>0?PlanTransform.Normalize(angle-StartAngleDegrees):PlanTransform.Normalize(StartAngleDegrees-angle);
        // Rounding a constructed endpoint can straddle zero by a few millionths of a degree.
        if(JoistGeometry.Distance(point,Start).Inches<=.00001m)return 0;
        if(JoistGeometry.Distance(point,End).Inches<=.00001m)return 1;
        var fraction=delta/decimal.Abs(SweepDegrees);
        if(fraction<=1)return fraction;
        if(!clamp)throw new ArgumentException("The point lies outside this arc sweep.");
        return JoistGeometry.Distance(point,Start).Inches<=JoistGeometry.Distance(point,End).Inches?0:1;
    }
    public bool Contains(PlanPoint point,decimal tolerance=.00001m)
    {
        if(decimal.Abs(JoistGeometry.Distance(Center,point).Inches-Radius.Inches)>tolerance)return false;
        try{_=Fraction(point);return true;}catch(ArgumentException){return false;}
    }
    public CircularArc Translate(PlanPoint delta)=>this with {Center=new(Center.X+delta.X,Center.Y+delta.Y)};
    public CircularArc Transform(PlanTransform transform)=>this with {Center=GridGeometry.Round(transform.Apply(Center)),StartAngleDegrees=PlanTransform.Normalize(StartAngleDegrees+transform.Degrees)};
    public CircularArc Transform(OrthogonalTransform transform)=>this with {Center=transform.Point(Center),StartAngleDegrees=transform.Angle(StartAngleDegrees),SweepDegrees=transform.Operation is AssemblyTransform.MirrorVertical or AssemblyTransform.MirrorHorizontal?-SweepDegrees:SweepDegrees};
    public DraftArc ToDraftArc()=>SweepDegrees>0?new(Center,Radius,StartAngleDegrees,StartAngleDegrees+SweepDegrees):new(Center,Radius,StartAngleDegrees+SweepDegrees,StartAngleDegrees);
    public ImmutableArray<DraftArc> ToDraftArcs()=>decimal.Abs(SweepDegrees)==360?[new(Center,Radius,StartAngleDegrees,StartAngleDegrees+180),new(Center,Radius,StartAngleDegrees+180,StartAngleDegrees+360)]:[ToDraftArc()];
    public CircularArc Trim(PlanPoint cut,bool keepStart)
    {
        var fraction=Fraction(cut);if(fraction<=.000000000001m || fraction>=.999999999999m)throw new ArgumentException("Choose an interior arc point to trim.");
        var result=keepStart?this with {SweepDegrees=SweepDegrees*fraction}:this with {StartAngleDegrees=PlanTransform.Normalize(StartAngleDegrees+SweepDegrees*fraction),SweepDegrees=SweepDegrees*(1-fraction)};result.Validate();return result;
    }
    public static CircularArc FromThreePoints(PlanPoint start,PlanPoint through,PlanPoint end)
    {
        if(start==through || through==end || start==end)throw new ArgumentException("An arc needs three different points.");
        var bx=through.X.Inches-start.X.Inches;var by=through.Y.Inches-start.Y.Inches;var cx=end.X.Inches-start.X.Inches;var cy=end.Y.Inches-start.Y.Inches;
        var cross=bx*cy-by*cx;if(decimal.Abs(cross)<.000000000001m)throw new ArgumentException("Three collinear points do not define an arc.");
        var b2=bx*bx+by*by;var c2=cx*cx+cy*cy;var ox=(cy*b2-by*c2)/(2*cross);var oy=(bx*c2-cx*b2)/(2*cross);
        var center=GridGeometry.Round(new(new(start.X.Inches+ox),new(start.Y.Inches+oy)));
        var radius=JoistGeometry.Distance(center,start);var a=Angle(start.X.Inches-center.X.Inches,start.Y.Inches-center.Y.Inches);var b=Angle(through.X.Inches-center.X.Inches,through.Y.Inches-center.Y.Inches);var c=Angle(end.X.Inches-center.X.Inches,end.Y.Inches-center.Y.Inches);
        var sweep=PlanTransform.Normalize(c-a);if(PlanTransform.Normalize(b-a)>sweep)sweep-=360;
        var arc=new CircularArc(center,radius,a,sweep);arc.Validate();return arc;
    }
    public static CircularArc FromRadius(PlanPoint start,PlanPoint end,Length radius,bool clockwise=false,bool major=false)
    {
        if(start==end || radius.Inches<=0)throw new ArgumentException("Choose different arc endpoints and a positive radius.");
        var dx=end.X.Inches-start.X.Inches;var dy=end.Y.Inches-start.Y.Inches;var chord=JoistGeometry.Sqrt(dx*dx+dy*dy);if(radius.Inches<chord/2)throw new ArgumentException("Arc radius cannot be less than half the endpoint distance.");
        var h=JoistGeometry.Sqrt(radius.Inches*radius.Inches-chord*chord/4);var sign=(clockwise?-1:1)*(major?-1:1);
        var center=GridGeometry.Round(new(new((start.X.Inches+end.X.Inches)/2-dy/chord*h*sign),new((start.Y.Inches+end.Y.Inches)/2+dx/chord*h*sign)));
        var a=Angle(start.X.Inches-center.X.Inches,start.Y.Inches-center.Y.Inches);var b=Angle(end.X.Inches-center.X.Inches,end.Y.Inches-center.Y.Inches);var sweep=clockwise?-PlanTransform.Normalize(a-b):PlanTransform.Normalize(b-a);
        var arc=new CircularArc(center,radius,a,sweep);arc.Validate();return arc;
    }
    /// <summary>Decimal atan2 in degrees, normalized and rounded to twelve decimals.</summary>
    public static decimal Angle(decimal x,decimal y)
    {
        if(x==0 && y==0)throw new ArgumentException("An arc angle needs a point away from its center.");
        decimal Atan(decimal z)
        {
            if(z<0)return -Atan(-z);if(z>1)return Pi/2-Atan(1/z);if(z>.4142135623730950488m)return Pi/4+Atan((z-1)/(z+1));
            var sum=z;var term=z;for(var n=1;n<48;n++){term*= -z*z;sum+=term/(2*n+1);}return sum;
        }
        var radians=x==0?(y>0?Pi/2:-Pi/2):Atan(y/x)+(x<0?(y>=0?Pi:-Pi):0);
        return PlanTransform.Normalize(decimal.Round(radians*180/Pi,12,MidpointRounding.AwayFromZero));
    }
    public ImmutableArray<PlanPoint> Intersections(PlanPoint start,PlanPoint end,bool segments=true)
    {
        var (ux,uy)=DimensionGeometry.Unit(start,end);var fx=start.X.Inches-Center.X.Inches;var fy=start.Y.Inches-Center.Y.Inches;var along=-(fx*ux+fy*uy);var cross=fx*uy-fy*ux;var discriminant=Radius.Inches*Radius.Inches-cross*cross;
        if(discriminant<-.00000001m)return [];var root=JoistGeometry.Sqrt(decimal.Max(0,discriminant));var length=JoistGeometry.Distance(start,end).Inches;
        return [..new[]{along-root,along+root}.Where(t=>!segments || t>=-.000001m && t<=length+.000001m).Select(t=>GridGeometry.Round(new PlanPoint(new(start.X.Inches+t*ux),new(start.Y.Inches+t*uy)))).Where(ContainsPoint).Distinct().OrderBy(p=>Fraction(p))];
        bool ContainsPoint(PlanPoint p)=>Contains(p);
    }
    public ImmutableArray<PlanPoint> Intersections(CircularArc other)
    {
        var dx=other.Center.X.Inches-Center.X.Inches;var dy=other.Center.Y.Inches-Center.Y.Inches;var d=JoistGeometry.Sqrt(dx*dx+dy*dy);var r=Radius.Inches;var s=other.Radius.Inches;
        if(d==0 || d>r+s+.000001m || d<decimal.Abs(r-s)-.000001m)return [];
        var along=(r*r-s*s+d*d)/(2*d);var square=r*r-along*along;if(square<-.00000001m)return [];var h=JoistGeometry.Sqrt(decimal.Max(0,square));var ux=dx/d;var uy=dy/d;
        return [..new[]{-1,1}.Select(sign=>GridGeometry.Round(new PlanPoint(new(Center.X.Inches+along*ux-sign*h*uy),new(Center.Y.Inches+along*uy+sign*h*ux)))).Where(p=>Contains(p)&&other.Contains(p)).Distinct().OrderBy(p=>Fraction(p))];
    }
}
