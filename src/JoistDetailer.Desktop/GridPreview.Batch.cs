using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed class BeamPointsEventArgs(PlanPoint start,PlanPoint end) : EventArgs
{ public PlanPoint Start { get; } = start; public PlanPoint End { get; } = end; }
public sealed class RunSupportsEventArgs(Guid start,Guid end,Length coordinate) : EventArgs
{ public Guid Start { get; } = start; public Guid End { get; } = end; public Length Coordinate { get; } = coordinate; }

public sealed partial class GridPreview
{
    private readonly HashSet<Guid> selectedObjects = [];
    private PlanPoint? beamFirstPoint;
    private PlanPoint? beamHoverPoint;
    private Guid? joistFirstSupportId;
    private Length joistFirstCoordinate;
    private Point? selectionStart;
    private Point selectionEnd;
    private HashSet<Guid> selectionBase = [];
    public IReadOnlyCollection<Guid> SelectedObjectIds => selectedObjects.ToArray();
    public event EventHandler<BeamPointsEventArgs>? BeamPointsChosen;
    public event EventHandler<RunSupportsEventArgs>? RunSupportsChosen;

    public void SelectObjects(IEnumerable<Guid> ids,Guid? primary = null)
    {
        drawingGroup.Clear();SelectedAnnotationId=null;SelectedConstructionId=null;GridSelection.Clear();
        selectedObjects.Clear(); selectedObjects.UnionWith(ids);
        selectedObjectId = primary is { } id && selectedObjects.Contains(id) ? id : selectedObjects.Select(id => (Guid?)id).FirstOrDefault();
        selectedObjectKind = selectedObjectId is null ? CanvasObjectKind.None
            : modelSupports.Any(s => s.Id == selectedObjectId) ? CanvasObjectKind.Support : CanvasObjectKind.Joist;
        selectedAxisId = selectedDimensionId = null;
        InvalidateVisual();
    }

