using System.Collections.Immutable;
using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public enum CanvasObjectKind { None, Support, Joist }
public sealed class CanvasObjectEventArgs(Guid? id, CanvasObjectKind kind) : EventArgs
{
    public Guid? Id { get; } = id;
    public CanvasObjectKind Kind { get; } = kind;
}
public sealed class CanvasCoordinatesEventArgs(Length x, Length y) : EventArgs
{
    public Length X { get; } = x;
    public Length Y { get; } = y;
}
public sealed class OffsetSideEventArgs(OffsetDirection direction) : EventArgs
{
    public OffsetDirection Direction { get; } = direction;
}

public sealed partial class GridPreview
{
    private ImmutableArray<SupportElement> modelSupports = [];
    private ImmutableArray<JoistInstance> modelJoists = [];
    private string? modelPlan;
    private HashSet<Guid> pendingMarks = [];
    private Guid? selectedObjectId;
    private CanvasObjectKind selectedObjectKind;
    private Guid? offsetReferenceId;
    private readonly Dictionary<Guid, Rect> joistLabelRects = [];
    public event EventHandler<CanvasObjectEventArgs>? ObjectSelected;
    public event EventHandler? EditRequested;
    public event EventHandler<OffsetSideEventArgs>? OffsetSideChosen;
    public event EventHandler<CanvasCoordinatesEventArgs>? CoordinatesChanged;
    public Guid? SelectedObjectId => selectedObjectId;
    public CanvasObjectKind SelectedObjectKind => selectedObjectKind;

    public void SetModel(ImmutableArray<SupportElement> supports, ImmutableArray<JoistInstance> joists, string? plan)
    {
        if(modelSupports==supports && modelJoists==joists && modelPlan==plan)return;
        joistPlacementCache.Clear();supportSegmentCache.Clear();InvalidateSnapCandidates();
        if (modelPlan != plan) {drawingGroup.Clear();GridSelection.Clear();ResetView();}
        modelSupports = supports; modelJoists = joists; modelPlan = plan;
        pendingMarks = joists.GroupBy(j => j.PieceMark,StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Select(PieceIdentity.Signature).Distinct().Skip(1).Any() || g.Any(j => PieceIdentity.IsStale(j) || j.IsTemporaryMark))
            .SelectMany(g => g.Select(j => j.Id)).ToHashSet();
        selectedObjects.IntersectWith(supports.Select(s => s.Id).Concat(joists.Select(j => j.Id)));
        if (selectedObjectId is not null && !ModelSupports().Any(s => s.Id == selectedObjectId)
            && !ModelJoists().Any(j => j.Id == selectedObjectId)) selectedObjectId = null;
        InvalidateVisual();
    }

    public void CancelTransientInteraction()
    {
        CancelQuickMove();CancelDeckZone();CancelCurvedWall();CancelCurvedBeam();CancelArcTool();CancelRevisionCloud();CancelContinueDimension();CancelLinkedDimension();CancelCanvasDetail(); CancelPrimitive();CancelMemberOffset();
        draggedMemberLabel = null; memberLabelDelta = default;
        draggedAxis = axisDragPreview = null;
        beamFirstPoint = beamHoverPoint = null; joistFirstSupportId = null; selectionStart = null;
        panning = false; draggedDimensionId = null; draggedLabelOffset = draggedNormalOffset = null;
        firstDimensionAxisId = null;firstDimensionMember=null;memberChainHover=null; offsetReferenceId = null; snap = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        InteractionMode = GridViewportMode.Select;
    }

    public void SelectObject(Guid? id, CanvasObjectKind kind)
    {
        drawingGroup.Clear();SelectedAnnotationId=null;SelectedConstructionId=null;GridSelection.Clear();
        selectedObjectId = id; selectedObjectKind = kind;
        selectedObjects.Clear(); if (id is { } selected) selectedObjects.Add(selected);
        selectedAxisId = null; selectedDimensionId = null;
        InvalidateVisual();
    }

    public void ClearSelection()
    {
        SelectObject(null, CanvasObjectKind.None);
        ObjectSelected?.Invoke(this, new CanvasObjectEventArgs(null, CanvasObjectKind.None));
    }

    public void BeginOffsetSide(Guid referenceId)
    {
        offsetReferenceId = referenceId;
        InteractionMode = GridViewportMode.OffsetSide;
        Cursor = System.Windows.Input.Cursors.Cross;
        Report("Offset: click the side of the selected axis for the new items. Esc cancels.");
        Focus();
    }

