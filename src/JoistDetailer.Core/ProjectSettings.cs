using System.Collections.Immutable;
using System.Globalization;

namespace JoistDetailer.Core;

public enum DrawingUnitSystem { ArchitecturalImperial }
public enum SheetOrientation { Landscape, Portrait }
public enum SheetSize
{
    Review11x17,
    Small18x24,
    AnsiD22x34,
    Engineering24x36,
    Large30x42,
    Large36x48
}

public sealed record CadLayerDefinition(
    string Name,
    string ScreenColorHex,
    string LineType,
    decimal? LineweightMillimeters);

/// <summary>
/// Project-scoped CAD and output preferences. These proposed defaults come from
/// the supplied general-settings specification, not from structural design data.
/// </summary>
public sealed record ProjectSettings(
    DrawingUnitSystem UnitSystem,
    string WorkspaceBackgroundHex,
    int DrawingScaleDenominator,
    SheetSize SheetSize,
    SheetOrientation SheetOrientation,
    Length MinorGrid,
    Length MajorGrid,
    bool SnapEnabled,
    bool ObjectSnapEnabled,
    bool OrthoEnabled,
    bool PolarTrackingEnabled,
    int DimensionPrecisionDenominator,
    bool PlotLineweights,
    bool MonochromePlot,
    bool CenterDrawing,
    ImmutableArray<CadLayerDefinition> Layers)
{
    public RevisionCloudDefaults? CloudPreferences {get;init;}
    public const int ModelSpaceScaleDenominator = 1;

    public static ProjectSettings ProposedDefaults => new(
        DrawingUnitSystem.ArchitecturalImperial,
        "#000000",
        96,
        SheetSize.Engineering24x36,
        SheetOrientation.Landscape,
        Length.Parse("1'"),
        Length.Parse("5'"),
        true,
        true,
        false,
        false,
        16,
        true,
        true,
        true,
        DefaultLayers);

    public string DrawingScaleLabel => DrawingScaleDenominator switch
    {
        192 => "1/16\" = 1'-0\"",
        96 => "1/8\" = 1'-0\"",
        48 => "1/4\" = 1'-0\"",
        24 => "1/2\" = 1'-0\"",
        12 => "1\" = 1'-0\"",
        _ => $"1:{DrawingScaleDenominator}"
    };

    // Earlier named presets now resolve to the engineer's single fixed presentation standard.
    public static ProjectSettings VideoWorkspaceDefaults => ProposedDefaults.WithFixedDrawingStyle();

    public CadLayerDefinition Layer(string name) => FixedDrawingStyle.Apply(Layers.FirstOrDefault(layer =>
        string.Equals(layer.Name, name, StringComparison.OrdinalIgnoreCase)) ?? FixedDrawingStyle.Find(name)
        ?? throw new KeyNotFoundException($"CAD layer {name} is not defined in project settings."));

    [System.Text.Json.Serialization.JsonIgnore]
    public ImmutableArray<CadLayerDefinition> EffectiveLayers => Layers.Select(FixedDrawingStyle.Apply)
        .Concat(FixedDrawingStyle.Layers.Where(standard => !Layers.Any(l => string.Equals(l.Name,standard.Name,StringComparison.OrdinalIgnoreCase)))).ToImmutableArray();

    public ProjectSettings WithFixedDrawingStyle() => this with
    { WorkspaceBackgroundHex=FixedDrawingStyle.Background, Layers=EffectiveLayers, PlotLineweights=true };

    public ProjectSettings WithSample2Colors() => WithFixedDrawingStyle();

    public ProjectSettings WithVideoGridlines() => this with
    {
        Layers = Layers.Select(layer => string.Equals(layer.Name, "GRID", StringComparison.OrdinalIgnoreCase)
            ? layer with { LineType = CadLinePatterns.VideoGrid } : layer).ToImmutableArray()
    };

    public void Validate()
    {
        CloudPreferences?.Validate(this);
        if (!Enum.IsDefined(UnitSystem)) throw new ArgumentException("Unknown drawing unit system.");
        if (!Enum.IsDefined(SheetSize)) throw new ArgumentException("Unknown sheet size.");
        if (!Enum.IsDefined(SheetOrientation)) throw new ArgumentException("Unknown sheet orientation.");
        ValidateColor(WorkspaceBackgroundHex, "workspace background");
        if (DrawingScaleDenominator is < 1 or > 100000)
            throw new ArgumentOutOfRangeException(nameof(DrawingScaleDenominator), "Drawing scale must be between 1:1 and 1:100000.");
        if (MinorGrid.Inches <= 0) throw new ArgumentException("Minor grid spacing must be positive.");
        if (MajorGrid.Inches < MinorGrid.Inches)
            throw new ArgumentException("Major grid spacing must be greater than or equal to minor grid spacing.");
        if (!IsPowerOfTwo(DimensionPrecisionDenominator) || DimensionPrecisionDenominator > 1024)
            throw new ArgumentException("Dimension precision denominator must be a power of two through 1024.");
        if (Layers.IsDefaultOrEmpty) throw new ArgumentException("At least one CAD layer is required.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var layer in Layers)
        {
            ArgumentNullException.ThrowIfNull(layer);
            ArgumentException.ThrowIfNullOrWhiteSpace(layer.Name);
            ArgumentException.ThrowIfNullOrWhiteSpace(layer.LineType);
            ValidateColor(layer.ScreenColorHex, $"layer {layer.Name}");
            if (layer.LineweightMillimeters is <= 0 or > 2)
                throw new ArgumentException($"Layer {layer.Name} lineweight must be greater than 0 and at most 2 mm.");
            if (!names.Add(layer.Name.Trim())) throw new ArgumentException($"CAD layer {layer.Name} is duplicated.");
        }
        foreach (var required in RequiredLayerNames)
            if (!names.Contains(required)) throw new ArgumentException($"Required CAD layer {required} is missing.");
    }

    private static bool IsPowerOfTwo(int value) => value > 0 && (value & (value - 1)) == 0;

    private static void ValidateColor(string value, string field)
    {
        if (value is null || value.Length != 7 || value[0] != '#'
            || !int.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
            throw new FormatException($"The {field} color must use #RRGGBB format.");
    }

    public static ImmutableArray<string> RequiredLayerNames =>
        ["BEAMS", "JOISTS", "JOIST_GIRDERS", "BRIDGING", "COLUMNS", "DECK", "WALLS",
            "DIMENSIONS", "TEXT", "GRID", "OPENINGS", "DUCT", "DETAILS", "CENTERLINE",
            "HIDDEN", "REFERENCE", "ARCHITECTURAL", "REVISION"];

    public static ImmutableArray<CadLayerDefinition> DefaultLayers => FixedDrawingStyle.Layers;

}
