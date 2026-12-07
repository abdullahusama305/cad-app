using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public sealed partial class GridPreview
{
    private AnnotationKind linkedDimensionKind;
    private ProjectSnapshot? linkedDimensionSource;
    private DrawingLineReference? firstLinkedDimension;
    private PlanPoint firstLinkedDimensionPick;
    private Point? linkedDimensionHover;
    public void BeginLinkedDimension(AnnotationKind kind)
    {
        if(!LinkedDimensions.IsKind(kind) || annotationProject is null || modelPlan is null)throw new ArgumentException("Choose an angle or wall-thickness tool on a drawing plan.");
        CancelTransientInteraction();ClearSelection();LabelEditingEnabled=false;linkedDimensionKind=kind;linkedDimensionSource=annotationProject;
        InteractionMode=GridViewportMode.LinkedDimension;Cursor=Cursors.Cross;Focus();
        Report(kind==AnnotationKind.AngularDimension?"Angle: drag from the first line to a nonparallel line. Click–click also works. Esc cancels.":kind==AnnotationKind.PersonalizedOffset?"Personalized Offset: click a member, axis, construction line or drawing-line segment, then enter text, distance and side. Esc finishes.":"Wall Thickness: click a concrete wall with a recorded thickness. Esc finishes.");
    }
    private void CancelLinkedDimension(){linkedDimensionSource=null;firstLinkedDimension=null;linkedDimensionHover=null;}
    private DrawingLineReference? HitLinkedDimension(Point at)=>linkedDimensionSource is {} p && modelPlan is {} plan
        ?LinkedDimensions.Lines(p,plan,true).Where(l=>linkedDimensionKind!=AnnotationKind.WallThicknessDimension || p.Supports.Any(s=>s.Id==l.Reference.ElementId && s.Kind==SupportKind.ConcreteWall))
            .Select(l=>(l.Reference,Distance:DistanceToSegment(at,Map(World(l.Start)),Map(World(l.End)))))
            .Where(x=>x.Distance<=8).OrderBy(x=>x.Distance).Select(x=>x.Reference).FirstOrDefault():null;
    private DrawingAnnotation? LinkedDimensionPreview(Point at)
    {
        if(linkedDimensionKind==AnnotationKind.PersonalizedOffset)return null;
        if(linkedDimensionSource is not {} p || modelPlan is not {} plan || HitLinkedDimension(at) is not {} hit)return null;
        var point=PickDrawingPoint(at);
        if(linkedDimensionKind==AnnotationKind.WallThicknessDimension)return LinkedDimensions.Create(p,plan,linkedDimensionKind,[hit],point);
        if(firstLinkedDimension is not {} first || first==hit)return null;
        return LinkedDimensions.Create(p,plan,linkedDimensionKind,[first,hit],LinkedDimensions.Placement(p,plan,first,hit,firstLinkedDimensionPick,point));
    }
    private void PickLinkedDimension(Point at)
    {
        try
        {
            if(linkedDimensionKind==AnnotationKind.PersonalizedOffset){PickPersonalizedDimension(at);return;}
            if(linkedDimensionKind==AnnotationKind.AngularDimension && firstLinkedDimension is null)
            {
                firstLinkedDimension=HitLinkedDimension(at);firstLinkedDimensionPick=PickDrawingPoint(at);
                if(firstLinkedDimension is not null){CaptureMouse();Report("Drag to a nonparallel line, then release. Esc cancels.");}else Report("Click directly on a member, axis, construction line or drawing-line segment.");
            }
            else if(LinkedDimensionPreview(at) is {} item)
            {
                var source=linkedDimensionSource!;var kind=linkedDimensionKind;if(IsMouseCaptured)ReleaseMouseCapture();
                CancelLinkedDimension();DetailChanged?.Invoke(this,new(source,item,null));BeginLinkedDimension(kind);
            }
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        InvalidateVisual();
    }
    private bool ReleaseLinkedDimension(Point at)
    {
        if(InteractionMode!=GridViewportMode.LinkedDimension || !IsMouseCaptured)return false;
        ReleaseMouseCapture();if(HitLinkedDimension(at) is {} next && firstLinkedDimension is {} first && next!=first)PickLinkedDimension(at);return true;
    }
    private bool MoveLinkedDimension(Point at)
    {if(InteractionMode!=GridViewportMode.LinkedDimension || panning)return false;linkedDimensionHover=at;InvalidateOverlay();return true;}
    private void DrawLinkedDimension(DrawingContext dc)
    {
        if(InteractionMode!=GridViewportMode.LinkedDimension || linkedDimensionSource is not {} p || modelPlan is not {} plan)return;
        if(firstLinkedDimension is {} first){var line=LinkedDimensions.Resolve(p,plan,first);dc.DrawLine(new Pen(SelectionBrush,2),Map(World(line.Start)),Map(World(line.End)));}
        try{if(linkedDimensionHover is {} at && LinkedDimensionPreview(at) is {} a)DrawAnnotation(dc,a,a.Geometry(p),SelectionBrush,false);}catch(ArgumentException){}
    }
    internal void ReviewLinkedDimensionPointer(PlanPoint at,string action)
    {EnsureView();var point=Map(World(at));if(action=="pick")PickLinkedDimension(point);else if(action=="move")MoveLinkedDimension(point);else if(action=="release")ReleaseLinkedDimension(point);else throw new ArgumentException("Unknown review action.");}
}
public partial class MainWindow
{
    private void StartAngleDimension(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginLinkedDimension(AnnotationKind.AngularDimension);});
    private void StartWallThicknessDimension(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginLinkedDimension(AnnotationKind.WallThicknessDimension);});
}
