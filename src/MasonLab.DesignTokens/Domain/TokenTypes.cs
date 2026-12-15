namespace MasonLab.DesignTokens.Domain;

/// <summary>The DTCG 2025.10 token types.</summary>
public static class TokenTypes
{
    /// <summary>A color.</summary>
    public const string Color = "color";

    /// <summary>A length in px or rem.</summary>
    public const string Dimension = "dimension";

    /// <summary>A font name or a list of them.</summary>
    public const string FontFamily = "fontFamily";

    /// <summary>A font weight, 1-1000 or a named weight.</summary>
    public const string FontWeight = "fontWeight";

    /// <summary>A time in ms or s.</summary>
    public const string Duration = "duration";

    /// <summary>An easing curve as four numbers.</summary>
    public const string CubicBezier = "cubicBezier";

    /// <summary>A plain number.</summary>
    public const string Number = "number";

    /// <summary>A line style.</summary>
    public const string StrokeStyle = "strokeStyle";

    /// <summary>A border (composite).</summary>
    public const string Border = "border";

    /// <summary>An animated transition (composite).</summary>
    public const string Transition = "transition";

    /// <summary>One or more shadows (composite).</summary>
    public const string Shadow = "shadow";

    /// <summary>A gradient (composite).</summary>
    public const string Gradient = "gradient";

    /// <summary>A typographic style (composite).</summary>
    public const string Typography = "typography";

    /// <summary>Every type the reader accepts.</summary>
    public static IReadOnlySet<string> All { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        Color, Dimension, FontFamily, FontWeight, Duration, CubicBezier, Number, StrokeStyle,
        Border, Transition, Shadow, Gradient, Typography,
    };

    /// <summary>Whether a type's value is an object or list of other values.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is composite.</returns>
    public static bool IsComposite(string type) =>
        type is Border or Transition or Shadow or Gradient or Typography;
}
