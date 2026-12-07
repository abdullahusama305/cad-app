using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class CurvedBeamPointsEventArgs(CircularArc curve,string plan,ColumnLink? start,ColumnLink? end):EventArgs
{public CircularArc Curve{get;}=curve;public string Plan{get;}=plan;public ColumnLink? Start{get;}=start;public ColumnLink? End{get;}=end;}
public sealed partial class GridPreview
{
    private CircularArc? beamGuideCurve,beamCurvePreview;
    private PlanPoint? beamCurveFirst;
    public event EventHandler<CurvedBeamPointsEventArgs>? CurvedBeamPointsChosen;
    public event EventHandler? BeamConvertArcRequested,BeamConvertLineRequested;
    private IEnumerable<CircularArc> VisibleGuideCurves()
    {
        foreach(var axis in VisibleAxes())if(GridGeometry.Curve(axis) is {} arc)yield return arc;
        foreach(var line in VisibleConstructionLines())if(line.Curve is {} arc)yield return arc;
        if(annotationProject is {} p)foreach(var a in p.Annotations.Where(a=>a.Plan==modelPlan && LayerVisible(a.Layer)))
        {
            if(a.DraftArc is {} arc)yield return arc;
            else if(a.Kind==AnnotationKind.DraftEllipse){var ellipse=a.Geometry(p).Ellipses.Single();if(ellipse.RadiusX==ellipse.RadiusY)yield return new(ellipse.Center,ellipse.RadiusX,0,360);}
        }
    }
    private void CancelCurvedBeam(){beamGuideCurve=beamCurvePreview=null;beamCurveFirst=null;}
    private bool PickCurvedBeam(Point at)
    {
        if(beamGuideCurve is null && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))return false;
        try
        {
            var point=PickDrawingPoint(at);
            if(beamGuideCurve is null)
            {
                var curve=VisibleGuideCurves().Where(c=>c.Contains(point)).OrderBy(c=>CurveDistance(at,c)).FirstOrDefault()??throw new ArgumentException("Ctrl-drag an arched beam between snapped points on an existing arc or circle.");
                beamGuideCurve=curve;beamCurveFirst=point;CaptureMouse();Report("Arched beam: drag to the second attachment on this arc, then release. Esc cancels.");
            }
            else CompleteCurvedBeam(point);
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateVisual();return true;
    }
    private CircularArc BeamCurveAt(PlanPoint end)
    {
        var guide=beamGuideCurve!;if(!guide.Contains(end))throw new ArgumentException("Snap to a point on the chosen arc or circle.");var start=guide.Fraction(beamCurveFirst!.Value);var last=guide.Fraction(end);var span=last-start;if(decimal.Abs(guide.SweepDegrees)==360 && span<0)span+=1;if(span==0)throw new ArgumentException("Choose different attachment points.");
        var curve=guide with {StartAngleDegrees=PlanTransform.Normalize(guide.StartAngleDegrees+guide.SweepDegrees*start),SweepDegrees=guide.SweepDegrees*span};curve.Validate();return curve;
    }
    private void CompleteCurvedBeam(PlanPoint end)
    {
        var curve=BeamCurveAt(end);
        ColumnLink? Link(PlanPoint at){var matches=ModelSupports().Where(s=>s.Kind==SupportKind.Column && JoistGeometry.Distance(s.Start,at).Inches<=.00001m).ToArray();return matches.Length==1?new(matches[0].Id,new(at.X-matches[0].Start.X,at.Y-matches[0].Start.Y)):null;}
        var args=new CurvedBeamPointsEventArgs(curve,modelPlan!,Link(curve.Start),Link(curve.End));CancelCurvedBeam();if(IsMouseCaptured)ReleaseMouseCapture();CurvedBeamPointsChosen?.Invoke(this,args);
    }
    private bool MoveCurvedBeam(Point at)
    {
        if(beamGuideCurve is null)return false;beamCurvePreview=null;try{beamCurvePreview=BeamCurveAt(PickDrawingPoint(at));}catch(ArgumentException){}InvalidateOverlay();return true;
    }
    private bool ReleaseCurvedBeam(Point at)
    {
        if(beamGuideCurve is null||!IsMouseCaptured)return false;ReleaseMouseCapture();if(Distance(at,Map(World(beamCurveFirst!.Value)))<3)return true;
        try{CompleteCurvedBeam(PickDrawingPoint(at));}catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}return true;
    }
    private void DrawCurvedBeam(DrawingContext dc){if(beamCurvePreview is {} curve)DrawCircularArc(dc,curve,new Pen(SelectionBrush,1.5));}
}
public partial class MainWindow
{
    private void StartCurvedBeamPlacement(object sender,RoutedEventArgs e)
    {SelectViewportTool(sender,e);GridPreview.InteractionMode=GridViewportMode.BeamPoints;GridPreview.Focus();Status.Text="Hold Ctrl and drag between snapped attachments on an existing arc or circle.";}
}
