using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum AssemblyTransform { Rotate90, Rotate180, Rotate270, MirrorVertical, MirrorHorizontal, RotateArbitrary }

/// <summary>Orthogonal operations retain exact fractions. Arbitrary rotations round world coordinates to six decimal inches.</summary>
public sealed record OrthogonalTransform(AssemblyTransform Operation,PlanPoint Pivot,PlanPoint Translation,decimal Degrees=0)
{
    public PlanPoint Vector(PlanPoint p) => Operation switch
    {
        AssemblyTransform.Rotate90 => new(p.Y*-1,p.X),
        AssemblyTransform.Rotate180 => new(p.X*-1,p.Y*-1),
        AssemblyTransform.Rotate270 => new(p.Y,p.X*-1),
        AssemblyTransform.MirrorVertical => new(p.X*-1,p.Y),
        AssemblyTransform.MirrorHorizontal => new(p.X,p.Y*-1),
        AssemblyTransform.RotateArbitrary when Degrees is >=-360 and <=360 => GridGeometry.Round(new PlanTransform(Degrees,default).Apply(p)),
        _ => throw new ArgumentException("Choose a supported rotation or mirror operation.")
    };
    public PlanPoint Point(PlanPoint p)
    {
        if(Operation==AssemblyTransform.RotateArbitrary)
        {
            if(Degrees is <-360 or >360)throw new ArgumentException("Enter a rotation from -360 to 360 degrees.");
            var rotated=new PlanTransform(Degrees,default).Apply(new(new(p.X.Inches-Pivot.X.Inches),new(p.Y.Inches-Pivot.Y.Inches)));
            return GridGeometry.Round(new(new(Pivot.X.Inches+rotated.X.Inches+Translation.X.Inches),new(Pivot.Y.Inches+rotated.Y.Inches+Translation.Y.Inches)));
        }
        var v=Vector(new(p.X-Pivot.X,p.Y-Pivot.Y));
        return new(Pivot.X+v.X+Translation.X,Pivot.Y+v.Y+Translation.Y);
    }
    public decimal Angle(decimal angle)
    {
        var value=Operation switch {AssemblyTransform.Rotate90=>angle+90,AssemblyTransform.Rotate180=>angle+180,
            AssemblyTransform.Rotate270=>angle+270,AssemblyTransform.MirrorVertical=>180-angle,AssemblyTransform.MirrorHorizontal=>-angle,
            AssemblyTransform.RotateArbitrary when Degrees is >=-360 and <=360=>angle+Degrees,
            _=>throw new ArgumentException("Unknown transform.")};
        return (value%360+360)%360;
    }
}

public static class LinkedBridging
{
    public static ImmutableArray<PlanPoint> Points(ProjectSnapshot project,DrawingAnnotation row)
    {
        if(!row.IsBridging || row.Members.Length<2 || row.BridgingStations.IsDefault || row.BridgingStations.Length!=row.Members.Length)
            throw new ArgumentException("A linked bridging row requires at least two joists and one exact station for each.");
        var points=ImmutableArray.CreateBuilder<PlanPoint>(); (decimal X,decimal Y)? direction=null;
        for(var i=0;i<row.Members.Length;i++)
        {
            var j=project.Joists.SingleOrDefault(j=>j.Id==row.Members[i] && j.PlanId==row.Plan && j.Placement is not null)
                ?? throw new ArgumentException("Linked bridging references a missing/unplaced joist or another plan.");
            var p=PlacementOperations.Resolve(j.Placement!,project.Supports,j.PlanId);
            var unit=DimensionGeometry.Unit(p.Start,p.End);
            if(direction is {} prior && !Parallel(prior,unit))throw new ArgumentException("Linked bridging requires parallel joists.");
            direction??=unit;
            var distance=row.BridgingStations[i];
            if(distance.Inches<0 || distance.Inches>j.Definition.ReferenceLength.Inches)
                throw new ArgumentException($"Bridging station for {j.PieceMark} is outside its reference span.");
            points.Add(At(p.Start,unit,distance));
        }
        var (ux,uy)=direction!.Value;var nx=uy;var ny=-ux;if(nx<0 || nx==0 && ny<0){nx=-nx;ny=-ny;}
        var along=points[0].X.Inches*ux+points[0].Y.Inches*uy;
        if(points.Any(p=>decimal.Abs(p.X.Inches*ux+p.Y.Inches*uy-along)>.00001m) || points.Distinct().Count()!=points.Count)
            throw new ArgumentException("Bridging anchors must lie on one straight transverse row with distinct joist positions. Adjust the individual stations.");
        return points.OrderBy(p=>p.X.Inches*nx+p.Y.Inches*ny).ToImmutableArray();
    }
    public static bool Parallel((decimal X,decimal Y) first,(decimal X,decimal Y) second)=>decimal.Abs(first.X*second.Y-first.Y*second.X)<=.00000001m;
    public static PlanPoint At(PlanPoint start,(decimal X,decimal Y) unit,Length distance)
    {
        if(unit.X==0)return new(start.X,start.Y+distance*unit.Y);
        if(unit.Y==0)return new(start.X+distance*unit.X,start.Y);
        return GridGeometry.Round(new(new(start.X.Inches+distance.Inches*unit.X),new(start.Y.Inches+distance.Inches*unit.Y)));
    }
    public static Length Station(PlanPoint start,(decimal X,decimal Y) unit,PlanPoint rowPoint)=>unit.X==0?(rowPoint.Y-start.Y)*unit.Y:unit.Y==0?(rowPoint.X-start.X)*unit.X:new(JoistGeometry.Round((rowPoint.X.Inches-start.X.Inches)*unit.X+(rowPoint.Y.Inches-start.Y.Inches)*unit.Y));
}