    private void ChooseOffsetSide(Point at)
    {
        var axis = ReferenceSystem?.Axes.FirstOrDefault(a => a.Id == offsetReferenceId);
        if (axis is null) { InteractionMode = GridViewportMode.Select; return; }
        var world = Unmap(at);
        var local=axis.Transform.Inverse(new(new((decimal)world.X),new((decimal)world.Y)));
        var delta=(double)((axis.Family==GridAxisFamily.X ? local.X:local.Y).Inches-axis.Coordinate.Inches);
        if (Math.Abs(delta) * pixelsPerInch < 4) { Report("Click farther from the reference axis to choose a side."); return; }
        offsetReferenceId = null;
        InteractionMode = GridViewportMode.Select;
        OffsetSideChosen?.Invoke(this, new OffsetSideEventArgs(delta > 0 ? OffsetDirection.Positive : OffsetDirection.Negative));
    }

    private IEnumerable<SupportElement> ModelSupports() => modelSupports.Where(s => s.PlanId == modelPlan && ElementVisible(s.Id) && LayerVisible(DrawingLayers.For(s)));
    private IEnumerable<JoistInstance> ModelJoists() => modelJoists.Where(j => j.PlanId == modelPlan && j.Placement is not null && ElementVisible(j.Id) && LayerVisible("JOISTS"));
    private static WorldPoint World(PlanPoint point) => new((double)point.X.Inches, (double)point.Y.Inches);
    private IEnumerable<WorldPoint> ModelExtents()
    {
        foreach(var s in ModelSupports()) { foreach(var point in CurvedSupports.Points(s))yield return World(point); yield return World(CurvedSupports.LabelPosition(s)); }
        foreach(var j in ModelJoists()) { var points=JoistPoints(j); yield return World((j.Label ?? MemberLabel.Defaults).Position(points.Start,points.End,j.LabelOffset)); }
    }

