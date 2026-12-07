using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private ProjectSnapshot? continueSource;
    private DimensionContinuationSeed? continueSeed;
    private DrawingAnnotation? continuePreview;
    public void BeginContinueDimension(Guid? existing=null)
    {
        CancelTransientInteraction();ClearSelection();if(annotationProject is null || modelPlan is null)throw new ArgumentException("Open a drawing plan first.");
        continueSource=annotationProject;if(existing is {} id)continueSeed=LinearDimensions.Seed(continueSource,id) with {Plan=modelPlan};Cursor=Cursors.Cross;Focus();
        Report(continueSeed is null?"Continuous dimension: drag from an existing distance label to another element. Esc finishes.":"Continue dimension: select the next element. Shift keeps the previous direction. Esc finishes.");
    }
    private void CancelContinueDimension(){continueSource=null;continueSeed=null;continuePreview=null;}
    private DrawingLineReference? ContinueTarget(Point at)=>continueSource is {} p && modelPlan is {} plan?LinkedDimensions.Lines(p,plan,true).Where(l=>l.Reference!=continueSeed?.Reference).Select(l=>(l.Reference,Distance:DistanceToSegment(at,Map(World(l.Start)),Map(World(l.End))))).Where(l=>l.Distance<8).OrderBy(l=>l.Distance).Select(l=>l.Reference).FirstOrDefault():null;
    private DrawingAnnotation? PreviewContinue(Point at)=>continueSource is {} p && continueSeed is {} seed && modelPlan is {} plan && ContinueTarget(at) is {} target?LinearDimensions.Continue(p,plan,seed,target,PickDrawingPoint(at),Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)):null;
    private bool PickContinueDimension(Point at)
    {
        if(continueSource is not {} p)return false;
        try
        {
            if(continueSeed is null)
            {
                var id=HitDimension(at)??HitDetail(at)??throw new ArgumentException("Select an existing distance label first.");
                var segment=-1;if(p.Annotations.FirstOrDefault(a=>a.Id==id) is {} a){var dims=a.Geometry(p).Dimensions;if(!dims.IsEmpty)segment=Enumerable.Range(0,dims.Length).MinBy(i=>DistanceToSegment(at,Map(World(dims[i].Start)),Map(World(dims[i].End))));}
                continueSeed=LinearDimensions.Seed(p,id,segment) with {Plan=modelPlan!};CaptureMouse();Report("Drag to the next element, then release. Shift keeps the last direction.");
            }
            else if(PreviewContinue(at) is {} item)
            {
                if(IsMouseCaptured)ReleaseMouseCapture();DetailChanged?.Invoke(this,new(p,item,null));
                if(annotationProject?.Annotations.Any(a=>a.Id==item.Id)==true)BeginContinueDimension(item.Id);
            }
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        InvalidateVisual();return true;
    }
    private bool MoveContinueDimension(Point at)
    {
        if(continueSource is null)return false;
        try{continuePreview=PreviewContinue(at);}catch(Exception ex)when(MainWindow.IsUserError(ex)){continuePreview=null;Report(ex.Message);}InvalidateOverlay();return true;
    }
    private bool ReleaseContinueDimension(Point at)
    {if(continueSource is null || !IsMouseCaptured)return false;ReleaseMouseCapture();if(continueSeed is not null && ContinueTarget(at) is not null)PickContinueDimension(at);return true;}
    private void DrawContinueDimension(DrawingContext dc){if(continuePreview is {} item && continueSource is {} p)DrawAnnotation(dc,item,item.Geometry(p),SelectionBrush,false);}
    internal void ReviewContinueDimension(PlanPoint point,string action){EnsureView();var at=Map(World(point));if(action=="pick")PickContinueDimension(at);else if(action=="move")MoveContinueDimension(at);else if(action=="release")ReleaseContinueDimension(at);else throw new ArgumentException("Unknown review action.");}
}
public partial class MainWindow
{
    private void StartContinueDimension(object sender,RoutedEventArgs e)=>TryAction(()=>{var id=GridPreview.SelectedDimensionId??GridPreview.SelectedAnnotationId;GridPreview.BeginContinueDimension(id);});
}
