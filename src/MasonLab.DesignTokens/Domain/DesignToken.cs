using System.Globalization;
using System.Text.Json;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Domain;

/// <summary>A resolved token: aliases replaced by values, its type known, contrast rules applied.</summary>
public sealed class DesignToken
{
    private static readonly Dictionary<string, int> NamedWeights = new(StringComparer.Ordinal)
    {
        ["thin"] = 100,
        ["hairline"] = 100,
        ["extra-light"] = 200,
        ["ultra-light"] = 200,
        ["light"] = 300,
        ["normal"] = 400,
        ["regular"] = 400,
        ["book"] = 400,
        ["medium"] = 500,
        ["semi-bold"] = 600,
        ["demi-bold"] = 600,
        ["bold"] = 700,
        ["extra-bold"] = 800,
        ["ultra-bold"] = 800,
        ["black"] = 900,
        ["heavy"] = 900,
        ["extra-black"] = 950,
        ["ultra-black"] = 950,
    };

    internal DesignToken(
        string path, IReadOnlyList<string> nameSegments, string type, JsonElement value, TokenInfo info)
    {
        Path = path;
        NameSegments = nameSegments;
        Type = type;
        Value = value;
        Description = info.Description;
        Deprecated = info.Deprecated;
        AliasOf = info.AliasOf;
        IsDerived = info.IsDerived;
        IsRoot = info.IsRoot;
        Extensions = info.Extensions;
    }

    /// <summary>The dotted path an alias names, such as <c>color.primary</c> or <c>color.accent.$root</c>.</summary>
    public string Path { get; }

    /// <summary>
    /// The name parts outputs build names from: the path, without a trailing <c>$root</c>; a derived ramp step is
    /// its color's last part plus the step (<c>color</c>, <c>primary-500</c>).
    /// </summary>
    public IReadOnlyList<string> NameSegments { get; }

    /// <summary>The DTCG type (see <see cref="TokenTypes"/>).</summary>
    public string Type { get; }

    /// <summary>The resolved value in DTCG form, every alias inside it replaced.</summary>
    public JsonElement Value { get; }

    /// <summary>The <c>$description</c>, if any.</summary>
    public string? Description { get; }

    /// <summary>The <c>$deprecated</c> note: empty when it is just <see langword="true"/>, <see langword="null"/> when not deprecated.</summary>
    public string? Deprecated { get; }

    /// <summary>The token this one's value aliases (after a contrast rule moved it), or <see langword="null"/>.</summary>
    public string? AliasOf { get; }

    /// <summary>Whether this is a ramp step derived from a color, not a token written in the file.</summary>
    public bool IsDerived { get; }

    /// <summary>Whether this is a group's <c>$root</c> token.</summary>
    public bool IsRoot { get; }

    /// <summary>The token's <c>$extensions</c>, kept as written.</summary>
    public IReadOnlyDictionary<string, JsonElement> Extensions { get; }

    /// <summary>The value of a <c>color</c> token.</summary>
    /// <returns>The color.</returns>
    public TokenColor GetColor()
    {
        Expect(TokenTypes.Color);
        return ReadColor(Value, Path);
    }

    /// <summary>The value of a <c>dimension</c> token.</summary>
    /// <returns>The length.</returns>
    public TokenMeasure GetDimension()
    {
        Expect(TokenTypes.Dimension);
        return ReadMeasure(Value, Path, "px", "rem");
    }

    /// <summary>The value of a <c>duration</c> token.</summary>
    /// <returns>The time.</returns>
    public TokenMeasure GetDuration()
    {
        Expect(TokenTypes.Duration);
        return ReadMeasure(Value, Path, "ms", "s");
    }

    /// <summary>The value of a <c>number</c> token.</summary>
    /// <returns>The number.</returns>
    public double GetNumber()
    {
        Expect(TokenTypes.Number);
        return Value.ValueKind == JsonValueKind.Number ? Value.GetDouble() : throw Invalid("a number");
    }

    /// <summary>The value of a <c>fontWeight</c> token, named weights mapped to their numbers.</summary>
    /// <returns>The weight, 1-1000.</returns>
    public double GetFontWeight()
    {
        Expect(TokenTypes.FontWeight);
        return ReadFontWeight(Value, Path);
    }

    /// <summary>The value of a <c>fontFamily</c> token as a list, most preferred first.</summary>
    /// <returns>The font names.</returns>
    public IReadOnlyList<string> GetFontFamily()
    {
        Expect(TokenTypes.FontFamily);
        return ReadFontFamily(Value, Path);
    }

    /// <summary>The value of a <c>cubicBezier</c> token: P1x, P1y, P2x, P2y.</summary>
    /// <returns>The four numbers.</returns>
    public IReadOnlyList<double> GetCubicBezier()
    {
        Expect(TokenTypes.CubicBezier);
        return ReadCubicBezier(Value, Path);
    }

