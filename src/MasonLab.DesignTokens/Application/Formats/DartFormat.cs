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
            if (token.Description is not null)
            {
                body.Append(CultureInfo.InvariantCulture, $"  /// {token.Description}\n");
            }
            if (token.Deprecated is not null)
            {
                body.Append(CultureInfo.InvariantCulture, $"  @Deprecated('{Escape(token.Deprecated.Length > 0 ? token.Deprecated : "Deprecated token.")}')\n");
            }

            var (type, value) = Value(token, spec, remPixels);
            if (type is "Color" or "FontWeight")
            {
                imports.Add(type);
            }
            body.Append(CultureInfo.InvariantCulture, $"  static const {type} {name} = {value};\n");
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
        dart.Append(CultureInfo.InvariantCulture, $"abstract final class {className} {{\n").Append(body).Append("}\n");
        return dart.ToString();
    }

    private static (string Type, string Value) Value(DesignToken token, OutputSpec spec, double remPixels)
    {
        switch (token.Type)
        {
            case TokenTypes.Color:
                var c = token.GetColor();
                var alpha = (int)Math.Round(c.Alpha * 255);
                return ("Color", string.Create(CultureInfo.InvariantCulture, $"Color(0x{alpha:X2}{c.R:X2}{c.G:X2}{c.B:X2})"));
            case TokenTypes.Dimension:
                var d = token.GetDimension();
                return ("double", Double(d.Unit == "rem" ? d.Value * remPixels : d.Value));
            case TokenTypes.Duration:
                return ("Duration", string.Create(CultureInfo.InvariantCulture,
                    $"Duration(microseconds: {(long)Math.Round(token.GetDuration().Milliseconds * 1000)})"));
            case TokenTypes.Number:
                return ("double", Double(token.GetNumber()));
            case TokenTypes.FontWeight:
                var weight = (int)Math.Clamp(Math.Round(token.GetFontWeight() / 100) * 100, 100, 900);
                return ("FontWeight", string.Create(CultureInfo.InvariantCulture, $"FontWeight.w{weight}"));
            case TokenTypes.FontFamily:
                return ("List<String>", $"<String>[{string.Join(", ", token.GetFontFamily().Select(f => $"'{Escape(f)}'"))}]");
            case TokenTypes.CubicBezier:
                return ("List<double>", $"<double>[{string.Join(", ", token.GetCubicBezier().Select(Double))}]");
            case TokenTypes.StrokeStyle when token.Value.ValueKind == System.Text.Json.JsonValueKind.String:
                return ("String", $"'{Escape(token.Value.GetString()!)}'");
            default:
                throw spec.Unsupported(token);
        }
    }

    private static string Double(double value)
    {
        var text = CssValues.Number(value);
        return text.Contains('.', StringComparison.Ordinal) ? text : text + ".0";
    }

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal).Replace("$", "\\$", StringComparison.Ordinal);
}
