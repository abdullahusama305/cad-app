namespace JoistDetailer.Core;

/// <summary>A display override never changes the measured distance or model geometry.</summary>
public static class DimensionText
{
    public static string? Normalize(string? text)
    {
        var value = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        Validate(value); return value;
    }
    public static void Validate(string? text)
    {
        if (text is null) return;
        if (string.IsNullOrWhiteSpace(text) || text.Length > 256 || text.Any(char.IsControl)
            || text.IndexOfAny(['\\', '{', '}']) >= 0 || text.Contains("<>") || text.Contains("%%"))
            throw new ArgumentException("Use up to 256 characters of plain dimension text without line breaks or CAD formatting codes. Clear it to show the measurement.");
    }
}
