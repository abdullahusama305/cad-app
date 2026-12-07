using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private IEnumerable<(int Index,PlanPoint Point)> GroupBarGrips(DrawingAnnotation a)=>DesignationBars.Runs(annotationProject!,a).Select((r,i)=>(i,r.Label)).Prepend((-1,a.Start));
    private int GroupBarAt(DrawingAnnotation a,Point at)=>DesignationBars.Runs(annotationProject!,a)
        .Select((r,i)=>(Index:i,Distance:Math.Min(Distance(at,Map(World(r.Label))),DistanceToSegment(at,Map(World(r.Start)),Map(World(r.End))))))
        .OrderBy(r=>r.Distance).First().Index;
}
