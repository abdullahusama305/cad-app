using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed class ProjectSettingsDraft
{
    public RevisionCloudDefaults? CloudPreferences { get; set; }
    public DrawingUnitSystem UnitSystem { get; set; } = DrawingUnitSystem.ArchitecturalImperial;
    public string WorkspaceBackgroundHex { get; set; } = "#151B22";
    public string DrawingScaleDenominator { get; set; } = "96";
    public SheetSize SheetSize { get; set; } = SheetSize.Engineering24x36;
    public SheetOrientation SheetOrientation { get; set; } = SheetOrientation.Landscape;
    public string MinorGrid { get; set; } = "1'";
    public string MajorGrid { get; set; } = "5'";
    public bool SnapEnabled { get; set; } = true;
    public bool ObjectSnapEnabled { get; set; } = true;
    public bool OrthoEnabled { get; set; }
    public bool PolarTrackingEnabled { get; set; }
    public string DimensionPrecisionDenominator { get; set; } = "16";
    public bool PlotLineweights { get; set; } = true;
    public bool MonochromePlot { get; set; } = true;
    public bool CenterDrawing { get; set; } = true;
    public List<CadLayerDraft> Layers { get; set; } = [];

    public static ProjectSettingsDraft From(ProjectSettings settings) => new()
    {
        CloudPreferences = settings.CloudPreferences,
        UnitSystem = settings.UnitSystem,
        WorkspaceBackgroundHex = settings.WorkspaceBackgroundHex,
        DrawingScaleDenominator = settings.DrawingScaleDenominator.ToString(CultureInfo.InvariantCulture),
        SheetSize = settings.SheetSize,
        SheetOrientation = settings.SheetOrientation,
        MinorGrid = settings.MinorGrid.ToArchitecturalExact(),
        MajorGrid = settings.MajorGrid.ToArchitecturalExact(),
        SnapEnabled = settings.SnapEnabled,
        ObjectSnapEnabled = settings.ObjectSnapEnabled,
        OrthoEnabled = settings.OrthoEnabled,
        PolarTrackingEnabled = settings.PolarTrackingEnabled,
        DimensionPrecisionDenominator = settings.DimensionPrecisionDenominator.ToString(CultureInfo.InvariantCulture),
        PlotLineweights = settings.PlotLineweights,
        MonochromePlot = settings.MonochromePlot,
        CenterDrawing = settings.CenterDrawing,
        Layers = settings.Layers.Select(CadLayerDraft.From).ToList()
    };

    public ProjectSettings ToSettings()
    {
        if (!int.TryParse(DrawingScaleDenominator, NumberStyles.None, CultureInfo.InvariantCulture, out var scale))
            throw new FormatException("Drawing scale denominator must be a whole number, such as 96 for 1:96.");
        if (!int.TryParse(DimensionPrecisionDenominator, NumberStyles.None, CultureInfo.InvariantCulture, out var precision))
            throw new FormatException("Dimension precision denominator must be a whole number.");
        var settings = new ProjectSettings(UnitSystem, WorkspaceBackgroundHex.Trim(), scale,
            SheetSize, SheetOrientation, Length.Parse(MinorGrid), Length.Parse(MajorGrid),
            SnapEnabled, ObjectSnapEnabled, OrthoEnabled, PolarTrackingEnabled, precision,
            PlotLineweights, MonochromePlot, CenterDrawing,
            Layers.Select(layer => layer.ToDefinition()).ToImmutableArray()) { CloudPreferences = CloudPreferences };
        settings.Validate();
        return settings;
    }
}

public sealed class CadLayerDraft
{
    public string Name { get; set; } = "";
    public string ScreenColorHex { get; set; } = "#FFFFFF";
    public string LineType { get; set; } = "Continuous";
    public string LineweightMillimeters { get; set; } = "";

    public static CadLayerDraft From(CadLayerDefinition layer) => new()
    {
        Name = layer.Name,
        ScreenColorHex = layer.ScreenColorHex,
        LineType = layer.LineType,
        LineweightMillimeters = layer.LineweightMillimeters?.ToString(CultureInfo.InvariantCulture) ?? ""
    };

    public CadLayerDefinition ToDefinition()
    {
        decimal? lineweight = null;
        if (!string.IsNullOrWhiteSpace(LineweightMillimeters))
        {
            if (!decimal.TryParse(LineweightMillimeters, NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var parsed))
                throw new FormatException($"Layer {Name} lineweight must be a decimal millimeter value or blank.");
            lineweight = parsed;
        }
        return new(Name.Trim(), ScreenColorHex.Trim(), LineType.Trim(), lineweight);
    }
}
