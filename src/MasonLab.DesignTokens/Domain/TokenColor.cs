using System.Globalization;

namespace MasonLab.DesignTokens.Domain;

/// <summary>An sRGB color with 8-bit channels and an alpha between 0 and 1.</summary>
/// <param name="R">Red, 0-255.</param>
/// <param name="G">Green, 0-255.</param>
/// <param name="B">Blue, 0-255.</param>
/// <param name="Alpha">Opacity, 0-1.</param>
public readonly record struct TokenColor(byte R, byte G, byte B, double Alpha = 1)
{
    /// <summary>Whether the color is fully opaque.</summary>
    public bool IsOpaque => Alpha >= 1;

    /// <summary>Parses <c>#RGB</c>, <c>#RGBA</c>, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>.</summary>
    /// <param name="hex">The hex color.</param>
    /// <returns>The color.</returns>
    /// <exception cref="FormatException">The text is not a hex color.</exception>
    public static TokenColor ParseHex(string hex) =>
        TryParseHex(hex, out var color) ? color : throw new FormatException($"'{hex}' is not a hex color (#RGB, #RGBA, #RRGGBB or #RRGGBBAA).");

    /// <summary>Parses a hex color without throwing.</summary>
    /// <param name="hex">The hex color.</param>
    /// <param name="color">The color, when the text is one.</param>
    /// <returns>Whether the text is a hex color.</returns>
    public static bool TryParseHex(string? hex, out TokenColor color)
    {
        color = default;
        if (hex is null || hex.Length is not (4 or 5 or 7 or 9) || hex[0] != '#')
        {
            return false;
        }

        var digits = hex.Length <= 5
            ? string.Concat(hex.AsSpan(1).ToArray().Select(c => new string(c, 2)))
            : hex[1..];
        if (!uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        color = digits.Length == 8
            ? new((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), Math.Round((value & 255) / 255.0, 4))
            : new((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }

    /// <summary>The color as lower-case <c>#rrggbb</c>, or <c>#rrggbbaa</c> when it is not opaque.</summary>
    /// <returns>The hex color.</returns>
    public string ToHex()
    {
        var rgb = string.Create(CultureInfo.InvariantCulture, $"#{R:x2}{G:x2}{B:x2}");
        return IsOpaque ? rgb : rgb + ((int)Math.Round(Alpha * 255)).ToString("x2", CultureInfo.InvariantCulture);
    }

    /// <summary>The same color fully opaque.</summary>
    /// <returns>The color with alpha 1.</returns>
    public TokenColor WithoutAlpha() => this with { Alpha = 1 };

    /// <inheritdoc />
    public override string ToString() => ToHex();
}
