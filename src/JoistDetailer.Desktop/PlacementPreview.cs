using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed class SupportSelectedEventArgs(Guid supportId) : EventArgs
{
    public Guid SupportId { get; } = supportId;
}

public sealed class PlacedJoistSelectedEventArgs(Guid joistId) : EventArgs
{
    public Guid JoistId { get; } = joistId;
}

public sealed class PlacementPreview : FrameworkElement
{
    private static readonly Brush SelectionBrush = BrushFrom(255, 184, 77);
    private ImmutableArray<SupportElement> supports = [];
    private ImmutableArray<JoistInstance> joists = [];
    private string? planId;
    private bool hasView;
    private double pixelsPerInch = 1;
    private double centerX;
    private double centerY;
    private bool panning;
    private Point panPoint;
    private Guid? selectedSupportId;
    private Guid? selectedJoistId;
    private ProjectSettings settings = ProjectSettings.ProposedDefaults;

    public PlacementPreview()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    public event EventHandler<SupportSelectedEventArgs>? SupportSelected;
    public event EventHandler<PlacedJoistSelectedEventArgs>? JoistSelected;

    public ProjectSettings Settings
    {
        get => settings;
        set { settings = value ?? ProjectSettings.ProposedDefaults; InvalidateVisual(); }
    }

    private Brush BackgroundBrush => BrushFrom(FixedDrawingStyle.Background);
    private Brush BeamBrush => LayerBrush("BEAMS");
    private Brush WallBrush => LayerBrush("WALLS");
    private Brush ColumnBrush => LayerBrush("COLUMNS");
    private Brush JoistBrush => LayerBrush("JOISTS");
    private Brush LayerBrush(string name) => BrushFrom(settings.Layer(name).ScreenColorHex);

    public ImmutableArray<SupportElement> Supports
    {
        get => supports;
        set { supports = value.IsDefault ? [] : value; ResetView(); InvalidateVisual(); }
    }

    public ImmutableArray<JoistInstance> Joists
    {
        get => joists;
        set { joists = value.IsDefault ? [] : value; ResetView(); InvalidateVisual(); }
    }

    public string? PlanId
    {
        get => planId;
        set { if (planId == value) return; planId = value; ResetView(); InvalidateVisual(); }
    }

    public Guid? SelectedSupportId
    {
        get => selectedSupportId;
        set { selectedSupportId = value; InvalidateVisual(); }
    }

    public Guid? SelectedJoistId
    {
        get => selectedJoistId;
        set { selectedJoistId = value; InvalidateVisual(); }
    }

