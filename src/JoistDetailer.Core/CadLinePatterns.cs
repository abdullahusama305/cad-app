using System.Collections.Immutable;

namespace JoistDetailer.Core;

/// <summary>Paper-inch strokes (+) and gaps (-), shared by viewport and DWG.</summary>
public static class CadLinePatterns
{
    public const string VideoGrid = "JD_GRID";

    // JD_GRID is a visual calibration, not a recovered source setting.
    // See docs/33-sample2-feature-audit.md: S2V02@0:45 and S2V05@1:30.
    public static ImmutableDictionary<string, ImmutableArray<decimal>> Definitions { get; } =
        new Dictionary<string, ImmutableArray<decimal>>(StringComparer.OrdinalIgnoreCase)
        {
            ["JD_BRIDGE_HORIZONTAL"] = [.16m, -.035m],
            ["JD_BRIDGE_UPLIFT"] = [.01m, -.03m],
            [VideoGrid] = [.625m, -.125m, .125m, -.125m],
            ["HIDDEN"] = [.125m, -.0625m],
            ["CENTER"] = [.75m, -.125m, .125m, -.125m],
            ["DASHED"] = [.25m, -.125m]
        }.ToImmutableDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// WPF dash lengths are multiples of pen width. Divide that width out so
    /// selection changes weight without stretching the pattern. Zoom and drawing
    /// scale affect presentation only; no model coordinates are modified.
    /// Unknown and Continuous types use the same solid fallback as DWG export.
    /// </summary>
    public static double[] ScreenDashes(string lineType, int drawingScale, double pixelsPerInch, double penWidth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(drawingScale);
        if (!double.IsFinite(pixelsPerInch) || pixelsPerInch <= 0)
            throw new ArgumentOutOfRangeException(nameof(pixelsPerInch));
        if (!double.IsFinite(penWidth) || penWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(penWidth));
        if (!Definitions.TryGetValue(lineType.Trim(), out var pattern)) return [];
        return pattern.Select(part => (double)Math.Abs(part) * drawingScale * pixelsPerInch / penWidth).ToArray();
    }
}
