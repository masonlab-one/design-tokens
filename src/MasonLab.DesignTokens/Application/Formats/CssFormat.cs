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

    private static readonly string[] BlockKeys = ["selector", "media", "prefix", "include", "exclude", "strip"];

    private static string Blocks(TokenSet tokens, OutputSpec spec, string defaultSelector)
    {
        var blocks = new List<CssBlock>();
        if (spec.Options.TryGetProperty("blocks", out var list))
        {
            foreach (var block in list.EnumerateArray())
            {
                var media = BlockText(block, "media", spec);
                var selector = BlockText(block, "selector", spec) ?? media switch
                {
                    null => throw new DesignTokenException($"Output '{spec.Path}': every block needs a \"selector\" (or a \"media\" query)."),
                    _ => defaultSelector,
                };
                var where = media is null ? $"Output '{spec.Path}' block '{selector}'" : $"Output '{spec.Path}' block '@media {media}'";
                if (block.EnumerateObject().Select(p => p.Name).FirstOrDefault(name => !BlockKeys.Contains(name)) is { } unknown)
                {
                    throw new DesignTokenException($"{where}: unknown option \"{unknown}\" (options: {string.Join(", ", BlockKeys)}).");
                }

                blocks.Add(new(selector, media, BlockText(block, "prefix", spec) ?? spec.Text("prefix"), BuildConfig.Filter(block, where)));
            }
        }
        else
        {
            blocks.Add(new(spec.Text("selector") ?? defaultSelector, null, spec.Text("prefix"), spec.Filter));
        }

        // A token can be referred to with var() where it is set under the same selector and media query (in any block),
        // or in a plain :root block.
        var names = new Dictionary<string, List<(CssBlock Block, string Name)>>(StringComparer.Ordinal);
        foreach (var block in blocks)
        {
            foreach (var token in tokens.Where(block.Filter.Includes))
            {
                if (!names.TryGetValue(token.Path, out var places))
                {
                    names[token.Path] = places = [];
                }
                places.Add((block, Variable(block.Prefix, block.Filter.Name(token))));
            }
        }

        var useVariables = spec.Flag("useVariables");
        var css = new StringBuilder();
        Comment(css, spec, null);
        foreach (var block in blocks)
        {
            var indent = block.Media is null ? string.Empty : "  ";
            css.Append('\n');
            if (block.Media is not null)
            {
                css.Append(CultureInfo.InvariantCulture, $"@media {block.Media} {{\n");
            }
            css.Append(CultureInfo.InvariantCulture, $"{indent}{block.Selector} {{\n");
            foreach (var token in tokens.Where(block.Filter.Includes))
            {
                var value = useVariables && token.AliasOf is { } target && Reachable(names, target, block) is { } name
                    ? $"var({name})"
                    : CssValues.Of(token, spec);
                css.Append(CultureInfo.InvariantCulture, $"{indent}  {Variable(block.Prefix, block.Filter.Name(token))}: {value};\n");
            }
            css.Append(indent).Append("}\n");
            if (block.Media is not null)
            {
                css.Append("}\n");
            }
        }
        return css.ToString();
    }

    private static string? Reachable(Dictionary<string, List<(CssBlock Block, string Name)>> names, string target, CssBlock from)
    {
        if (!names.TryGetValue(target, out var places))
        {
            return null;
        }

        var match = places.FirstOrDefault(p => p.Block.Selector == from.Selector && p.Block.Media == from.Media);
        if (match.Name is null)
        {
            match = places.FirstOrDefault(p => p.Block.Selector == ":root" && p.Block.Media is null);
        }
        return match.Name;
    }

    private static string? BlockText(JsonElement block, string name, OutputSpec spec)
    {
        if (!block.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : throw new DesignTokenException($"Output '{spec.Path}': a block's \"{name}\" must be a string.");
    }

    private static string Variable(string? prefix, IReadOnlyList<string> name) =>
        "--" + Names.Kebab(prefix is { Length: > 0 } ? name.Prepend(prefix) : name);

    private sealed record CssBlock(string Selector, string? Media, string? Prefix, TokenFilter Filter);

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