    /// <inheritdoc />
    public override string ToString() => $"{Path} ({Type})";

    internal static TokenColor ReadColor(JsonElement value, string path)
    {
        if (value.ValueKind == JsonValueKind.String)
        {
            return TokenColor.TryParseHex(value.GetString(), out var color)
                ? color
                : throw new DesignTokenException($"'{path}' is not a hex color: {value.GetString()}.");
        }
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new DesignTokenException($"'{path}' is not a color.");
        }

        var alpha = value.TryGetProperty("alpha", out var a) && a.ValueKind == JsonValueKind.Number ? a.GetDouble() : 1;
        if (alpha is < 0 or > 1)
        {
            throw new DesignTokenException($"'{path}': alpha must be between 0 and 1.");
        }
        var space = value.TryGetProperty("colorSpace", out var s) ? s.GetString() : null;
        if (space == "srgb" && value.TryGetProperty("components", out var components)
            && components.ValueKind == JsonValueKind.Array && components.GetArrayLength() == 3)
        {
            var channels = components.EnumerateArray()
                .Select(c => c.ValueKind == JsonValueKind.Number ? c.GetDouble() : 0)
                .Select(c => (byte)Math.Clamp(Math.Floor((c * 255) + 0.5), 0, 255)).ToArray();
            return new(channels[0], channels[1], channels[2], alpha);
        }
        if (value.TryGetProperty("hex", out var hex) && TokenColor.TryParseHex(hex.GetString(), out var fallback) && hex.GetString()!.Length == 7)
        {
            return fallback with { Alpha = alpha };
        }

        throw new DesignTokenException(
            $"'{path}': color space '{space}' needs a 6-digit \"hex\" fallback; only srgb components are converted.");
    }

    internal static TokenMeasure ReadMeasure(JsonElement value, string path, params string[] units)
    {
        double number;
        string unit;
        if (value.ValueKind == JsonValueKind.Object
            && value.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.Number
            && value.TryGetProperty("unit", out var u) && u.ValueKind == JsonValueKind.String)
        {
            (number, unit) = (v.GetDouble(), u.GetString()!);
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            // The pre-2025 string form ("4px", "0.2s"), still common in existing files.
            var text = value.GetString()!.Trim();
            unit = units.OrderByDescending(x => x.Length).FirstOrDefault(x => text.EndsWith(x, StringComparison.Ordinal)) ?? string.Empty;
            if (!double.TryParse(text[..^unit.Length], NumberStyles.Float, CultureInfo.InvariantCulture, out number) || unit.Length == 0)
            {
                throw new DesignTokenException($"'{path}': '{text}' is not a number in {string.Join(" or ", units)}.");
            }
        }
        else
        {
            throw new DesignTokenException($"'{path}' must be {{ \"value\": <number>, \"unit\": \"{string.Join("|", units)}\" }}.");
        }

        return units.Contains(unit, StringComparer.Ordinal)
            ? new(number, unit)
            : throw new DesignTokenException($"'{path}': unit '{unit}' is not one of {string.Join(", ", units)}.");
    }

    internal static double ReadFontWeight(JsonElement value, string path) => value.ValueKind switch
    {
        JsonValueKind.Number when value.GetDouble() is >= 1 and <= 1000 => value.GetDouble(),
        JsonValueKind.String when NamedWeights.TryGetValue(value.GetString()!, out var weight) => weight,
        _ => throw new DesignTokenException($"'{path}' is not a font weight (1-1000 or a DTCG name such as \"bold\")."),
    };

    internal static IReadOnlyList<string> ReadFontFamily(JsonElement value, string path) => value.ValueKind switch
    {
        JsonValueKind.String => [value.GetString()!],
        JsonValueKind.Array when value.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String) && value.GetArrayLength() > 0
            => [.. value.EnumerateArray().Select(e => e.GetString()!)],
        _ => throw new DesignTokenException($"'{path}' is not a font family (a name or a list of names)."),
    };

    internal static IReadOnlyList<double> ReadCubicBezier(JsonElement value, string path)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != 4 || value.EnumerateArray().Any(e => e.ValueKind != JsonValueKind.Number))
        {
            throw new DesignTokenException($"'{path}' is not a cubic bezier (four numbers).");
        }

        double[] points = [.. value.EnumerateArray().Select(e => e.GetDouble())];
        return points[0] is >= 0 and <= 1 && points[2] is >= 0 and <= 1
            ? points
            : throw new DesignTokenException($"'{path}': the x values of a cubic bezier must be between 0 and 1.");
    }

    private void Expect(string type)
    {
        if (Type != type)
        {
            throw new InvalidOperationException($"'{Path}' is a {Type} token, not a {type} token.");
        }
    }

    private DesignTokenException Invalid(string expected) => new($"'{Path}' is not {expected}.");
}
