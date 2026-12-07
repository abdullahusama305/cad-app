using System.Collections.Immutable;

namespace JoistDetailer.Core;

/// <summary>Engineer-requested presentation standard (November 2026). No structural rules.</summary>
public static class FixedDrawingStyle
{
    public const string FontFamily = "Arial";
    public const string FontFile = "arial.ttf";
    public const string Background = "#000000";
    public static ImmutableArray<CadLayerDefinition> Layers { get; } =
    [
        new("BEAMS", "#244A9C", "Continuous", .50m),
        new("JOISTS", "#D000A0", "Continuous", .50m),
        new("JOIST_GRAPHICS", "#D000A0", "Continuous", .50m),
        new("JOIST_GIRDERS", "#D000A0", "Continuous", .50m),
        new("COLUMNS", "#FFFFFF", "Continuous", .50m),
        new("WALLS", "#B0B0B0", "Continuous", .40m),
        new("BEARING", "#FFFFFF", "Continuous", .40m),
        new("BRIDGING", "#00B050", "Continuous", .25m),
        new("BRIDGING_LABELS", "#FFFFFF", "Continuous", .18m),
        new("DECK", "#B0B0B0", "Continuous", .30m),
        new("DECK_RIBS", "#B0B0B0", "Continuous", .18m),
        new("GRID", "#A0A0A0", CadLinePatterns.VideoGrid, .18m),
        new("GRID_MARKS", "#FFFFFF", "Continuous", .25m),
        new("DIMENSIONS", "#FFFFFF", "Continuous", .18m),
        new("TEXT", "#FFFFFF", "Continuous", .18m),
        new("MEMBER_LABELS", "#FFFFFF", "Continuous", .18m),
        new("LEADERS", "#FFFFFF", "Continuous", .18m),
        new("DETAILS", "#FFFFFF", "Continuous", .35m),
        new("SECTION_MARKS", "#FFFFFF", "Continuous", .35m),
        new("SECTION_CUT", "#FFFFFF", "Continuous", .50m),
        new("CENTERLINE", "#808080", "Center", .18m),
        new("HIDDEN", "#808080", "Hidden", .18m),
        new("REFERENCE", "#606060", "Continuous", .13m),
        new("CONSTRUCTION", "#606060", "Dashed", .13m),
        new("ARCHITECTURAL", "#606060", "Continuous", .13m),
        new("REVISION", "#FFFFFF", "Continuous", .25m),
        new("OPENINGS", "#FFFFFF", "Continuous", .35m),
        new("DUCT", "#B0B0B0", "Continuous", .18m),
        new("JD_SHEET", "#FFFFFF", "Continuous", .50m),
        new("SHEET_INNER", "#FFFFFF", "Continuous", .25m)
    ];

    public static CadLayerDefinition? Find(string name) => Layers.FirstOrDefault(l =>
        string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
    public static CadLayerDefinition Apply(CadLayerDefinition layer) => Find(layer.Name) is {} standard
        ? layer with { ScreenColorHex = standard.ScreenColorHex, LineweightMillimeters = standard.LineweightMillimeters }
        : layer;
    public static double ScreenStroke(string layer) => (double)(Find(layer)?.LineweightMillimeters ?? .18m) * 96 / 25.4;

    // The camera transforms insertion points only. Paper-style text and symbols use DIPs,
    // so zoom and monitor DPI cannot change their apparent size relative to UI controls.
    public static double AnnotationHeight(Length? modelHeight, int drawingScale, double defaultDip = 12) =>
        modelHeight is {} h ? Math.Clamp((double)h.Inches / Math.Max(1, drawingScale) * 96, 10, 48) : defaultDip;
    public const double BubbleRadiusDip = 13;

    public static string AnnotationLines(DrawingAnnotation item) => item.Kind switch
    {
        AnnotationKind.JoistEndDiagram or AnnotationKind.GirderElevation => "JOIST_GRAPHICS",
        AnnotationKind.SeatConnectionDiagram => "BEARING",
        AnnotationKind.DetailCallout => "SECTION_MARKS",
        AnnotationKind.LeaderNote => "LEADERS",
        AnnotationKind.RevisionCloud => "REVISION",
        AnnotationKind.EdgeOfDeck => "DIMENSIONS",
        _ => item.Layer
    };
}
