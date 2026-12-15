namespace MasonLab.DesignTokens.Domain;

/// <summary>
/// Derives a 50-950 ramp from one color: steps 50-400 tint it toward white and 600-950 shade it toward black; 500 is the
/// color itself. The weights and rounding match the <c>palette()</c> function of PrimeUIX (PrimeNG, PrimeVue, PrimeReact),
/// so server-rendered pages get the same shades as a PrimeUIX theme computes in the browser.
/// </summary>
public static class ColorRamp
{
    /// <summary>The ramp steps, lightest first.</summary>
    public static IReadOnlyList<int> Steps { get; } = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950];

    private static readonly TokenColor White = new(255, 255, 255);
    private static readonly TokenColor Black = new(0, 0, 0);

    /// <summary>The ramp of an opaque color.</summary>
    /// <param name="color">The base color, used as step 500.</param>
    /// <returns>Eleven shades, lightest first.</returns>
    /// <exception cref="ArgumentException">The color is translucent.</exception>
    public static IReadOnlyList<RampShade> Generate(TokenColor color)
    {
        if (!color.IsOpaque)
        {
            throw new ArgumentException($"A ramp is derived from an opaque color, not {color.ToHex()}.", nameof(color));
        }

        var shades = new RampShade[Steps.Count];
        for (var i = 0; i < Steps.Count; i++)
        {
            shades[i] = new(Steps[i], i <= 5 ? Mix(White, color, (5 - i) * 19) : Mix(Black, color, (i - 5) * 15));
        }

        return shades;
    }

    /// <summary>
    /// The first shade, walking from <paramref name="startStep"/> away from <paramref name="against"/> (darker when
    /// <paramref name="against"/> is the lighter color), that reaches <paramref name="minContrast"/> with it.
    /// </summary>
    /// <param name="ramp">A ramp from <see cref="Generate"/>.</param>
    /// <param name="startStep">The preferred step.</param>
    /// <param name="against">The color it must contrast with, such as the text on it or the surface under it.</param>
    /// <param name="minContrast">The ratio to reach, such as <see cref="ColorContrast.TextAA"/>.</param>
    /// <returns>The shade, or <see langword="null"/> when no step that way is enough.</returns>
    public static RampShade? FindContrasting(IReadOnlyList<RampShade> ramp, int startStep, TokenColor against, double minContrast)
    {
        ArgumentNullException.ThrowIfNull(ramp);
        var start = -1;
        for (var i = 0; i < ramp.Count; i++)
        {
            start = ramp[i].Step == startStep ? i : start;
        }
        if (start < 0)
        {
            throw new ArgumentException($"The ramp has no step {startStep}.", nameof(startStep));
        }

        var darker = ColorContrast.RelativeLuminance(against) >= ColorContrast.RelativeLuminance(ramp[start].Color);
        for (var i = start; i >= 0 && i < ramp.Count; i += darker ? 1 : -1)
        {
            if (ColorContrast.Ratio(ramp[i].Color, against) >= minContrast)
            {
                return ramp[i];
            }
        }

        return null;
    }

    // Sass-style mix(first, second, weight%) as PrimeUIX writes it, rounding half up like Math.round in JavaScript.
    private static TokenColor Mix(TokenColor first, TokenColor second, int weight)
    {
        var w1 = weight / 100.0;
        var w2 = 1 - w1;
        return new(Round((first.R * w1) + (second.R * w2)), Round((first.G * w1) + (second.G * w2)), Round((first.B * w1) + (second.B * w2)));
    }

    private static byte Round(double value) => (byte)Math.Floor(value + 0.5);
}