    private void ClickSelectObject(Guid id,CanvasObjectKind kind)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            var ids = selectedObjects.ToHashSet();
            if (!ids.Add(id)) ids.Remove(id);
            SelectObjects(ids,id);
        }
        else SelectObject(id,kind);
        NotifyModelSelection();
    }

    private void NotifyModelSelection()
    {
        ObjectSelected?.Invoke(this,new CanvasObjectEventArgs(selectedObjectId,selectedObjectKind));
        Report($"{selectedObjects.Count} selected · Ctrl+click toggles · Update → Selected elements edits the batch");
    }

    private void BeginBoxSelection(Point at)
    {
        selectionStart = selectionEnd = at;
        selectionBase = Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? selectedObjects.ToHashSet() : [];
        CaptureMouse();
    }

    private bool FinishBoxSelection()
    {
        if (selectionStart is not { } first) return false;
        selectionStart = null; ReleaseMouseCapture();
        var ids = selectionBase.ToHashSet();
        if (Distance(first,selectionEnd) >= 4)
        {
            var rect = new Rect(first,selectionEnd);
            var crossing = selectionEnd.X < first.X;
            var gridOnly=Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift);
            if(gridOnly && SelectGridBox(rect,crossing,true))return true;
            var framingHit=false;
            bool Hit(PlanPoint a,PlanPoint b) => crossing ? SegmentIntersects(rect,Map(World(a)),Map(World(b)))
                : rect.Contains(Map(World(a))) && rect.Contains(Map(World(b)));
            foreach (var support in ModelSupports())
            {var points=CurvedSupports.Points(support,true);var hit=crossing?points.Zip(points.Skip(1),(a,b)=>Hit(a,b)).Any(v=>v):points.All(p=>rect.Contains(Map(World(p))));if(hit){ids.Add(support.Id);framingHit=true;}}
            foreach (var joist in ModelJoists())
            {
                var points = MemberDrawing.Joist(joist,modelSupports);
                if (Hit(points.Start,points.End)) {ids.Add(joist.Id);framingHit=true;}
            }
            if(!framingHit && SelectGridBox(rect,crossing,Keyboard.Modifiers.HasFlag(ModifierKeys.Control)))return true;
        }
        SelectObjects(ids); NotifyModelSelection(); return true;
    }

    private static bool SegmentIntersects(Rect rect,Point a,Point b)
    {
        // Liang–Barsky clipping in screen space, including zero-length column points.
        var low = 0d; var high = 1d;
        bool Clip(double p,double q)
        {
            if (Math.Abs(p) < 1e-12) return q >= 0;
            var t = q/p;
            if (p < 0) low = Math.Max(low,t); else high = Math.Min(high,t);
            return low <= high;
        }
        var dx = b.X-a.X; var dy = b.Y-a.Y;
        return Clip(-dx,a.X-rect.Left) && Clip(dx,rect.Right-a.X)
            && Clip(-dy,a.Y-rect.Top) && Clip(dy,rect.Bottom-a.Y);
    }

    private PlanPoint BeamPoint(Point at)
    {
        var point = PickDrawingPoint(at);
        if (beamFirstPoint is { } first && settings.OrthoEnabled)
            point = decimal.Abs((point.X-first.X).Inches) >= decimal.Abs((point.Y-first.Y).Inches)
                ? point with { Y = first.Y } : point with { X = first.X };
        return point;
    }

    private void HandleBeamClick(Point at)
    {
        if(PickCurvedBeam(at))return;
        var point = BeamPoint(at);
        if (beamFirstPoint is not { } first)
        {
            beamFirstPoint = beamHoverPoint = point;
            Report("Beam: click its end point. Esc cancels the unfinished beam.");
        }
        else if (first == point) Report("Choose a different beam endpoint.");
        else
        {
            beamFirstPoint = beamHoverPoint = null;
            BeamPointsChosen?.Invoke(this,new BeamPointsEventArgs(first,point));
        }
        InvalidateVisual();
    }

    private void HandleRunSupportClick(Point at)
    {
        var support = ModelSupports().Where(s => s.Kind != SupportKind.Column)
            .Select(s => (Item:s,Distance:SupportScreenDistance(s,at)))
            .Where(s => s.Distance <= 8).OrderBy(s => s.Distance).FirstOrDefault().Item;
        if (support is null) { Report("Joist run: click a bearing beam or wall."); return; }
        if (joistFirstSupportId is null)
        {
            joistFirstSupportId = support.Id;
            var point = PickDrawingPoint(at);
            joistFirstCoordinate = support.Start.Y == support.End.Y ? point.X : point.Y;
            Report($"First bearing {support.Name}. Click the other bearing support.");
        }
        else if (joistFirstSupportId == support.Id) Report("Choose a different second bearing support.");
        else
        {
            var first = joistFirstSupportId.Value; joistFirstSupportId = null;
            RunSupportsChosen?.Invoke(this,new RunSupportsEventArgs(first,support.Id,joistFirstCoordinate));
        }
        InvalidateVisual();
    }

    private void DrawBatchInteraction(DrawingContext dc)
    {
        if (selectionStart is { } first)
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(25,80,170,255)),new Pen(SelectionBrush,1),new Rect(first,selectionEnd));
        if (beamFirstPoint is { } start && beamHoverPoint is { } end)
        {
            dc.DrawLine(new Pen(SelectionBrush,1) { DashStyle = DashStyles.Dash },Map(World(start)),Map(World(end)));
            dc.DrawEllipse(null,new Pen(SelectionBrush,1),Map(World(end)),4,4);
        }
        if (joistFirstSupportId is { } id && ModelSupports().FirstOrDefault(s => s.Id == id) is { } support)
            dc.DrawLine(new Pen(SelectionBrush,3),Map(World(support.Start)),Map(World(support.End)));
    }
}
