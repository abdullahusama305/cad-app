using System.Globalization;
using System.Numerics;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

/// <summary>Exact decimal inches. Display formatting never mutates the value.</summary>
public readonly record struct Length
{
    public decimal Inches { get; }

    [JsonConstructor]
    public Length(decimal inches) => Inches = inches;

    public static Length Zero => new(0);
    public static Length operator +(Length a, Length b) => new(ExactDecimal.Add(a.Inches, b.Inches));
    public static Length operator -(Length a, Length b) => new(ExactDecimal.Add(a.Inches, -b.Inches));
    public static Length operator *(Length value, int factor) => new(ExactDecimal.Multiply(value.Inches, factor));
    public static Length operator *(Length value, decimal factor) => new(ExactDecimal.Multiply(value.Inches, factor));

    /// <summary>
    /// Architectural feet/inches, decimal feet/inches, and power-of-two inch
    /// fractions through 1/1024. Unitless and ambiguous inputs are rejected.
    /// Fractions outside this initial grammar are explicitly unsupported.
    /// </summary>
    public static Length Parse(string input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input);
        var text = input.Trim();
        var negative = text.StartsWith('-');
        if (negative || text.StartsWith('+')) text = text[1..].TrimStart();
        decimal feet = 0;
        var footIndex = text.IndexOf('\'');
        if (footIndex >= 0)
        {
            var footText = text[..footIndex].Trim();
            feet = UnsignedDecimal(footText);
            text = text[(footIndex + 1)..].Trim();
            if (text.Length == 0) return new(ExactDecimal.Multiply(feet, negative ? -12 : 12));
            if (feet != decimal.Truncate(feet))
                throw new FormatException("Decimal feet cannot be combined with inches.");
            if (text.StartsWith('-')) text = text[1..].TrimStart();
        }
        if (!text.EndsWith('"'))
            throw new FormatException("Specify feet (') or inches (\").");
        text = text[..^1].Trim();
        decimal inches;
        var fraction = Regex.Match(text, @"^(?:(\d+)[ -]+)?(\d+)/(\d+)$");
        if (fraction.Success)
        {
            var whole = fraction.Groups[1].Success ? UnsignedDecimal(fraction.Groups[1].Value) : 0;
            var numerator = UnsignedDecimal(fraction.Groups[2].Value);
            if (!int.TryParse(fraction.Groups[3].Value, out var denominator)
                || denominator < 1 || denominator > 1024
                || (denominator & (denominator - 1)) != 0)
                throw new FormatException("Use an architectural fraction with a power-of-two denominator through 1024.");
            if (numerator >= denominator)
                throw new FormatException("Use a proper fraction after the whole inches.");
            inches = ExactDecimal.Add(whole, numerator / denominator);
        }
        else inches = UnsignedDecimal(text);
        return new((negative ? -1 : 1) * ExactDecimal.Add(ExactDecimal.Multiply(feet, 12), inches));
    }

    private static decimal UnsignedDecimal(string value)
    {
        if (!Regex.IsMatch(value, @"^\d+(?:\.\d+)?$")
            || !decimal.TryParse(value, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var result))
            throw new FormatException($"Invalid dimension component: {value}");
        var canonicalInput = value.TrimStart('0');
        if (canonicalInput.StartsWith('.')) canonicalInput = "0" + canonicalInput;
        if (canonicalInput.Contains('.')) canonicalInput = canonicalInput.TrimEnd('0').TrimEnd('.');
        if (canonicalInput.Length == 0) canonicalInput = "0";
        if (canonicalInput != result.ToString("0.############################", CultureInfo.InvariantCulture))
            throw new FormatException("The dimension exceeds the supported exact decimal precision.");
        return result;
    }

    /// <summary>Uses fractions when exact; otherwise preserves decimal inches.</summary>
    public string ToArchitecturalExact()
    {
        var magnitude = decimal.Abs(Inches);
        var whole = decimal.Truncate(magnitude);
        var fraction = magnitude - whole;
        var denominator = 1;
        while (denominator <= 1024 && fraction * denominator != decimal.Truncate(fraction * denominator))
            denominator *= 2;
        if (denominator > 1024)
            return Inches.ToString("0.############################", CultureInfo.InvariantCulture) + "\"";
        var feet = decimal.Truncate(whole / 12);
        var inchPart = whole % 12;
        var numerator = fraction * denominator;
        var suffix = numerator == 0 ? "" : " " + numerator.ToString("0", CultureInfo.InvariantCulture) + "/" + denominator;
        return (Inches < 0 ? "-" : "")
            + (feet == 0 ? "" : feet.ToString(CultureInfo.InvariantCulture) + "'-")
            + inchPart.ToString(CultureInfo.InvariantCulture) + suffix + "\"";
    }

    /// <summary>Explicit display rounding policy; the stored value remains exact.</summary>
    public string Format(int denominator, MidpointRounding rounding)
    {
        if (denominator < 1 || denominator > 1024 || (denominator & (denominator - 1)) != 0)
            throw new ArgumentOutOfRangeException(nameof(denominator));
        return new Length(decimal.Round(ExactDecimal.Multiply(Inches, denominator), 0, rounding) / denominator)
            .ToArchitecturalExact();
    }
}

/// <summary>Decimal operators can silently lose low-order digits near their precision limit.</summary>
internal static class ExactDecimal
{
    private static (BigInteger Coefficient, int Scale) Parts(decimal value)
    {
        var bits = decimal.GetBits(value);
        var coefficient = ((BigInteger)(uint)bits[2] << 64) | ((BigInteger)(uint)bits[1] << 32) | (uint)bits[0];
        return ((bits[3] & int.MinValue) != 0 ? -coefficient : coefficient, (bits[3] >> 16) & 0xff);
    }

    public static decimal Add(decimal left, decimal right)
    {
        var a = Parts(left); var b = Parts(right);
        var scale = Math.Max(a.Scale, b.Scale);
        return Compose(a.Coefficient * BigInteger.Pow(10, scale - a.Scale)
            + b.Coefficient * BigInteger.Pow(10, scale - b.Scale), scale);
    }

    public static decimal Multiply(decimal value, int factor)
    {
        var parts = Parts(value);
        return Compose(parts.Coefficient * factor, parts.Scale);
    }

    public static decimal Multiply(decimal left, decimal right)
    {
        var a = Parts(left); var b = Parts(right);
        return Compose(a.Coefficient * b.Coefficient, a.Scale + b.Scale);
    }

    private static decimal Compose(BigInteger coefficient, int scale)
    {
        var negative = coefficient.Sign < 0;
        coefficient = BigInteger.Abs(coefficient);
        while (scale > 0 && coefficient % 10 == 0) { coefficient /= 10; scale--; }
        if (scale > 28 || coefficient >= BigInteger.One << 96)
            throw new OverflowException("The dimension calculation exceeds exact decimal precision. No rounded value was stored.");
        var mask = new BigInteger(uint.MaxValue);
        return new decimal(unchecked((int)(uint)(coefficient & mask)),
            unchecked((int)(uint)((coefficient >> 32) & mask)),
            unchecked((int)(uint)((coefficient >> 64) & mask)), negative, (byte)scale);
    }
}
