using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public enum GridViewportMode { Select, Dimension, Pan, OffsetSide, EditBubbles, ColumnPoint, DimensionChain, BeamPoints, JoistRunSupports, DetailPoints, ReferencePoint, MemberChain, DraftPrimitive, DrawingPaste, Bridging, MemberOffsetSide, LinkedDimension, ManualDeckLabel }
public enum GridViewportFilter { All, XAxes, YAxes, VisibleOnly }

public sealed class GridAxisSelectedEventArgs(Guid axisId) : EventArgs
{
    public Guid AxisId { get; } = axisId;
}

public sealed class GridDimensionSelectedEventArgs(Guid dimensionId) : EventArgs
{
    public Guid DimensionId { get; } = dimensionId;
}

public sealed class GridDimensionRequestedEventArgs(
    Guid firstAxisId, Guid secondAxisId, Length lineCoordinate, bool isChain = false) : EventArgs
{
    public bool IsChain { get; } = isChain;
    public Guid FirstAxisId { get; } = firstAxisId;
    public Guid SecondAxisId { get; } = secondAxisId;
    public Length LineCoordinate { get; } = lineCoordinate;
}

public sealed class GridDimensionLabelMovedEventArgs(Guid dimensionId, Length labelOffset, Length normalOffset = default) : EventArgs
{
    public Guid DimensionId { get; } = dimensionId;
    public Length LabelOffset { get; } = labelOffset;
    public Length NormalOffset {get;} = normalOffset;
}

public sealed class GridViewportStatusEventArgs(string message) : EventArgs
{
    public string Message { get; } = message;
}

/// <summary>
/// Interactive grid viewport. View transforms are transient; dimensions and
/// label positions belong to the project model.
/// </summary>
public sealed partial class GridPreview : FrameworkElement
{
    private static readonly Brush SelectionBrush = BrushFrom(105, 125, 255);
    private static readonly Brush SnapBrush = BrushFrom(110, 231, 183);

    private ReferenceSystem? referenceSystem;
    private ImmutableArray<GridDimension> dimensions = [];
    private GridViewportMode interactionMode;
    private GridViewportFilter axisFilter;
    private Guid? selectedAxisId;
    private Guid? selectedDimensionId;
    private Guid? firstDimensionAxisId;
    private Point? chainHover;
    private bool hasView;
    private double pixelsPerInch = 1;
    private double centerX;
    private double centerY;
    private bool panning;
    private Point panPoint;
    private Guid? draggedDimensionId;
    private Length? draggedLabelOffset, draggedNormalOffset;
    private Point dimensionDragStart;
    private bool dragDimensionFreely;
    private SnapResult? snap;
    private readonly Dictionary<Guid, Rect> labelRects = [];
    private readonly Dictionary<Guid, (Point Start, Point End)> dimensionLines = [];
    private ProjectSettings settings = ProjectSettings.ProposedDefaults;