    public void ZoomExtents() { ResetView(); InvalidateVisual(); }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        drawing.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, ActualWidth, ActualHeight));
        var planSupports = PlanSupports().ToArray();
        if (planSupports.Length == 0)
        {
            DrawText(drawing, "Add supports for this plan, then place joists between them.",
                new Point(20, Math.Max(20, ActualHeight / 2)), Brushes.LightSlateGray, 13);
            return;
        }
        EnsureView();
        foreach (var support in planSupports) DrawSupport(drawing, support);
        foreach (var joist in PlanJoists().Where(j => j.Placement is not null)) DrawJoist(drawing, joist);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        var at = e.GetPosition(this);
        if (e.ChangedButton == MouseButton.Middle && e.ClickCount == 2)
        {
            ZoomExtents(); e.Handled = true; return;
        }
        if (e.ChangedButton == MouseButton.Middle
            || (e.ChangedButton == MouseButton.Left && Keyboard.IsKeyDown(Key.Space)))
        {
            panning = true; panPoint = at; Cursor = Cursors.SizeAll; CaptureMouse(); e.Handled = true; return;
        }
        if (e.ChangedButton != MouseButton.Left) return;
        var joist = HitJoist(at);
        if (joist is not null)
        {
            SelectedJoistId = joist.Id; SelectedSupportId = null;
            JoistSelected?.Invoke(this, new PlacedJoistSelectedEventArgs(joist.Id));
            InvalidateVisual(); e.Handled = true; return;
        }
        var support = HitSupport(at);
        if (support is not null)
        {
            SelectedSupportId = support.Id; SelectedJoistId = null;
            SupportSelected?.Invoke(this, new SupportSelectedEventArgs(support.Id));
            InvalidateVisual(); e.Handled = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!panning) return;
        var at = e.GetPosition(this);
        centerX -= (at.X - panPoint.X) / pixelsPerInch;
        centerY += (at.Y - panPoint.Y) / pixelsPerInch;
        panPoint = at;
        InvalidateVisual();
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (!panning) return;
        panning = false; Cursor = Cursors.Arrow; ReleaseMouseCapture(); e.Handled = true;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!PlanSupports().Any()) return;
        EnsureView();
        var at = e.GetPosition(this);
        var world = Unmap(at);
        pixelsPerInch = Math.Clamp(pixelsPerInch * (e.Delta > 0 ? 1.2 : 1 / 1.2), .002, 200);
        centerX = world.X - (at.X - ActualWidth / 2) / pixelsPerInch;
        centerY = world.Y + (at.Y - ActualHeight / 2) / pixelsPerInch;
        InvalidateVisual(); e.Handled = true;
    }

    private void DrawSupport(DrawingContext drawing, SupportElement support)
    {
        var selected = SelectedSupportId == support.Id;
        var brush = selected ? SelectionBrush : support.Kind switch
        {
            SupportKind.Column => ColumnBrush,
            SupportKind.ConcreteWall => WallBrush,
            SupportKind.JoistGirder => LayerBrush("JOIST_GIRDERS"),
            _ => BeamBrush
        };
        var start = Map(support.Start); var end = Map(support.End);
        if (support.Kind == SupportKind.Column)
        {
            drawing.DrawRectangle(BackgroundBrush, new Pen(brush, FixedDrawingStyle.ScreenStroke("COLUMNS")+(selected?.5:0)),
                new Rect(start.X - 7, start.Y - 7, 14, 14));
            var angle = (double)support.RotationDegrees * Math.PI / 180;
            drawing.DrawLine(new Pen(brush, FixedDrawingStyle.ScreenStroke("COLUMNS")), start,
                new Point(start.X + Math.Cos(angle) * 12, start.Y - Math.Sin(angle) * 12));
        }
        else
        {
            var thickness=FixedDrawingStyle.ScreenStroke(support.Kind==SupportKind.ConcreteWall?"WALLS":"BEAMS")+(selected?.5:0);
            drawing.DrawLine(new Pen(brush, thickness), start, end);
        }
        var labelAt = support.Kind == SupportKind.Column ? start :
            new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        DrawText(drawing, support.Name, new Point(labelAt.X + 7, labelAt.Y + 5), LayerBrush("TEXT"), 12);
    }

    private void DrawJoist(DrawingContext drawing, JoistInstance joist)
    {
        var points = PlacementOperations.Resolve(joist.Placement!, Supports, joist.PlanId);
        var start = Map(points.Start); var end = Map(points.End);
        var brush = SelectedJoistId == joist.Id ? SelectionBrush : JoistBrush;
        drawing.DrawLine(new Pen(brush, FixedDrawingStyle.ScreenStroke("JOISTS")+(SelectedJoistId==joist.Id?.5:0)), start, end);
        drawing.DrawEllipse(BackgroundBrush, new Pen(brush, FixedDrawingStyle.ScreenStroke("COLUMNS")), start, 3, 3);
        drawing.DrawEllipse(BackgroundBrush, new Pen(brush, 1), end, 3, 3);
        var text = MakeText(joist.PieceMark, LayerBrush("TEXT"), 12);
        drawing.DrawText(text, new Point((start.X + end.X - text.Width) / 2,
            (start.Y + end.Y - text.Height) / 2));
    }

    private JoistInstance? HitJoist(Point at) => PlanJoists().Where(j => j.Placement is not null)
        .Select(joist => (Joist: joist, Points: PlacementOperations.Resolve(joist.Placement!, Supports, joist.PlanId)))
        .Select(item => (item.Joist, Distance: DistanceToSegment(at, Map(item.Points.Start), Map(item.Points.End))))
        .Where(item => item.Distance <= 8).OrderBy(item => item.Distance).Select(item => item.Joist).FirstOrDefault();

    private SupportElement? HitSupport(Point at) => PlanSupports()
        .Select(support => (Support: support, Distance: support.Kind == SupportKind.Column
            ? Distance(at, Map(support.Start))
            : DistanceToSegment(at, Map(support.Start), Map(support.End))))
        .Where(item => item.Distance <= 9).OrderBy(item => item.Distance).Select(item => item.Support).FirstOrDefault();

    private IEnumerable<SupportElement> PlanSupports() => Supports.Where(s => s.PlanId == PlanId);
    private IEnumerable<JoistInstance> PlanJoists() => Joists.Where(j => j.PlanId == PlanId);

    private void EnsureView()
    {
        if (hasView || ActualWidth <= 0 || ActualHeight <= 0) return;
        var points = PlanSupports().SelectMany(s => new[] { s.Start, s.End }).ToList();
        if (points.Count == 0) return;
        var minX = points.Min(p => (double)p.X.Inches); var maxX = points.Max(p => (double)p.X.Inches);
        var minY = points.Min(p => (double)p.Y.Inches); var maxY = points.Max(p => (double)p.Y.Inches);
        if (maxX <= minX) { minX -= 12; maxX += 12; }
        if (maxY <= minY) { minY -= 12; maxY += 12; }
        centerX = (minX + maxX) / 2; centerY = (minY + maxY) / 2;
        pixelsPerInch = Math.Clamp(Math.Min(Math.Max(20, ActualWidth - 72) / (maxX - minX),
            Math.Max(20, ActualHeight - 72) / (maxY - minY)), .002, 200);
        hasView = true;
    }

    private void ResetView() => hasView = false;
    private Point Map(PlanPoint point) => new(ActualWidth / 2 + ((double)point.X.Inches - centerX) * pixelsPerInch,
        ActualHeight / 2 - ((double)point.Y.Inches - centerY) * pixelsPerInch);
    private WorldPoint Unmap(Point point) => new(centerX + (point.X - ActualWidth / 2) / pixelsPerInch,
        centerY - (point.Y - ActualHeight / 2) / pixelsPerInch);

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

    private void DrawText(DrawingContext drawing, string text, Point at, Brush brush, double size) =>
        drawing.DrawText(MakeText(text, brush, size), at);
    private FormattedText MakeText(string text, Brush brush, double size) => new(text,
        CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FixedDrawingStyle.FontFamily),
        size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
    private static SolidColorBrush BrushFrom(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue)); brush.Freeze(); return brush;
    }
    private static SolidColorBrush BrushFrom(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex)!;
        var brush = new SolidColorBrush(color); brush.Freeze(); return brush;
    }
    private readonly record struct WorldPoint(double X, double Y);
}
