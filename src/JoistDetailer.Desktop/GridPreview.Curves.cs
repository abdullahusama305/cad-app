using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private void DrawCircularArc(DrawingContext dc,CircularArc curve,Pen pen)
    {
        var path=new StreamGeometry();using(var g=path.Open())
        {
            g.BeginFigure(Map(World(curve.Start)),false,false);var count=(int)Math.Ceiling(Math.Abs(curve.SweepDegrees)/180);
            for(var i=1;i<=count;i++)g.ArcTo(Map(World(curve.Point((decimal)i/count))),new Size((double)curve.Radius.Inches*pixelsPerInch,(double)curve.Radius.Inches*pixelsPerInch),0,false,curve.SweepDegrees>0?SweepDirection.Counterclockwise:SweepDirection.Clockwise,true,false);
        }
        dc.DrawGeometry(null,pen,path);
    }
    private double CurveDistance(Point at,CircularArc curve)
    {
        var world=Unmap(at);var point=new PlanPoint(new((decimal)world.X),new((decimal)world.Y));
        if(point==curve.Center)return (double)curve.Radius.Inches*pixelsPerInch;
        var fraction=curve.Fraction(point,true);return Distance(at,Map(World(curve.Point(fraction))));
    }
    private static IEnumerable<PlanPoint> CurveBounds(CircularArc curve)
    {
        yield return curve.Start;yield return curve.End;
        foreach(var angle in new[]{0m,90m,180m,270m}){var p=(curve with {StartAngleDegrees=angle}).Point(0);if(curve.Contains(p))yield return p;}
    }
}
