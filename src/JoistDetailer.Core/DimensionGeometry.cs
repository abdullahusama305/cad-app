namespace JoistDetailer.Core;
public static class DimensionGeometry
{
    public static DraftDimension Projected(PlanPoint first,PlanPoint second,PlanPoint linePoint,decimal angle)
    {
        var (ux,uy)=PlanTransform.Trig(angle);
        PlanPoint Project(PlanPoint p)
        {
            var station=(p.X.Inches-linePoint.X.Inches)*ux+(p.Y.Inches-linePoint.Y.Inches)*uy;
            return GridGeometry.Round(new(new(linePoint.X.Inches+station*ux),new(linePoint.Y.Inches+station*uy)));
        }
        var measure=new Length(JoistGeometry.Round(decimal.Abs((second.X.Inches-first.X.Inches)*ux+(second.Y.Inches-first.Y.Inches)*uy)));
        if(measure.Inches==0)throw new ArgumentException("Dimension points have zero separation in the chosen direction.");
        return new(Project(first),Project(second),measure){FirstOrigin=first,SecondOrigin=second};
    }
    public static (decimal X,decimal Y) Unit(PlanPoint a,PlanPoint b)
    {
        var dx=b.X.Inches-a.X.Inches;var dy=b.Y.Inches-a.Y.Inches;var length=JoistGeometry.Sqrt(dx*dx+dy*dy);
        if(length==0)throw new ArgumentException("Dimension reference must have a direction.");return(dx/length,dy/length);
    }
    public static DraftDimension Aligned(PlanPoint first,PlanPoint second,PlanPoint linePoint)
    {
        var (ux,uy)=Unit(first,second);var nx=-uy;var ny=ux;
        var offset=(linePoint.X.Inches-first.X.Inches)*nx+(linePoint.Y.Inches-first.Y.Inches)*ny;
        PlanPoint Shift(PlanPoint p)=>GridGeometry.Round(new(new(p.X.Inches+nx*offset),new(p.Y.Inches+ny*offset)));
        return new(Shift(first),Shift(second),JoistGeometry.Distance(first,second)){FirstOrigin=first,SecondOrigin=second};
    }
    public static (Length[] Stations,Func<Length,PlanPoint> At,Func<Length,PlanPoint> Origin) Parallel((PlanPoint Start,PlanPoint End)[] pairs,PlanPoint line)
    {
        var (ux,uy)=Unit(pairs[0].Start,pairs[0].End);var nx=uy;var ny=-ux;
        if(nx<0 || nx==0 && ny<0){nx=-nx;ny=-ny;}
        foreach(var pair in pairs)
        {var (vx,vy)=Unit(pair.Start,pair.End);if(decimal.Abs(ux*vy-uy*vx)>.00000001m)throw new ArgumentException("Member dimensions and group bars require parallel reference members.");}
        var stations=pairs.Select(p=>new Length(JoistGeometry.Round(p.Start.X.Inches*nx+p.Start.Y.Inches*ny))).OrderBy(v=>v.Inches).ToArray();
        if(stations.Distinct().Count()!=pairs.Length)throw new ArgumentException("Selected members overlap in the dimension direction.");
        var along=line.X.Inches*ux+line.Y.Inches*uy;
        PlanPoint At(Length station)=>GridGeometry.Round(new(new(nx*station.Inches+ux*along),new(ny*station.Inches+uy*along)));
        PlanPoint Origin(Length station)
        {
            var pair=pairs.Single(p=>JoistGeometry.Round(p.Start.X.Inches*nx+p.Start.Y.Inches*ny)==station.Inches);var at=At(station);
            return JoistGeometry.Distance(pair.Start,at).Inches<=JoistGeometry.Distance(pair.End,at).Inches?pair.Start:pair.End;
        }
        return(stations,At,Origin);
    }
}