    public GridPreview()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = Cursors.Arrow;
    }

    public event EventHandler<GridAxisSelectedEventArgs>? AxisSelected;
    public event EventHandler<GridDimensionSelectedEventArgs>? DimensionSelected;
    public event EventHandler<GridDimensionRequestedEventArgs>? DimensionRequested;
    public event EventHandler<GridDimensionLabelMovedEventArgs>? DimensionLabelMoved;
    public event EventHandler<GridViewportStatusEventArgs>? StatusChanged;

    public ProjectSettings Settings
    {
        get => settings;
        set { var next=value ?? ProjectSettings.ProposedDefaults;if(ReferenceEquals(settings,next))return;settings=next;snap=null;InvalidateSnapCandidates();InvalidateVisual(); }
    }

    private bool paperPreview;
    internal bool IsPaperPreview {get=>paperPreview;set{if(paperPreview==value)return;paperPreview=value;InvalidateVisual();}}
    private Brush BackgroundBrush => IsPaperPreview ? Brushes.White : CachedColor(FixedDrawingStyle.Background);
    private Brush AxisBrush => LayerBrush("GRID");
    private Brush HiddenAxisBrush => LayerBrush("HIDDEN");
    private Brush InvisibleAxisBrush => LayerBrush("REFERENCE");
    private Brush DimensionBrush => LayerBrush("DIMENSIONS");
    private Brush LayerBrush(string name) => IsPaperPreview ? Brushes.Black : CachedColor(settings.Layer(name).ScreenColorHex);

    public ReferenceSystem? ReferenceSystem
    {
        get => referenceSystem;
        set
        {
            if(ReferenceEquals(referenceSystem,value))return;
            var changedSystem = referenceSystem?.Id != value?.Id;
            InvalidateSnapCandidates();
            referenceSystem = value;
            if (changedSystem) {GridSelection.Clear(); ResetView();}
            InvalidateVisual();
        }
    }

    public ImmutableArray<GridDimension> Dimensions
    {
        get => dimensions;
        set { var next=value.IsDefault?[]:value;if(dimensions==next)return;dimensions=next;InvalidateVisual(); }
    }

    public GridViewportMode InteractionMode
    {
        get => interactionMode;
        set
        {
            CancelQuickMove();
            if(value!=GridViewportMode.BeamPoints)CancelCurvedBeam();CancelDeckZone();CancelCurvedWall();CancelArcTool();CancelRevisionCloud();CancelContinueDimension();if(value!=GridViewportMode.LinkedDimension)CancelLinkedDimension();
            interactionMode = value;
            CancelCanvasDetail(); CancelPrimitive(); CancelDrawingPaste(); CancelBridging();
            if(value!=GridViewportMode.MemberOffsetSide)CancelMemberOffset();
            beamFirstPoint = beamHoverPoint = null; joistFirstSupportId = null; selectionStart = null;
            firstDimensionAxisId = null; firstDimensionMember=null; memberChainHover=null;
            Cursor = value == GridViewportMode.Pan ? Cursors.SizeAll : value == GridViewportMode.Select ? Cursors.Arrow : Cursors.Cross;
            Report(value switch
            {
                GridViewportMode.Dimension => "Dimension mode: click the first grid axis. Press Esc to cancel.",
                GridViewportMode.MemberChain => "Member chain: drag from the first to the last parallel beam or joist. Esc cancels.",
                GridViewportMode.DimensionChain => "Dimension chain: drag from the first to the last parallel axis, or click both. All intervening axes are included. Esc cancels.",
                GridViewportMode.EditBubbles => "Edit axis bubbles: Ctrl+Shift+drag a bubble. Repeat the assigned shortcut or press Esc to finish.",
                GridViewportMode.ReferencePoint => "Pick an exact reference point; object snap follows the project settings.",
                GridViewportMode.ColumnPoint => "Column: select a visible grid or construction-line intersection. Esc finishes.",
                GridViewportMode.BeamPoints => "Beam: click start and end points; repeat for more beams. Esc finishes.",
                GridViewportMode.JoistRunSupports => "Joist run: click the first and second bearing beams/walls, then enter count and spacing. Esc finishes.",
                GridViewportMode.MemberOffsetSide => "Item Offset: click the side for copies; Esc cancels.",
                _ => "Select an item. Ctrl+Shift+drag an axis end to change its drawn extent."
            });
            InvalidateVisual();
        }
    }

    public GridViewportFilter AxisFilter
    {
        get => axisFilter;
        set { if(axisFilter==value)return;axisFilter=value;InvalidateSnapCandidates();ResetView();InvalidateVisual(); }
    }

    public Guid? SelectedAxisId
    {
        get => selectedAxisId;
        set { if(value is {} id && value!=selectedAxisId && !pickingGrid)GridSelection.Pick(JoistDetailer.Workspace.GridSelectionKind.Axis,id,false); selectedAxisId = value; if (value is not null) { drawingGroup.Clear();SelectedAnnotationId=null; SelectedConstructionId=null; selectedObjectId = null; selectedObjects.Clear(); } InvalidateVisual(); }
    }

    public Guid? SelectedDimensionId
    {
        get => selectedDimensionId;
        set { if(value is {} id && value!=selectedDimensionId && !pickingGrid)GridSelection.Pick(JoistDetailer.Workspace.GridSelectionKind.Dimension,id,false); selectedDimensionId = value; if (value is not null) { drawingGroup.Clear();SelectedAnnotationId=null; SelectedConstructionId=null; selectedObjectId = null; selectedObjects.Clear(); } InvalidateVisual(); }
    }

    public void ZoomExtents()
    {
        ResetView();
        InvalidateVisual();
        Report("Zoomed to the extents of the current viewport filter.");
    }

    internal void ReviewZoom(double relativeFactor)
    {
        EnsureView();
        pixelsPerInch=Math.Clamp(pixelsPerInch*relativeFactor,0.002,200);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        drawing.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, ActualWidth, ActualHeight));
        DrawRetainedScene(drawing);
        DrawDimensionChainPreview(drawing); DrawMemberChainPreview(drawing);DrawLinkedDimension(drawing);DrawContinueDimension(drawing);DrawRevisionCloud(drawing);DrawArcTool(drawing);DrawCurvedBeam(drawing);DrawCurvedWall(drawing);DrawDeckZone(drawing);
        DrawSnap(drawing);
        DrawBatchInteraction(drawing);
        DrawCanvasDetail(drawing); DrawPrimitive(drawing); DrawDrawingPaste(drawing); DrawBridging(drawing);DrawMemberOffset(drawing);DrawQuickMove(drawing);DrawCrosshair(drawing);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        var at = e.GetPosition(this);

        if (e.ChangedButton == MouseButton.Right)
        { if(!OpenMemberQuickContext(at) && !OpenDeckContext(at) && !OpenDetailContext(at) && !OpenConstructionContext(at) && !OpenVisibilityContext(at) && !OpenMemberOffsetContext(at)) OpenAxisContext(at); e.Handled = true; return; }

        if (e.ChangedButton == MouseButton.Middle && e.ClickCount == 2)
        {
            ZoomExtents();
            e.Handled = true;
            return;
        }
        if (e.ChangedButton == MouseButton.Middle
            || (e.ChangedButton == MouseButton.Left && InteractionMode == GridViewportMode.Pan)
            || (e.ChangedButton == MouseButton.Left && Keyboard.IsKeyDown(Key.Space)))
        {
            panning = true;
            panPoint = at;
            Cursor = Cursors.SizeAll;
            CaptureMouse();
            e.Handled = true;
            return;
        }
        if (e.ChangedButton != MouseButton.Left) return;
        if(PickQuickMove(at)){e.Handled=true;return;}

        if(PickDeckBundle(at)||EditDeckBundleAt(at,e.ClickCount)||PickDeckZone(at,e.ClickCount)){e.Handled=true;return;}
        if(PickCurvedWall(at)){e.Handled=true;return;}
        if(PickArcTool(at)){e.Handled=true;return;}
        if(PickRevisionCloud(at,e.ClickCount)){e.Handled=true;return;}
        if(PickContinueDimension(at)){e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.ManualDeckLabel){PickManualDeckLabel(at);e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.LinkedDimension){PickLinkedDimension(at);e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.MemberOffsetSide){PickMemberOffset(at);e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.Bridging){PickBridging(at);e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.DrawingPaste){PickDrawingPaste(at);e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.DraftPrimitive){PickPrimitive(at);e.Handled=true;return;}
        if(InteractionMode==GridViewportMode.MemberChain){HandleMemberChain(at);e.Handled=true;return;}
        if (InteractionMode == GridViewportMode.DetailPoints) {HandleDetailClick(at); e.Handled=true; return;}
        if (PickAlignmentItem(at)) {e.Handled=true;return;}
        if (BeginMemberLabelDrag(at)) { e.Handled = true; return; }
        if (InteractionMode == GridViewportMode.BeamPoints) { HandleBeamClick(at); e.Handled = true; return; }
        if (InteractionMode == GridViewportMode.JoistRunSupports) { HandleRunSupportClick(at); e.Handled = true; return; }

        if (InteractionMode is GridViewportMode.ColumnPoint or GridViewportMode.ReferencePoint)
        { ColumnPointChosen?.Invoke(this,new CanvasPointEventArgs(PickDrawingPoint(at))); e.Handled = true; return; }
        if (InteractionMode is GridViewportMode.Select or GridViewportMode.EditBubbles && BeginAxisDrag(at))
        { e.Handled = true; return; }

        if (InteractionMode == GridViewportMode.OffsetSide)
        {
            ChooseOffsetSide(at); e.Handled = true; return;
        }

        if (InteractionMode is GridViewportMode.Dimension or GridViewportMode.DimensionChain)
        {
            HandleDimensionClick(at);
            e.Handled = true;
            return;
        }

        if (SelectOrDragDetail(at,e.ClickCount==2)) {e.Handled=true; return;}
        if (TrySelectModelObject(at, e.ClickCount == 2)) { e.Handled = true; return; }

        if (BeginGridDimensionLabelDrag(at,e.ClickCount==2)) { e.Handled = true; return; }

        var dimensionId = HitDimension(at);
        if (dimensionId is not null)
        {
            SelectDimension(dimensionId.Value);
            if (e.ClickCount == 2) EditRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            return;
        }

        var axis = HitAxis(at);
        if (axis is not null)
        {
            SelectAxis(axis.Id);
            if (e.ClickCount == 2) EditRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
        else if(HitConstruction(at) is {} construction){SelectConstruction(construction.Id);if(e.ClickCount==2)ConstructionEditRequested?.Invoke(this,EventArgs.Empty);e.Handled=true;}
        else { BeginBoxSelection(at); e.Handled = true; }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var at = e.GetPosition(this);
        EnsureView();pointerPosition=at;UpdateCanvasCursor();
        if(panning)
        {
            var camera=new ViewportCamera(centerX,centerY,pixelsPerInch).Pan(at.X-panPoint.X,at.Y-panPoint.Y);
            centerX=camera.CenterX;centerY=camera.CenterY;panPoint=at;InvalidateOverlay();return;
        }
        var coordinates = Unmap(at);
        CoordinatesChanged?.Invoke(this, new CanvasCoordinatesEventArgs(
            new Length((decimal)coordinates.X), new Length((decimal)coordinates.Y)));
        if(MoveQuickMove(at))return;
        if(MoveDeckBundle(at)||MoveDeckZone(at))return;
        if(MoveCurvedWall(at))return;
        if (MoveCurvedBeam(at))return;
        if (MoveArcTool(at))return;
        if (MoveRevisionCloud(at))return;
        if (MoveContinueDimension(at))return;
        if (MoveLinkedDimension(at))return;
        if (MoveMemberOffset(at)) return;
        if (MoveBridging(at)) return;
        if (MoveDrawingPaste(at)) return;
        if (MovePrimitive(at)) return;
        if (MoveCanvasDetail(at)) return;
        if (MoveMemberLabelDrag(at)) return;
        if (MoveAxisDrag(at)) return;
        if (selectionStart is not null) { selectionEnd = at; InvalidateOverlay(); return; }
        if (InteractionMode == GridViewportMode.BeamPoints && beamFirstPoint is not null) beamHoverPoint = BeamPoint(at);
        if (draggedDimensionId is not null && ReferenceSystem is not null)
        {
            var dimension = Dimensions.First(d => d.Id == draggedDimensionId.Value);
            if (TryDimensionAxes(dimension, out var first, out var second))
            {
                var from=Unmap(dimensionDragStart);var to=Unmap(at);
                var localFrom=first.Transform.Inverse(new(new((decimal)from.X),new((decimal)from.Y)));
                var localTo=first.Transform.Inverse(new(new((decimal)to.X),new((decimal)to.Y)));
                var deltaX=localTo.X-localFrom.X;var deltaY=localTo.Y-localFrom.Y;
                draggedLabelOffset=dimension.LabelOffset+SnapCoordinate((double)(first.Family==GridAxisFamily.X?deltaX:deltaY).Inches);
                draggedNormalOffset=dimension.LabelNormalOffset+(dragDimensionFreely?SnapCoordinate((double)(first.Family==GridAxisFamily.X?deltaY:deltaX).Inches):Length.Zero);
                InvalidateVisual();
                Report($"Label shift {draggedLabelOffset.Value.ToArchitecturalExact()} · release to save");
            }
            return;
        }
        chainHover=InteractionMode==GridViewportMode.DimensionChain?at:null;
        memberChainHover=InteractionMode==GridViewportMode.MemberChain?at:null;
        if (InteractionMode != GridViewportMode.OffsetSide) UpdateSnap(at);
        InvalidateOverlay();
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (panning && (e.ChangedButton == MouseButton.Middle || e.ChangedButton == MouseButton.Left))
        {
            panning = false;
            Cursor = InteractionMode == GridViewportMode.Select ? Cursors.Arrow : Cursors.Cross;
            ReleaseMouseCapture();
            InvalidateVisual();UpdateCanvasCursor();Report("Pan complete.");
            e.Handled = true;
            return;
        }

        if(e.ChangedButton==MouseButton.Left&&ReleaseDeckBundle(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && ReleaseCurvedBeam(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && ReleasePrimitive(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && ReleaseRevisionCloud(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && ReleaseContinueDimension(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && ReleaseLinkedDimension(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && InteractionMode==GridViewportMode.Bridging && ReleaseBridging(e.GetPosition(this))){e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && InteractionMode==GridViewportMode.DimensionChain && IsMouseCaptured)ReleaseMouseCapture();
        if(e.ChangedButton==MouseButton.Left && InteractionMode==GridViewportMode.MemberChain && IsMouseCaptured)ReleaseMouseCapture();
        if(e.ChangedButton==MouseButton.Left && InteractionMode==GridViewportMode.MemberChain && firstDimensionMember is {} firstMember && HitDimensionMember(e.GetPosition(this)) is {} lastMember && firstMember!=lastMember){HandleMemberChain(e.GetPosition(this));e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && InteractionMode==GridViewportMode.DimensionChain && firstDimensionAxisId is {} firstId && HitAxis(e.GetPosition(this)) is {} last && last.Id!=firstId){HandleDimensionClick(e.GetPosition(this));chainHover=null;e.Handled=true;return;}
        if(e.ChangedButton==MouseButton.Left && FinishDetailDrag()) {e.Handled=true; return;}
        if (e.ChangedButton == MouseButton.Left && FinishMemberLabelDrag()) { e.Handled = true; return; }
        if (e.ChangedButton == MouseButton.Left && FinishBoxSelection()) { e.Handled = true; return; }
        if (e.ChangedButton == MouseButton.Left && FinishAxisDrag()) { e.Handled = true; return; }
        if (e.ChangedButton == MouseButton.Left && draggedDimensionId is not null)
        {
            var id = draggedDimensionId.Value;
            var dimension=Dimensions.First(d=>d.Id==id);var stored=dimension.LabelOffset;
            var replacement = draggedLabelOffset ?? stored;var normal=draggedNormalOffset??dimension.LabelNormalOffset;
            draggedDimensionId = null;
            draggedLabelOffset = draggedNormalOffset = null;
            ReleaseMouseCapture();
            if (replacement != stored || normal!=dimension.LabelNormalOffset)
                DimensionLabelMoved?.Invoke(this, new GridDimensionLabelMovedEventArgs(id, replacement,normal));
            InvalidateVisual();
            e.Handled = true;
        }
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        EnsureView();
        var at = e.GetPosition(this);
        pointerPosition=at;
        var camera=new ViewportCamera(centerX,centerY,pixelsPerInch).Zoom(new(at.X,at.Y),ActualWidth,ActualHeight,e.Delta);
        pixelsPerInch=camera.Scale;centerX=camera.CenterX;centerY=camera.CenterY;
        InvalidateVisual();
        Report($"Zoom {pixelsPerInch:0.###} pixels/inch");
        e.Handled = true;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);pointerPosition=null;Cursor=Cursors.Arrow;InvalidateOverlay();
        if (panning || draggedDimensionId is not null || draggedAxis is not null || detailDragOriginal is not null) return;
        detailHover=null; detailPreview=null;
        snap = null;
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if(e.Key==Key.Enter && (TryFinishLeaderPath() || TryShapeCurvedWall() || TryCompleteDeckDirection() || TryCompleteArcRadius())){e.Handled=true;return;}
        if(e.Key==Key.Tab && CycleNearbySelection(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))){e.Handled=true;return;}
        if (e.Key != Key.Escape) return;

        CancelTransientInteraction();
        e.Handled = true;
    }

    private void HandleDimensionClick(Point at)
    {
        var axis = HitAxis(at);
        if (axis is null)
        {
            Report("Dimension mode: click directly on a grid axis.");
            return;
        }
        if (firstDimensionAxisId is null)
        {
            firstDimensionAxisId = axis.Id;
            if(InteractionMode==GridViewportMode.DimensionChain)CaptureMouse();
            selectedAxisId = axis.Id;
            AxisSelected?.Invoke(this, new GridAxisSelectedEventArgs(axis.Id));
            Report($"First axis {axis.Name}. Click a second parallel axis.");
            InvalidateVisual();
            return;
        }

        var first = ReferenceSystem!.Axes.Single(a => a.Id == firstDimensionAxisId.Value);
        if (axis.Id == first.Id)
        {
            Report("Choose a different second axis.");
            return;
        }
        if (!GridGeometry.Parallel(axis,first))
        {
            Report("Grid dimensions require two parallel axes.");
            return;
        }

        var world = Unmap(at);
        var local=first.Transform.Inverse(new(new((decimal)world.X),new((decimal)world.Y)));
        var lineCoordinate = SnapCoordinate((double)(first.Family == GridAxisFamily.X ? local.Y.Inches : local.X.Inches));
        var firstId = first.Id;
        firstDimensionAxisId = null;
        DimensionRequested?.Invoke(this,
            new GridDimensionRequestedEventArgs(firstId, axis.Id, lineCoordinate,InteractionMode == GridViewportMode.DimensionChain));
    }

    private void SelectAxis(Guid id,bool additive=false)
    {
        drawingGroup.Clear();SelectedAnnotationId=null;SelectedConstructionId=null;
        selectedObjects.Clear();
        selectedObjectId = null;
        selectedAxisId = id;
        selectedDimensionId = null;
        pickingGrid=true;try{AxisSelected?.Invoke(this,new GridAxisSelectedEventArgs(id));}finally{pickingGrid=false;}
        GridSelection.Pick(JoistDetailer.Workspace.GridSelectionKind.Axis,id,additive);
        var axis = ReferenceSystem!.Axes.Single(a => a.Id == id);
        Report($"Selected axis {axis.Name} at {axis.Coordinate.ToArchitecturalExact()}.");
        InvalidateVisual();
    }

    private void SelectDimension(Guid id,bool additive=false)
    {
        drawingGroup.Clear();SelectedAnnotationId=null;SelectedConstructionId=null;
        selectedObjects.Clear();
        selectedObjectId = null;
        selectedDimensionId = id;
        selectedAxisId = null;
        pickingGrid=true;try{DimensionSelected?.Invoke(this,new GridDimensionSelectedEventArgs(id));}finally{pickingGrid=false;}
        GridSelection.Pick(JoistDetailer.Workspace.GridSelectionKind.Dimension,id,additive);
        var dimension = Dimensions.Single(d => d.Id == id);
        Report($"Selected dimension {FormatDimension(GridDimensionOperations.Measure(ReferenceSystem!, dimension))}.");
        if(additive)Report($"{GridSelection.Ids.Count} dimensions selected; this is the alignment reference.");
        InvalidateVisual();
    }

    private void DrawOrigin(DrawingContext drawing)
    {
        var origin = Map(new WorldPoint((double)ReferenceSystem!.OriginX.Inches,
            (double)ReferenceSystem.OriginY.Inches));
        var pen = new Pen(LayerBrush("REFERENCE"), FixedDrawingStyle.ScreenStroke("REFERENCE")) { DashStyle = DashStyles.Dash };
        drawing.DrawLine(pen, new Point(origin.X - 9, origin.Y), new Point(origin.X + 9, origin.Y));
        drawing.DrawLine(pen, new Point(origin.X, origin.Y - 9), new Point(origin.X, origin.Y + 9));
    }

    private void DrawAxis(DrawingContext drawing, GridAxis axis)
    {
        axis = Presented(axis);
        var endpoints = Endpoints(axis);
        var start = Map(endpoints.Start);
        var end = Map(endpoints.End);
        var brush = axis.State switch
        {
            GridAxisDisplayState.Visible => AxisBrush,
            GridAxisDisplayState.Hidden => HiddenAxisBrush,
            GridAxisDisplayState.Invisible => InvisibleAxisBrush,
            _ => Brushes.Magenta
        };
        var selected = drawingGroup.Contains(axis.Id) || selectedAxisId == axis.Id || firstDimensionAxisId == axis.Id || GridSelection.Kind==JoistDetailer.Workspace.GridSelectionKind.Axis && GridSelection.Ids.Contains(axis.Id);
        var pen = new Pen(selected ? GridSelection.Reference==axis.Id && GridSelection.Ids.Count>1?ReferenceSelectionBrush:SelectionBrush : brush, selected ? 2 : FixedDrawingStyle.ScreenStroke("GRID")) { DashCap = PenLineCap.Flat };
        var lineType = axis.State == GridAxisDisplayState.Hidden ? "HIDDEN" : settings.Layer("GRID").LineType;
        var dashes = CadLinePatterns.ScreenDashes(lineType, settings.DrawingScaleDenominator, pixelsPerInch, pen.Thickness);
        if (dashes.Length > 0) pen.DashStyle = new DashStyle(dashes, 0);
        if (axis.State == GridAxisDisplayState.Invisible) pen.DashStyle = DashStyles.Dot;
        if(GridGeometry.Curve(axis) is {} curve)DrawCircularArc(drawing,curve,pen);else drawing.DrawLine(pen, start, end);

        if (LayerVisible("GRID_MARKS") && axis.Bubbles is GridBubblePlacement.Start or GridBubblePlacement.Both)
            DrawBubbleLeader(drawing, axis, true, pen.Brush);
        if (LayerVisible("GRID_MARKS") && axis.Bubbles is GridBubblePlacement.End or GridBubblePlacement.Both)
            DrawBubbleLeader(drawing, axis, false, pen.Brush);
    }

    private void DrawDimension(DrawingContext drawing, GridDimension dimension)
    {
        if (!TryDimensionAxes(dimension, out var first, out var second)
            || !PassesFilter(first) || !PassesFilter(second)) return;
        var displayed=dimension with {LabelOffset=draggedDimensionId==dimension.Id && draggedLabelOffset is {} off?off:dimension.LabelOffset,LabelNormalOffset=draggedDimensionId==dimension.Id && draggedNormalOffset is {} normal?normal:dimension.LabelNormalOffset};
        var geometry=GridGeometry.Dimension(ReferenceSystem!,displayed);
        var start=Map(World(geometry.Start)); var end=Map(World(geometry.End));
        var selected = drawingGroup.Contains(dimension.Id) || selectedDimensionId == dimension.Id || GridSelection.Kind==JoistDetailer.Workspace.GridSelectionKind.Dimension && GridSelection.Ids.Contains(dimension.Id);
        var brush = selected ? GridSelection.Reference==dimension.Id && GridSelection.Ids.Count>1?ReferenceSelectionBrush:SelectionBrush : DimensionBrush;
        var pen = new Pen(brush, selected ? 1.5 : FixedDrawingStyle.ScreenStroke("DIMENSIONS"));
        drawing.DrawLine(pen, start, end);
        DrawDimensionTick(drawing, start, brush);
        DrawDimensionTick(drawing, end, brush);
        dimensionLines[dimension.Id] = (start, end);

        drawing.DrawLine(pen,Map(World(geometry.ExtensionStart)),start);
        drawing.DrawLine(pen,Map(World(geometry.ExtensionEnd)),end);
        var labelAt=Map(World(geometry.Label));
        var lineAngle=Math.Atan2(end.Y-start.Y,end.X-start.X)*180/Math.PI;
        if(lineAngle>90)lineAngle-=180;if(lineAngle< -90)lineAngle+=180;
        var radians=lineAngle*Math.PI/180;
        var size=FixedDrawingStyle.AnnotationHeight(dimension.LabelHeight,settings.DrawingScaleDenominator,11);
        var gap=size*.5+4;
        labelAt=new Point(labelAt.X+Math.Sin(radians)*gap,labelAt.Y-Math.Cos(radians)*gap);
        var angle=dimension.LabelRotationDegrees is null?lineAngle:-(double)GridDimensionLabels.Rotation(ReferenceSystem!,dimension);
        if(DimensionPreferences.Leader(ReferenceSystem!,displayed) is {} leader)drawing.DrawLine(pen,Map(World(leader.Start)),Map(World(leader.End)));
        var text=MakeText(dimension.CreationPreferences is null ? dimension.TextOverride ?? FormatDimension(GridDimensionOperations.Measure(ReferenceSystem!,dimension)) : DimensionPreferences.GridText(ReferenceSystem!,dimension),brush,size);
        var localRect=new Rect(labelAt.X-text.Width/2-4,labelAt.Y-text.Height/2-2,text.Width+8,text.Height+4);
        var rotation=new RotateTransform(angle,labelAt.X,labelAt.Y);
        var rect=rotation.TransformBounds(localRect);
        drawing.PushTransform(rotation); drawing.DrawRectangle(BackgroundBrush,null,localRect);
        drawing.DrawText(text,new Point(labelAt.X-text.Width/2,labelAt.Y-text.Height/2)); drawing.Pop();
        labelRects[dimension.Id] = rect;
    }

    private static void DrawDimensionTick(DrawingContext drawing, Point point, Brush brush) =>
        drawing.DrawLine(new Pen(brush, FixedDrawingStyle.ScreenStroke("DIMENSIONS")), new Point(point.X - 4, point.Y + 4),
            new Point(point.X + 4, point.Y - 4));

    private void DrawSnap(DrawingContext drawing)
    {
        if (snap is null) return;
        var point = Map(snap.Value.Point);
        var pen = new Pen(SnapBrush, 1.4);
        drawing.DrawEllipse(null, pen, point, 6, 6);
        drawing.DrawLine(pen, new Point(point.X - 9, point.Y), new Point(point.X + 9, point.Y));
        drawing.DrawLine(pen, new Point(point.X, point.Y - 9), new Point(point.X, point.Y + 9));
    }

    private void DrawBubble(DrawingContext drawing, Point center, string name, Brush brush)
    {
        var radius = BubbleRadius;
        drawing.DrawEllipse(BackgroundBrush, new Pen(brush, FixedDrawingStyle.ScreenStroke("GRID_MARKS")), center, radius, radius);
        if (radius < 2) return;
        var fontSize = Math.Min(1000,radius * .77);
        var text = MakeText(name, brush, fontSize);
        if (text.Width > radius * 1.8)
            text = MakeText(name, brush, Math.Max(.1,fontSize * radius * 1.8 / text.Width));
        drawing.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
    }

    private void UpdateSnap(Point at)
    {
        if (InteractionMode == GridViewportMode.BeamPoints && beamFirstPoint is not null && settings.OrthoEnabled)
        {
            var point = BeamPoint(at);
            snap = new SnapResult(World(point),$"Ortho beam endpoint · X {point.X.ToArchitecturalExact()}, Y {point.Y.ToArchitecturalExact()}");
            Report(snap.Value.Description); return;
        }
        if (ExactObjectSnap(at) is { } exact)
        {
            snap = new SnapResult(World(exact.Point),$"{exact.Label} · X {exact.Point.X.ToArchitecturalExact()}, Y {exact.Point.Y.ToArchitecturalExact()}");
            Report(snap.Value.Description); return;
        }
        if (ReferenceSystem is null) { snap = null; return; }
        var world = Unmap(at);
        if (!settings.ObjectSnapEnabled)
        {
            snap = null;
            Report($"Object snap off · X {FormatDimension(new Length((decimal)world.X))}, "
                + $"Y {FormatDimension(new Length((decimal)world.Y))}");
            return;
        }
        var axes = VisibleAxes().ToArray();
        var nearest = axes.Select(axis => (Axis: axis, Point: ClosestPoint(axis, world)))
            .Select(item => (item.Axis, item.Point, Distance: Distance(Map(item.Point), at)))
            .Where(item => item.Distance <= 10).OrderBy(item => item.Distance).FirstOrDefault();
        if (nearest.Axis is not null)
        {
            snap = new SnapResult(nearest.Point,
                $"Axis {nearest.Axis.Name} · X {new Length((decimal)nearest.Point.X).ToArchitecturalExact()}, Y {new Length((decimal)nearest.Point.Y).ToArchitecturalExact()}");
            Report(snap.Value.Description);
        }
        else
        {
            snap = null;
            Report($"X {FormatDimension(new Length((decimal)world.X))}, "
                + $"Y {FormatDimension(new Length((decimal)world.Y))}");
        }
    }

    private GridAxis? HitAxis(Point at) => VisibleAxes()
        .Select(axis => (Axis: axis, Ends: Endpoints(axis)))
        .Select(item => (item.Axis, Distance: Math.Min(GridGeometry.Curve(item.Axis) is {} curve?CurveDistance(at,curve):DistanceToSegment(at,
            Map(item.Ends.Start), Map(item.Ends.End)), Math.Min(
                item.Axis.Bubbles is GridBubblePlacement.Start or GridBubblePlacement.Both ? Math.Max(0,Distance(at,BubblePoint(item.Axis,true))-BubbleRadius) : double.MaxValue,
                item.Axis.Bubbles is GridBubblePlacement.End or GridBubblePlacement.Both ? Math.Max(0,Distance(at,BubblePoint(item.Axis,false))-BubbleRadius) : double.MaxValue))))
        .Where(item => item.Distance <= 8)
        .OrderBy(item => item.Distance)
        .Select(item => item.Axis)
        .FirstOrDefault();

    private Guid? HitDimension(Point at)
    {
        var hit = dimensionLines.Select(pair => (pair.Key,
                Distance: DistanceToSegment(at, pair.Value.Start, pair.Value.End)))
            .Where(item => item.Distance <= 7).OrderBy(item => item.Distance).FirstOrDefault();
        return hit.Key == Guid.Empty ? null : hit.Key;
    }

    private bool TryDimensionAxes(GridDimension dimension, out GridAxis first, out GridAxis second)
    {
        first = ReferenceSystem?.Axes.FirstOrDefault(a => a.Id == dimension.FirstAxisId)!;
        second = ReferenceSystem?.Axes.FirstOrDefault(a => a.Id == dimension.SecondAxisId)!;
        return first is not null && second is not null && GridGeometry.Parallel(first,second);
    }

    private IEnumerable<GridAxis> VisibleAxes() => ReferenceSystem?.Axes.Where(a=>LayerVisible("GRID") && a.State!=GridAxisDisplayState.Invisible && ElementVisible(a.Id) && PassesFilter(a)).Select(a=>annotationProject is {} p?AxisLevelDisplays.ForPlan(p,a,modelPlan):a) ?? [];

    private bool PassesFilter(GridAxis axis) => AxisFilter switch
    {
        GridViewportFilter.XAxes => axis.Family == GridAxisFamily.X,
        GridViewportFilter.YAxes => axis.Family == GridAxisFamily.Y,
        GridViewportFilter.VisibleOnly => axis.State == GridAxisDisplayState.Visible,
        _ => true
    };

    private void EnsureView()
    {
        if (hasView || ActualWidth <= 0 || ActualHeight <= 0) return;
        var points = VisibleAxes().SelectMany(axis =>
        {
            var ends = Endpoints(axis);
            return new[] { ends.Start, ends.End,
                World(GridPresentationOperations.BubbleCenter(axis,true)), World(GridPresentationOperations.BubbleCenter(axis,false)) };
        }).ToList();
        points.Add(new WorldPoint((double)(ReferenceSystem?.OriginX.Inches ?? 0),
            (double)(ReferenceSystem?.OriginY.Inches ?? 0)));
        points.AddRange(VisibleAxes().Where(a=>a.Curve is not null).SelectMany(a=>CurveBounds(GridGeometry.Curve(a)!)).Select(World));
        points.AddRange(VisibleConstructionLines().Where(l=>l.Curve is not null).SelectMany(l=>CurveBounds(l.Curve!)).Select(World));
        points.AddRange(ModelExtents());
        points.AddRange(VisibleConstructionLines().SelectMany(l=>new[]{World(l.Start),World(l.End)}));
        points.AddRange(AnnotationExtents());
        foreach (var dimension in Dimensions.Where(d => LayerVisible("DIMENSIONS") && d.ReferenceSystemId == ReferenceSystem?.Id))
        {
            if (!TryDimensionAxes(dimension, out var first, out var second)
                || !PassesFilter(first) || !PassesFilter(second)) continue;
            var g=GridGeometry.Dimension(ReferenceSystem!,dimension);
            points.Add(World(g.Start)); points.Add(World(g.End)); points.Add(World(g.Label));
            if(dimension.LabelHeight is not null)points.AddRange(StyledTextExtents(GridDimensionLabels.Label(ReferenceSystem!,dimension,settings.DrawingScaleDenominator)));
        }
        var minX = points.Min(p => p.X); var maxX = points.Max(p => p.X);
        var minY = points.Min(p => p.Y); var maxY = points.Max(p => p.Y);
        if (maxX <= minX) { minX -= 12; maxX += 12; }
        if (maxY <= minY) { minY -= 12; maxY += 12; }
        centerX = (minX + maxX) / 2;
        centerY = (minY + maxY) / 2;
        pixelsPerInch = Math.Clamp(Math.Min(Math.Max(20, ActualWidth - 72) / (maxX - minX),
            Math.Max(20, ActualHeight - 72) / (maxY - minY)), 0.002, 200);
        hasView = true;
    }

    private void ResetView() => hasView = false;

    private Point Map(WorldPoint point) => new(
        ActualWidth / 2 + (point.X - centerX) * pixelsPerInch,
        ActualHeight / 2 - (point.Y - centerY) * pixelsPerInch);

    private WorldPoint Unmap(Point point) => new(
        centerX + (point.X - ActualWidth / 2) / pixelsPerInch,
        centerY - (point.Y - ActualHeight / 2) / pixelsPerInch);

    private static (WorldPoint Start,WorldPoint End) Endpoints(GridAxis axis)
    { var e=GridGeometry.Ends(axis);return(World(e.Start),World(e.End)); }
    private static WorldPoint ClosestPoint(GridAxis axis,WorldPoint point)
    {
        if(GridGeometry.Curve(axis) is {} curve){var p=new PlanPoint(new((decimal)point.X),new((decimal)point.Y));return p==curve.Center?World(curve.Start):World(curve.Point(curve.Fraction(p,true)));}
        var local=axis.Transform.Inverse(new(new((decimal)point.X),new((decimal)point.Y)));
        var along=axis.Family==GridAxisFamily.X ? local.Y:local.X;
        return World(GridGeometry.Point(axis,new(Math.Clamp(along.Inches,axis.Start.Inches,axis.End.Inches))));
    }

    private static double DistanceToSegment(Point point, Point start, Point end)
    {
        var dx = end.X - start.X; var dy = end.Y - start.Y;
        if (dx == 0 && dy == 0) return Distance(point, start);
        var t = Math.Clamp(((point.X - start.X) * dx + (point.Y - start.Y) * dy)
            / (dx * dx + dy * dy), 0, 1);
        return Distance(point, new Point(start.X + t * dx, start.Y + t * dy));
    }

    private static double Distance(Point first, Point second) =>
        Math.Sqrt(Math.Pow(first.X - second.X, 2) + Math.Pow(first.Y - second.Y, 2));

    private static bool Between(double value, double low, double high) => value >= low && value <= high;

    private Length SnapCoordinate(double value)
    {
        var increment = settings.SnapEnabled
            ? settings.MinorGrid.Inches
            : 1m / settings.DimensionPrecisionDenominator;
        return new Length(decimal.Round((decimal)value / increment, 0,
            MidpointRounding.AwayFromZero) * increment);
    }

    private string FormatDimension(Length value) =>
        value.Format(settings.DimensionPrecisionDenominator, MidpointRounding.AwayFromZero);

    private void Report(string message)
    {if(message==lastStatus)return;lastStatus=message;StatusChanged?.Invoke(this,new GridViewportStatusEventArgs(message));}

    private void DrawText(DrawingContext drawing, string text, Point at, Brush brush, double size) =>
        drawing.DrawText(MakeText(text, brush, size), at);

    private FormattedText MakeText(string text,Brush brush,double size)=>CachedText(text,brush,size);

    private static SolidColorBrush BrushFrom(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush BrushFrom(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex)!;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private readonly record struct WorldPoint(double X, double Y);
    private readonly record struct SnapResult(WorldPoint Point, string Description);
}