    private void DrawModel(DrawingContext dc)
    {
        joistLabelRects.Clear(); supportLabelRects.Clear();
        foreach (var support in ModelSupports())
        {
            var drawn=BeamWorkflows.DrawnSegment(support);
            var start = Map(World(drawn.Start)); var end = Map(World(drawn.End));
            var brush = selectedObjects.Contains(support.Id) ? SelectionBrush : LayerBrush(support.Kind switch
            { SupportKind.Column => "COLUMNS", SupportKind.ConcreteWall => "WALLS", SupportKind.JoistGirder => "JOIST_GIRDERS", _ => "BEAMS" });
            var pen = new Pen(brush, FixedDrawingStyle.ScreenStroke(support.Kind==SupportKind.ConcreteWall?"WALLS":"BEAMS")+(selectedObjects.Contains(support.Id)?.5:0));
            if (support.Kind == SupportKind.Column)
            {
                dc.PushTransform(new RotateTransform(-(double)support.RotationDegrees, start.X, start.Y));
                dc.DrawRectangle(null, pen, new Rect(start.X-5,start.Y-5,10,10));
                dc.DrawLine(pen,new(start.X-5,start.Y),new(start.X+5,start.Y)); dc.Pop();
            }
            else
            {
                foreach(var segment in SupportSegments(support))dc.DrawLine(pen,Map(World(segment.Start)),Map(World(segment.End)));
                foreach(var arc in BeamDrawing.WidthArcs(support))foreach(var segment in CurvedSupports.Segments(support with {Curve=arc,Start=arc.Start,End=arc.End,BeamDetail=null}))dc.DrawLine(pen,Map(World(segment.Start)),Map(World(segment.End)));
                foreach(var line in BeamDrawing.WidthLines(support))dc.DrawLine(pen,Map(World(line.Start)),Map(World(line.End)));
            }
            foreach(var line in BeamDrawing.ChannelCue(support))dc.DrawLine(pen,Map(World(line.Start)),Map(World(line.End)));
            foreach(var stud in BeamWorkflows.VisibleStuds(support))
            {
                var glyph=BeamDrawing.StudGeometry(support,stud,new((decimal)(2.5/pixelsPerInch)));
                foreach(var line in glyph.Lines)dc.DrawLine(pen,Map(World(line.Start)),Map(World(line.End)));
                foreach(var circle in glyph.Circles){var r=(double)circle.Radius.Inches*pixelsPerInch;dc.DrawEllipse(null,pen,Map(World(circle.Center)),r,r);}
            }
            var supportLabel = support.Label ?? MemberLabel.Defaults;
            if(!LayerVisible("MEMBER_LABELS")) supportLabel=supportLabel with {ShowMark=false,ShowSection=false,ShowWidth=false};
            if(support.GirderDetail is {} detail)
                foreach(var panel in detail.Panels.Where(panel=>MemberDrawing.VisibleStation(support,panel.Station)))
                {
                    var at=Map(World(GirderDetailing.PanelPosition(support,panel.Station)));
                    dc.DrawEllipse(brush,null,at,3,3); DrawText(dc,panel.Tag,new Point(at.X+5,at.Y-12),LayerBrush("MEMBER_LABELS"),10);
                }
            if(annotationProject is {} sectionProject && LayerVisible("MEMBER_LABELS"))
                foreach(var sectionLabel in GirderSections.Labels(sectionProject,support))
                    DrawMemberLabel(dc,sectionLabel.Text,Map(World(sectionLabel.At)),LayerBrush("MEMBER_LABELS"),FixedDrawingStyle.AnnotationHeight(sectionLabel.TextHeight,settings.DrawingScaleDenominator),sectionLabel.RotationDegrees,false,false);
            var needsMark=annotationProject is {} project && GirderDetailing.NeedsRemark(project,support);
            var supportMark=annotationProject is {} markProject?DrawingMarks.Support(markProject,support):GirderDetailing.Label(support);
            var supportText = supportLabel.Text(supportMark,support.Section,support.DisplaySectionWidth ?? support.Thickness,needsMark);
            if(supportText.Length>0 && support.Kind!=SupportKind.ConcreteWall && ApprovedDesignations.SupportStatus(support)!="VERIFIED") supportText+=" [UNVERIFIED]";
            var labelPoint = Map(World(CurvedSupports.LabelPosition(support,DraggedLabelOffset(support.Id))));
            if (supportText.Length>0) supportLabelRects[support.Id] = DrawMemberLabel(dc,supportText,new(labelPoint.X+6,labelPoint.Y+4),selectedObjects.Contains(support.Id)?SelectionBrush:LayerBrush("MEMBER_LABELS"),12,supportLabel.RotationDegrees,false,false,support.Kind==SupportKind.JoistGirder?DrawingLabelEmphasis.MemberPrefix(supportLabel,supportMark,supportText):0);
        }
        foreach (var joist in ModelJoists())
        {
            var points = JoistPoints(joist);
            var visible=MemberDrawing.Trim(points.Start,points.End,joist.DrawnLengthPercent);
            var start = Map(World(visible.Start)); var end = Map(World(visible.End));
            var brush = selectedObjects.Contains(joist.Id) ? SelectionBrush : LayerBrush("JOISTS");
            dc.DrawLine(new Pen(brush, FixedDrawingStyle.ScreenStroke("JOISTS")+(selectedObjects.Contains(joist.Id)?.5:0)),start,end);
            if(annotationProject is {} sectionProject && LayerVisible("MEMBER_LABELS"))
                foreach(var sectionLabel in SmartSections.Labels(sectionProject,joist))
                    DrawMemberLabel(dc,sectionLabel.Text,Map(World(sectionLabel.At)),LayerBrush("MEMBER_LABELS"),FixedDrawingStyle.AnnotationHeight(sectionLabel.TextHeight,settings.DrawingScaleDenominator),sectionLabel.RotationDegrees,false,false);
            var pending = pendingMarks.Contains(joist.Id);
            var label = joist.Label ?? MemberLabel.Defaults with { ShowSection = false };
            if(!LayerVisible("MEMBER_LABELS")) label=label with {ShowMark=false,ShowSection=false,ShowWidth=false};
            var joistMark=annotationProject is {} markProject?DrawingMarks.Joist(markProject,joist):joist.PieceMark;
            var labelText = label.Text(joistMark,joist.Definition.Designation,null,pending);
            if (labelText.Length == 0) continue;
            if(ApprovedDesignations.JoistStatus(joist.Definition)!="VERIFIED")labelText+=" [UNVERIFIED]";
            var drag = DraggedLabelOffset(joist.Id);
            var at = Map(World(label.Position(points.Start,points.End,new(joist.LabelOffset.X+drag.X,joist.LabelOffset.Y+drag.Y))));
            joistLabelRects[joist.Id] = DrawMemberLabel(dc,labelText,at,selectedObjects.Contains(joist.Id)?SelectionBrush:LayerBrush("MEMBER_LABELS"),12,label.RotationDegrees,true,selectedObjects.Contains(joist.Id),DrawingLabelEmphasis.MemberPrefix(label,joistMark,labelText));
        }
    }

    private double SupportScreenDistance(SupportElement s,Point point)=>SupportSegments(s).Min(line=>DistanceToSegment(point,Map(World(line.Start)),Map(World(line.End))));

    private bool TrySelectModelObject(Point at, bool edit)
    {
        var hits=MemberHits(at);if(hits.Count==0)return false;
        var hit=edit&&hits.Any(h=>h.Id==selectedObjectId)?hits.First(h=>h.Id==selectedObjectId):hits[0];
        ClickSelectObject(hit.Id,(CanvasObjectKind)hit.Kind);
        if(hits.Count>1)Report($"{hits.Count} nearby members · Tab / Shift+Tab cycles them; double-click edits.");
        if (edit && !System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control))
            EditRequested?.Invoke(this,EventArgs.Empty);
        return true;
    }
}
