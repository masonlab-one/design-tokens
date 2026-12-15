namespace MasonLab.DesignTokens.Domain;

/// <summary>WCAG 2.x relative luminance and contrast ratio.</summary>
public static class ColorContrast
{
    /// <summary>WCAG AA for normal text.</summary>
    public const double TextAA = 4.5;

    /// <summary>WCAG AA for large text and for graphics (WCAG 1.4.11).</summary>
    public const double GraphicsAA = 3;

    /// <summary>WCAG AAA for normal text.</summary>
    public const double TextAAA = 7;

    /// <summary>The contrast ratio of two opaque colors, from 1 to 21.</summary>
    /// <param name="first">One color.</param>
    /// <param name="second">The other color.</param>
    /// <returns>The ratio.</returns>
    public static double Ratio(TokenColor first, TokenColor second)
    {
        var a = RelativeLuminance(first);
        var b = RelativeLuminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>The WCAG relative luminance of a color's RGB channels (alpha is ignored).</summary>
    /// <param name="color">The color.</param>
    /// <returns>The luminance, 0 for black to 1 for white.</returns>
    public static double RelativeLuminance(TokenColor color) =>
        (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));

    private static double Linear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
