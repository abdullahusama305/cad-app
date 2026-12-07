using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class DraftPrimitiveEventArgs(ProjectSnapshot source,DrawingAnnotation item,AnnotationKind repeat) : EventArgs
{public ProjectSnapshot Source {get;}=source;public DrawingAnnotation Item {get;}=item;public AnnotationKind Repeat {get;}=repeat;}
public sealed partial class GridPreview
{
    private DraftPrimitiveSession? primitiveSession;
    private DrawingAnnotation? primitivePreview;
    private PlanPoint? primitiveHover;
    public event EventHandler<DraftPrimitiveEventArgs>? PrimitivePlaced;
    public event EventHandler? PrimitiveCopyRequested;
    public void BeginPrimitive(AnnotationKind kind,DrawingAnnotation? continueLine=null)
    {
        if(annotationProject is null || modelPlan is null)throw new ArgumentException("Choose a drawing plan first.");
        CancelTransientInteraction();ClearSelection();LabelEditingEnabled=false;InteractionMode=GridViewportMode.DraftPrimitive;
        primitiveSession=new(annotationProject,modelPlan,kind,continueLine:continueLine);Report(primitiveSession.Prompt);Focus();InvalidateVisual();
    }
    private void CancelPrimitive(){primitiveSession?.Cancel();primitiveSession=null;primitivePreview=null;primitiveHover=null;}
    private PlanPoint PrimitivePoint(Point at)
    {
        var p=Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)?new PlanPoint(SnapCoordinate(Unmap(at).X),SnapCoordinate(Unmap(at).Y)):PickDrawingPoint(at);
        if(primitiveSession is {Kind:AnnotationKind.DraftLine,First:{} start} && settings.OrthoEnabled)
            p=decimal.Abs((p.X-start.X).Inches)>=decimal.Abs((p.Y-start.Y).Inches)?p with {Y=start.Y}:p with {X=start.X};
        if(primitiveSession is {Kind:AnnotationKind.DraftEllipse,First:{} center} && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))p=DraftShapes.CircleCorner(center,p);
        return p;
    }
    private void PickPrimitive(Point at)
    {
        if(primitiveSession is not {} session)return;
        try
        {
            var item=session.Pick(PrimitivePoint(at));
            if(item is null){if(session.Kind is AnnotationKind.DraftRectangle or AnnotationKind.DraftEllipse)CaptureMouse();Report(session.Prompt);}
            else {primitiveSession=null;primitivePreview=null;primitiveHover=null;PrimitivePlaced?.Invoke(this,new(session.Source,item,session.Kind));}
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        InvalidateVisual();
    }
    private bool ReleasePrimitive(Point at)
    {if(primitiveSession is not {Kind:AnnotationKind.DraftRectangle or AnnotationKind.DraftEllipse,First:{} first} || !IsMouseCaptured)return false;ReleaseMouseCapture();if(Distance(at,Map(World(first)))>3)PickPrimitive(at);return true;}
    private bool MovePrimitive(Point at)
    {
        if(panning || primitiveSession is not {} session)return false;
        try{primitiveHover=PrimitivePoint(at);primitivePreview=session.Preview(primitiveHover.Value);Report(session.Prompt+" · "+(ExactObjectSnap(at)?.Label??"Free point"));}
        catch(Exception ex)when(MainWindow.IsUserError(ex)){primitivePreview=null;Report(ex.Message);}
        InvalidateOverlay();return true;
    }
    private void DrawPrimitive(DrawingContext dc)
    {
        if(primitivePreview is {} item)DrawAnnotation(dc,item,item.Geometry(annotationProject!),SelectionBrush,false);
        if(primitiveHover is {} point){var at=Map(World(point));dc.DrawRectangle(null,new Pen(SnapBrush,1),new Rect(at.X-4,at.Y-4,8,8));}
    }
    private static IEnumerable<(int Index,PlanPoint Point)> PrimitiveGrips(DrawingAnnotation item)
    {
        if(item.DraftArc is {} arc){yield return(0,arc.Start);yield return(1,arc.End);yield return(2,arc.Point(.5m));yield return(3,arc.Center);yield break;}
        if(item.Kind==AnnotationKind.DraftPoint){yield return(-1,item.Start);yield break;}
        if(item.Kind==AnnotationKind.DraftRectangle){var corners=DraftShapes.RectangleCorners(item);yield return(0,corners[0]);yield return(1,corners[2]);yield return(-1,DraftShapes.Center(item));yield break;}
        yield return(0,item.Start);yield return(1,item.End);
        for(var i=0;i<item.DraftIntermediatePoints.Length;i++)yield return(i+2,item.DraftIntermediatePoints[i]);
        yield return(-1,new((item.Start.X+item.End.X)*.5m,(item.Start.Y+item.End.Y)*.5m));
    }
    internal void ReviewPrimitivePointer(PlanPoint point,string action)
    {EnsureView();var at=Map(World(point));if(action=="pick")PickPrimitive(at);else if(action=="move")MovePrimitive(at);else throw new ArgumentException("Unknown review action.");}
}
