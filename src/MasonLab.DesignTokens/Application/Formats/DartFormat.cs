using System.Globalization;
using System.Text;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>
/// A Flutter class of constants: <c>Color</c>, logical pixels as <c>double</c> (rem times <c>remPixels</c>),
/// <c>Duration</c>, <c>FontWeight</c> and font family lists.
/// </summary>
internal static class DartFormat
{
    public static string Render(TokenSet tokens, OutputSpec spec)
    {
        var className = spec.Text("className") ?? "DesignTokens";
        var remPixels = spec.Number("remPixels", 16);
        var body = new StringBuilder();
        var used = new Dictionary<string, string>(StringComparer.Ordinal);
        var imports = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var token in spec.Select(tokens))
        {
            var name = Names.Camel(spec.Filter.Name(token));
            if (!used.TryAdd(name, token.Path))
            {
                throw new DesignTokenException($"'{token.Path}' and '{used[name]}' would both be {className}.{name} in Dart. Rename one.");
            }
            if (body.Length > 0)
            {
                body.Append('\n');
            }
            if (token.Description is not null)
            {
                foreach (var line in token.Description.Split('\n'))
                {
                    body.Append($"  /// {line.TrimEnd()}".TrimEnd()).Append('\n');
                }
            }
            if (token.Deprecated is not null)
            {
                var message = $"'{Escape(token.Deprecated.Length > 0 ? token.Deprecated : "Deprecated token.")}'";
                body.Append(Fits($"  @Deprecated({message})") ?? $"  @Deprecated(\n    {message},\n  )").Append('\n');
            }

            var (type, value) = Value(token, spec, remPixels);
            if (type is "Color" or "FontWeight")
            {
                imports.Add(type);
            }
            body.Append(Member(type, name, value)).Append('\n');
        }

        var dart = new StringBuilder();
        foreach (var line in spec.Header)
        {
            dart.Append($"// {line}".TrimEnd()).Append('\n');
        }
        dart.Append('\n');
        if (imports.Count > 0)
        {
            dart.Append(CultureInfo.InvariantCulture, $"import 'dart:ui' show {string.Join(", ", imports)};\n\n");
        }
        dart.Append("/// Design tokens.\n");
        dart.Append(CultureInfo.InvariantCulture, $"abstract final class {className} {{").Append(body.Length > 0 ? "\n" : string.Empty).Append(body).Append("}\n");
        return dart.ToString();
    }

    private static (string Type, DartValue Value) Value(DesignToken token, OutputSpec spec, double remPixels)
    {
        switch (token.Type)
        {
            case TokenTypes.Color:
                var c = token.GetColor();
                var alpha = (int)Math.Round(c.Alpha * 255);
                return ("Color", new("Color(", ")", [string.Create(CultureInfo.InvariantCulture, $"0x{alpha:X2}{c.R:X2}{c.G:X2}{c.B:X2}")]));
            case TokenTypes.Dimension:
                var d = token.GetDimension();
                return ("double", DartValue.Plain(Double(d.Unit == "rem" ? d.Value * remPixels : d.Value)));
            case TokenTypes.Duration:
                return ("Duration", new("Duration(", ")", [string.Create(CultureInfo.InvariantCulture,
                    $"microseconds: {(long)Math.Round(token.GetDuration().Milliseconds * 1000)}")]));
            case TokenTypes.Number:
                return ("double", DartValue.Plain(Double(token.GetNumber())));
            case TokenTypes.FontWeight:
                var weight = (int)Math.Clamp(Math.Round(token.GetFontWeight() / 100) * 100, 100, 900);
                return ("FontWeight", DartValue.Plain(string.Create(CultureInfo.InvariantCulture, $"FontWeight.w{weight}")));
            case TokenTypes.FontFamily:
                return ("List<String>", new("<String>[", "]", [.. token.GetFontFamily().Select(f => $"'{Escape(f)}'")]));
            case TokenTypes.CubicBezier:
                return ("List<double>", new("<double>[", "]", [.. token.GetCubicBezier().Select(Double)]));
            case TokenTypes.StrokeStyle when token.Value.ValueKind == System.Text.Json.JsonValueKind.String:
                return ("String", DartValue.Plain($"'{Escape(token.Value.GetString()!)}'"));
            default:
                throw spec.Unsupported(token);
        }
    }

    // Lines are laid out the way `dart format` lays them out, so formatting the output changes nothing.
    private const int Width = 80;

    // Past the width the formatter breaks after "=", or after the type when the "=" line would still be too long.
    private static string Member(string type, string name, DartValue value) =>
        Assignment($"  static const {type} {name}", value, last: false)
        ?? $"  static const {type}\n{Assignment($"  {name}", value, last: true)}";

    private static string? Assignment(string left, DartValue value, bool last)
    {
        var head = $"{left} =";
        if (Fits($"{head} {value.Inline};") is { } line)
        {
            return line;
        }
        if (value.Arguments is { Count: > 0 } && Fits($"{head} {value.Open}") is { } open)
        {
            return Split(open, value, "  ");
        }
        if (!last && Fits(head) is null)
        {
            return null;
        }
        return Fits($"      {value.Inline};") is not null || value.Arguments is not { Count: > 0 }
            ? $"{head}\n      {value.Inline};"
            : Split($"{head}\n      {value.Open}", value, "      ");
    }

    private static string Split(string open, DartValue value, string indent) =>
        $"{open}\n{string.Concat(value.Arguments!.Select(a => $"{indent}  {a},\n"))}{indent}{value.Close};";

    private static string? Fits(string line) => line.Length <= Width ? line : null;

    // A call or list literal splits one argument per line; a plain value never splits.
    private sealed record DartValue(string Open, string Close, IReadOnlyList<string>? Arguments)
    {
        public string Inline => Open + string.Join(", ", Arguments ?? []) + Close;

        public static DartValue Plain(string text) => new(text, string.Empty, null);
    }

    private static string Double(double value)
    {
        var text = CssValues.Number(value);
        return text.Contains('.', StringComparison.Ordinal) ? text : text + ".0";
    }

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal).Replace("$", "\\$", StringComparison.Ordinal);
}
