using System.Globalization;
using System.Text.Json;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>Token values as CSS text; C#, TypeScript and SCSS reuse them.</summary>
internal static class CssValues
{
    public static string Of(DesignToken token, OutputSpec spec) => token.Type switch
    {
        TokenTypes.Color => token.GetColor().ToHex(),
        TokenTypes.Dimension => token.GetDimension().ToString(),
        TokenTypes.Duration => token.GetDuration().ToString(),
        TokenTypes.Number => Number(token.GetNumber()),
        TokenTypes.FontWeight => Number(token.GetFontWeight()),
        TokenTypes.FontFamily => FontList(token.GetFontFamily()),
        TokenTypes.CubicBezier => Bezier(token.GetCubicBezier()),
        TokenTypes.StrokeStyle => Stroke(token.Value) ?? throw spec.Unsupported(token),
        TokenTypes.Shadow => Shadow(token.Value, token.Path),
        TokenTypes.Border => Border(token.Value, token.Path),
        TokenTypes.Transition => Transition(token.Value, token.Path),
        TokenTypes.Gradient => Gradient(token.Value, token.Path),
        TokenTypes.Typography => Typography(token.Value, token.Path),
        _ => throw spec.Unsupported(token),
    };

    public static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    public static string FontList(IEnumerable<string> names) =>
        string.Join(", ", names.Select(name => name.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? name : $"'{name.Replace("'", "\\'", StringComparison.Ordinal)}'"));

    private static string Bezier(IReadOnlyList<double> points) => $"cubic-bezier({string.Join(", ", points.Select(Number))})";

    private static string? Stroke(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string Shadow(JsonElement value, string path) => value.ValueKind == JsonValueKind.Array
        ? string.Join(", ", value.EnumerateArray().Select(layer => OneShadow(layer, path)))
        : OneShadow(value, path);

    private static string OneShadow(JsonElement layer, string path)
    {
        var inset = layer.TryGetProperty("inset", out var i) && i.ValueKind == JsonValueKind.True ? "inset " : string.Empty;
        return $"{inset}{Dim(layer, "offsetX", path)} {Dim(layer, "offsetY", path)} {Dim(layer, "blur", path)} {Dim(layer, "spread", path)} {Color(layer, "color", path)}";
    }

    private static string Border(JsonElement value, string path) =>
        $"{Dim(value, "width", path)} {Stroke(Part(value, "style", path)) ?? "solid"} {Color(value, "color", path)}";

    private static string Transition(JsonElement value, string path) =>
        $"{DesignToken.ReadMeasure(Part(value, "duration", path), path, "ms", "s")} {Bezier(DesignToken.ReadCubicBezier(Part(value, "timingFunction", path), path))} {DesignToken.ReadMeasure(Part(value, "delay", path), path, "ms", "s")}";

    // The stops only: CSS gradients also need a direction, which DTCG leaves to the consumer.
    private static string Gradient(JsonElement value, string path) => value.ValueKind == JsonValueKind.Array
        ? string.Join(", ", value.EnumerateArray().Select(stop =>
            $"{Color(stop, "color", path)} {Number(Part(stop, "position", path).GetDouble() * 100)}%"))
        : throw new DesignTokenException($"'{path}': a gradient is a list of stops.");

    // The CSS font shorthand; letterSpacing has no place in it.
    private static string Typography(JsonElement value, string path)
    {
        var weight = Number(DesignToken.ReadFontWeight(Part(value, "fontWeight", path), path));
        var size = DesignToken.ReadMeasure(Part(value, "fontSize", path), path, "px", "rem");
        var line = Part(value, "lineHeight", path);
        var family = FontList(DesignToken.ReadFontFamily(Part(value, "fontFamily", path), path));
        return $"{weight} {size}/{(line.ValueKind == JsonValueKind.Number ? Number(line.GetDouble()) : line.ToString())} {family}";
    }

    private static string Dim(JsonElement parent, string name, string path) =>
        DesignToken.ReadMeasure(Part(parent, name, path), $"{path}.{name}", "px", "rem").ToString();

    private static string Color(JsonElement parent, string name, string path) =>
        DesignToken.ReadColor(Part(parent, name, path), $"{path}.{name}").ToHex();

    private static JsonElement Part(JsonElement parent, string name, string path) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var part)
            ? part
            : throw new DesignTokenException($"'{path}' has no '{name}'.");
}
