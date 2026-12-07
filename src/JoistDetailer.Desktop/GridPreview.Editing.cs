using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed class GridAxisEditedEventArgs(GridAxis axis) : EventArgs
{ public GridAxis Axis { get; } = axis; }
public sealed class CanvasPointEventArgs(PlanPoint point) : EventArgs
{ public PlanPoint Point { get; } = point; }

public sealed partial class GridPreview
{
    private GridAxis? draggedAxis;
    private GridAxis? axisDragPreview;
    private bool dragStartEnd;
    private bool dragBubble;
    private Point axisDragStartPoint;
    public event EventHandler<GridAxisEditedEventArgs>? AxisEdited;
    public event EventHandler? OffsetRequested;
    public event EventHandler<CanvasPointEventArgs>? ColumnPointChosen;
    public bool ScaleGridBubblesWithZoom { get; set; } = false;
    // Screen symbol size is independent of the camera and monitor DPI.
    private double BubbleRadius => FixedDrawingStyle.BubbleRadiusDip;

    private GridAxis Presented(GridAxis axis) => axisDragPreview?.Id == axis.Id ? axisDragPreview : annotationProject is {} p?AxisLevelDisplays.ForPlan(p,axis,modelPlan):axis;
    private Point BubblePoint(GridAxis axis,bool start) => Map(World(GridPresentationOperations.BubbleCenter(Presented(axis),start)));
    private bool HasBubble(GridAxis axis,bool start) => LayerVisible("GRID_MARKS") && (axis.Bubbles == GridBubblePlacement.Both
        || axis.Bubbles == (start ? GridBubblePlacement.Start : GridBubblePlacement.End));

    private bool BeginAxisDrag(Point at)
    {
        if (Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift)) return false;
        var hit = VisibleAxes().SelectMany(axis => new[] { true,false }.Select(start =>
            (Axis:axis, Start:start, Distance:Distance(at,HasBubble(axis,start) ? BubblePoint(axis,start)
                : Map(start ? Endpoints(axis).Start : Endpoints(axis).End)))))
            .Where(item => item.Distance <= BubbleRadius + 8).OrderBy(item => item.Distance).FirstOrDefault();
        if (hit.Axis is null) return false;
        draggedAxis = hit.Axis; axisDragPreview = hit.Axis; dragStartEnd = hit.Start;
        dragBubble = InteractionMode == GridViewportMode.EditBubbles;
        axisDragStartPoint=at;SelectAxis(hit.Axis.Id,true); CaptureMouse();
        Report(dragBubble ? "Move bubble annotation; axis coordinates stay fixed. Esc cancels."
            : "Stretch the drawn axis end. Esc cancels.");
        return true;
    }

    private bool MoveAxisDrag(Point at)
    {
        if (draggedAxis is null) return false;
        if(Distance(at,axisDragStartPoint)<4)return true;
        var point = PickDrawingPoint(at);
        var local=draggedAxis.Transform.Inverse(point);
        try
        {
            axisDragPreview = dragBubble ? GridPresentationOperations.MoveBubble(draggedAxis,dragStartEnd,point)
                : GridPresentationOperations.MoveEnd(draggedAxis,dragStartEnd,
                    draggedAxis.Family == GridAxisFamily.X ? local.Y : local.X);
        }
        catch (ArgumentException)
        {
            axisDragPreview = draggedAxis;
            Report("Axis end must remain beyond its start. Release to keep the original extent.");
        }
        InvalidateVisual(); return true;
    }

    private bool FinishAxisDrag()
    {
        if (draggedAxis is null) return false;
        var original = draggedAxis; var replacement = axisDragPreview ?? original;
        draggedAxis = axisDragPreview = null; ReleaseMouseCapture();
        if (replacement != original) AxisEdited?.Invoke(this,new GridAxisEditedEventArgs(replacement));
        InvalidateVisual(); return true;
    }

    private (PlanPoint Point,string Label)? ExactObjectSnap(Point at)
    {
        if (!settings.ObjectSnapEnabled) return null;
        return CachedObjectSnap(at);
    }

    private PlanPoint PickDrawingPoint(Point at)
    {
        if (ExactObjectSnap(at) is { } snapPoint) return snapPoint.Point;
        var world = Unmap(at);
        return new PlanPoint(SnapCoordinate(world.X),SnapCoordinate(world.Y));
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if(panning){panning=false;InvalidateVisual();UpdateCanvasCursor();}
        if (draggedAxis is not null || selectionStart is not null || draggedMemberLabel is not null || detailDragOriginal is not null || draggedDimensionId is not null) CancelTransientInteraction();
    }

    public event EventHandler? AxisSubstitutionRequested,AxisLevelRequested;
    private void OpenAxisContext(Point at)
    {
        var axis = HitAxis(at);
        if (axis is null) return;
        CancelTransientInteraction();SelectAxis(axis.Id);
        var menu = new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};
        void Add(string title,Action action)
        { var item = new MenuItem { Header = title }; item.Click += (_,_) => action(); menu.Items.Add(item); }
        AddArcActions(menu,axis.Id,"axis");
        Add("Modify axis length…",()=>AxisLevelRequested?.Invoke(this,EventArgs.Empty));
        Add("Axes…",() => EditRequested?.Invoke(this,EventArgs.Empty));
        Add("Offset…",() => OffsetRequested?.Invoke(this,EventArgs.Empty));
        Add("Substitute with construction line",() => AxisSubstitutionRequested?.Invoke(this,EventArgs.Empty));
        Add("Edit axis bubbles",() => InteractionMode = GridViewportMode.EditBubbles);
        Add("Reset bubble positions",() => AxisEdited?.Invoke(this,new GridAxisEditedEventArgs(
            axis with { StartBubbleOffset = default, EndBubbleOffset = default })));
        AddVisibilityActions(menu,axis.Id);
        menu.PlacementTarget = this; menu.IsOpen = true;
    }

    private void DrawBubbleLeader(DrawingContext drawing,GridAxis axis,bool start,Brush brush)
    {
        var ends = Endpoints(axis);
        var anchor = Map(start ? ends.Start : ends.End);
        var center = BubblePoint(axis,start);
        if (Distance(anchor,center) > .01)
        {
            var pen = new Pen(brush,FixedDrawingStyle.ScreenStroke("GRID"));
            var mid = axis.Family == GridAxisFamily.X ? (anchor.Y+center.Y)/2 : (anchor.X+center.X)/2;
            var first = axis.Family == GridAxisFamily.X ? new Point(anchor.X,mid) : new Point(mid,anchor.Y);
            var second = axis.Family == GridAxisFamily.X ? new Point(center.X,mid) : new Point(mid,center.Y);
            drawing.DrawLine(pen,anchor,first); drawing.DrawLine(pen,first,second); drawing.DrawLine(pen,second,center);
        }
        DrawBubble(drawing,center,axis.Name,drawingGroup.Contains(axis.Id) || selectedAxisId==axis.Id || GridSelection.Ids.Contains(axis.Id) ? brush : LayerBrush("GRID_MARKS"));
        if (InteractionMode == GridViewportMode.EditBubbles)
            drawing.DrawRectangle(Brushes.Red,null,new Rect(center.X-3,center.Y-3,6,6));
    }
}
