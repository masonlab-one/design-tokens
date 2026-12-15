using System.Globalization;
using System.Text;
using MasonLab.DesignTokens.Domain;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>A nested <c>as const</c> object: numbers as numbers, font families as arrays, the rest as CSS text.</summary>
internal static class TypeScriptFormat
{
    public static string Render(TokenSet tokens, OutputSpec spec)
    {
        var name = spec.Text("name") ?? "tokens";
        var ts = new StringBuilder();
        foreach (var line in spec.Header)
        {
            ts.Append($"// {line}".TrimEnd()).Append('\n');
        }
        ts.Append(CultureInfo.InvariantCulture, $"\nexport const {name} = {{\n");
        Members(ts, TokenTree.Of(spec.Select(tokens), spec.Filter.Name), spec, 1);
        ts.Append("} as const;\n\n");
        ts.Append(CultureInfo.InvariantCulture, $"export type {char.ToUpperInvariant(name[0])}{name[1..]} = typeof {name};\n");
        return ts.ToString();
    }

    private static void Members(StringBuilder ts, TokenTree tree, OutputSpec spec, int depth)
    {
        var indent = new string(' ', depth * 2);
        var groups = tree.Groups.Select(g => g.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var (name, token) in tree.Tokens.Where(t => !groups.Contains(t.Name)))
        {
            Member(ts, indent, Key(name), token, spec);
        }
        foreach (var (name, child) in tree.Groups)
        {
            ts.Append(CultureInfo.InvariantCulture, $"{indent}{Key(name)}: {{\n");
            if (tree.Tokens.FirstOrDefault(t => t.Name == name).Token is { } root)
            {
                Member(ts, indent + "  ", "DEFAULT", root, spec);
            }
            Members(ts, child, spec, depth + 1);
            ts.Append(CultureInfo.InvariantCulture, $"{indent}}},\n");
        }
    }

    private static void Member(StringBuilder ts, string indent, string key, DesignToken token, OutputSpec spec)
    {
        if (token.Description is not null || token.Deprecated is not null)
        {
            var doc = token.Description ?? string.Empty;
            if (token.Deprecated is not null)
            {
                doc = $"{doc} @deprecated {token.Deprecated}".Trim();
            }
            ts.Append(CultureInfo.InvariantCulture, $"{indent}/** {doc.Replace("*/", "* /", StringComparison.Ordinal)} */\n");
        }

        var value = token.Type switch
        {
            TokenTypes.Number => CssValues.Number(token.GetNumber()),
            TokenTypes.FontWeight => CssValues.Number(token.GetFontWeight()),
            TokenTypes.FontFamily => $"[{string.Join(", ", token.GetFontFamily().Select(Quote))}]",
            _ => Quote(CssValues.Of(token, spec)),
        };
        ts.Append(CultureInfo.InvariantCulture, $"{indent}{key}: {value},\n");
    }

    private static string Key(string name)
    {
        var identifier = name.Length > 0 && (char.IsAsciiLetter(name[0]) || name[0] == '_')
            && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
        return identifier ? name : Quote(name);
    }

    private static string Quote(string text) =>
        "'" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal) + "'";
}
