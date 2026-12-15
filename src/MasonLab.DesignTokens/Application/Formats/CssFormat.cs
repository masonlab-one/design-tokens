using System.Globalization;
using System.Text.Json;
using System.Text;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>
/// CSS custom properties in one or more blocks (<c>:root</c>, <c>.dark</c>, Tailwind v4's <c>@theme</c>), or SCSS
/// variables.
/// </summary>
internal static class CssFormat
{
    public static string Css(TokenSet tokens, OutputSpec spec) => Blocks(tokens, spec, ":root");

    public static string Tailwind(TokenSet tokens, OutputSpec spec) => Blocks(tokens, spec, "@theme");

    public static string Scss(TokenSet tokens, OutputSpec spec)
    {
        var scss = new StringBuilder();
        Comment(scss, spec, "//");
        scss.Append('\n');
        foreach (var token in spec.Select(tokens))
        {
            scss.Append(CultureInfo.InvariantCulture, $"${Names.Kebab(Prefixed(spec, spec.Filter.Name(token)))}: {CssValues.Of(token, spec)};\n");
        }
        return scss.ToString();
    }

    private static string Blocks(TokenSet tokens, OutputSpec spec, string defaultSelector)
    {
        var blocks = new List<(string Selector, TokenFilter Filter)>();
        if (spec.Options.TryGetProperty("blocks", out var list))
        {
            foreach (var block in list.EnumerateArray())
            {
                var selector = block.TryGetProperty("selector", out var s) && s.ValueKind == JsonValueKind.String
                    ? s.GetString()!
                    : throw new DesignTokenException($"Output '{spec.Path}': every block needs a \"selector\".");
                blocks.Add((selector, BuildConfig.Filter(block, $"Output '{spec.Path}' block '{selector}'")));
            }
        }
        else
        {
            blocks.Add((spec.Text("selector") ?? defaultSelector, spec.Filter));
        }

        // A token emitted in its own block or in :root can be referred to with var().
        var names = new Dictionary<string, (string Selector, string Name)>(StringComparer.Ordinal);
        foreach (var (selector, filter) in blocks)
        {
            foreach (var token in tokens.Where(filter.Includes))
            {
                names.TryAdd(token.Path, (selector, Variable(spec, filter.Name(token))));
            }
        }

        var useVariables = spec.Flag("useVariables");
        var css = new StringBuilder();
        Comment(css, spec, null);
        foreach (var (selector, filter) in blocks)
        {
            css.Append(CultureInfo.InvariantCulture, $"\n{selector} {{\n");
            foreach (var token in tokens.Where(filter.Includes))
            {
                var value = useVariables && token.AliasOf is { } target && names.TryGetValue(target, out var to)
                    && (to.Selector == selector || to.Selector == ":root")
                    ? $"var({to.Name})"
                    : CssValues.Of(token, spec);
                css.Append(CultureInfo.InvariantCulture, $"  {Variable(spec, filter.Name(token))}: {value};\n");
            }
            css.Append("}\n");
        }
        return css.ToString();
    }

    private static string Variable(OutputSpec spec, IReadOnlyList<string> name) => "--" + Names.Kebab(Prefixed(spec, name));

    private static IEnumerable<string> Prefixed(OutputSpec spec, IReadOnlyList<string> name) =>
        spec.Text("prefix") is { Length: > 0 } prefix ? name.Prepend(prefix) : name;

    internal static void Comment(StringBuilder text, OutputSpec spec, string? line)
    {
        if (line is null)
        {
            text.Append("/*\n");
            foreach (var header in spec.Header)
            {
                text.Append($" * {header}".TrimEnd()).Append('\n');
            }
            text.Append(" */\n");
            return;
        }
        foreach (var header in spec.Header)
        {
            text.Append($"{line} {header}".TrimEnd()).Append('\n');
        }
    }
}
