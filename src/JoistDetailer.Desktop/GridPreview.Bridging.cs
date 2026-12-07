using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class BridgingPickedEventArgs(ProjectSnapshot source,DrawingAnnotation row):EventArgs
{public ProjectSnapshot Source {get;}=source;public DrawingAnnotation Row {get;}=row;}
public sealed partial class GridPreview
{
    private CanvasBridgingSession? bridgingSession;
    private DrawingAnnotation? bridgingPreview;
    public bool ShowBridgingReferencePoints {get;set;}=true;
    public event EventHandler<BridgingPickedEventArgs>? BridgingPicked;
    public void BeginBridging()
    {
        if(annotationProject is null || modelPlan is null)throw new ArgumentException("Choose a drawing plan first.");
        CancelTransientInteraction();ClearSelection();LabelEditingEnabled=false;InteractionMode=GridViewportMode.Bridging;
        bridgingSession=new(annotationProject,modelPlan);Report("Bridging: click or drag between two row endpoints. Snap to members or construction guides; Esc ends the command.");Focus();InvalidateVisual();
    }
    private void CancelBridging(){bridgingSession?.Cancel();bridgingSession=null;bridgingPreview=null;}
    private void PickBridging(Point at)
    {
        if(bridgingSession is not {} session)return;
        try
        {
            var item=session.Pick(PickDrawingPoint(at));
            if(item is null){CaptureMouse();Report("Pick the other bridging endpoint, or drag and release. Esc cancels.");}
            else{ReleaseMouseCapture();bridgingSession=null;bridgingPreview=null;BridgingPicked?.Invoke(this,new(session.Source,item));}
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        InvalidateVisual();
    }
    private bool MoveBridging(Point at)
    {
        if(panning || bridgingSession is not {} session)return false;
        try{bridgingPreview=session.Preview(PickDrawingPoint(at));}catch(Exception ex)when(MainWindow.IsUserError(ex)){bridgingPreview=null;Report(ex.Message);}
        InvalidateOverlay();return true;
    }
    private bool ReleaseBridging(Point at)
    {
        if(panning || bridgingSession?.First is not {} first)return false;
        if(IsMouseCaptured)ReleaseMouseCapture();
        if(PickDrawingPoint(at)!=first)PickBridging(at);return true;
    }
    private void DrawBridging(DrawingContext dc)
    {
        if(ShowBridgingReferencePoints && annotationProject is {} p && LayerVisible("BRIDGING") && LayerVisible("JOISTS"))
        {
            var guides=BridgingGuides.For(p);var shown=false;
            foreach(var j in ModelJoists())if(guides.TryGetValue(j.Id,out var guide))
                foreach(var point in guide.Points){dc.DrawEllipse(Brushes.LimeGreen,null,Map(World(point)),3,3);shown=true;}
            if(shown)DrawText(dc,BridgingGuides.Scope,new Point(12,Math.Max(20,ActualHeight-18)),Brushes.LimeGreen,10);
        }
        if(bridgingPreview is {} item)DrawAnnotation(dc,item,item.Geometry(annotationProject!),SelectionBrush,false);
        if(bridgingSession?.First is {} first)dc.DrawEllipse(BackgroundBrush,new Pen(SelectionBrush,1),Map(World(first)),4,4);
    }
    private IEnumerable<(int Index,PlanPoint Point)> BridgingGrips(DrawingAnnotation row)
    {
        if(!row.IsLinkedBridging){yield return(0,row.Start);yield return(1,row.End);}
        yield return(-1,BridgingDrawing.Center(annotationProject!,row));
        if(row.BridgingStyle!.ShowLabel)yield return(-2,BridgingDrawing.LabelPoint(annotationProject!,row));
    }
    internal void ReviewBridgingPointer(PlanPoint point,string action)
    {EnsureView();var at=Map(World(point));if(action=="pick")PickBridging(at);else if(action=="move")MoveBridging(at);else if(action=="release")ReleaseBridging(at);else throw new ArgumentException("Unknown bridging pointer action.");}
}
