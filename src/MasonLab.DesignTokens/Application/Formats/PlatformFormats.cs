using System.Globalization;
using System.Text.Json;
using System.Text;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>Android color resources, an iOS asset-catalog color set, and resolved DTCG JSON.</summary>
internal static class PlatformFormats
{
    public static string Android(TokenSet tokens, OutputSpec spec)
    {
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<!--\n");
        foreach (var line in spec.Header)
        {
            xml.Append(("  " + line.Replace("--", "- -", StringComparison.Ordinal)).TrimEnd()).Append('\n');
        }
        xml.Append("-->\n<resources>\n");
        var used = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var token in spec.Select(tokens).Where(t => t.Type == TokenTypes.Color))
        {
            var name = Names.Snake(spec.Filter.Name(token));
            if (!used.TryAdd(name, token.Path))
            {
                throw new DesignTokenException($"'{token.Path}' and '{used[name]}' would both be @color/{name}. Rename one.");
            }

            var c = token.GetColor();
            var argb = c.IsOpaque
                ? string.Create(CultureInfo.InvariantCulture, $"#{c.R:X2}{c.G:X2}{c.B:X2}")
                : string.Create(CultureInfo.InvariantCulture, $"#{(int)Math.Round(c.Alpha * 255):X2}{c.R:X2}{c.G:X2}{c.B:X2}");
            xml.Append(CultureInfo.InvariantCulture, $"    <color name=\"{name}\">{argb}</color>\n");
        }
        xml.Append("</resources>\n");
        return xml.ToString();
    }

    // An asset catalog's Contents.json cannot carry a comment, so the header is left out.
    public static string IosColorSet(TokenSet tokens, OutputSpec spec)
    {
        var path = spec.Required("token");
        var token = tokens.TryGet(path, out var found) && found.Type == TokenTypes.Color
            ? found
            : throw new DesignTokenException($"Output '{spec.Path}': '{path}' is not a color token.");
        var c = token.GetColor();
        static string Component(byte value) => string.Create(CultureInfo.InvariantCulture, $"0x{value:X2}");
        return
            "{\n" +
            "  \"colors\" : [\n" +
            "    {\n" +
            "      \"color\" : {\n" +
            "        \"color-space\" : \"srgb\",\n" +
            "        \"components\" : {\n" +
            $"          \"alpha\" : \"{c.Alpha.ToString("0.000", CultureInfo.InvariantCulture)}\",\n" +
            $"          \"blue\" : \"{Component(c.B)}\",\n" +
            $"          \"green\" : \"{Component(c.G)}\",\n" +
            $"          \"red\" : \"{Component(c.R)}\"\n" +
            "        }\n" +
            "      },\n" +
            "      \"idiom\" : \"universal\"\n" +
            "    }\n" +
            "  ],\n" +
            "  \"info\" : {\n" +
            "    \"author\" : \"xcode\",\n" +
            "    \"version\" : 1\n" +
            "  }\n" +
            "}\n";
    }

    /// <summary>The tokens as DTCG again, aliases resolved and ramps written out, for tools that read plain values.</summary>
    public static string Json(TokenSet tokens, OutputSpec spec)
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            json.WriteStartObject();
            json.WriteString("$description", string.Join(' ', spec.Header));
            Write(json, TokenTree.Of(spec.Select(tokens), spec.Filter.Name));
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
    }

    private static void Write(Utf8JsonWriter json, TokenTree tree)
    {
        var groups = tree.Groups.Select(g => g.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var (name, token) in tree.Tokens.Where(t => !groups.Contains(t.Name)))
        {
            json.WritePropertyName(name);
            Token(json, token);
        }
        foreach (var (name, child) in tree.Groups)
        {
            json.WriteStartObject(name);
            if (tree.Tokens.FirstOrDefault(t => t.Name == name).Token is { } root)
            {
                json.WritePropertyName("$root");
                Token(json, root);
            }
            Write(json, child);
            json.WriteEndObject();
        }
    }

    private static void Token(Utf8JsonWriter json, DesignToken token)
    {
        json.WriteStartObject();
        json.WriteString("$type", token.Type);
        json.WritePropertyName("$value");
        token.Value.WriteTo(json);
        if (token.Description is not null)
        {
            json.WriteString("$description", token.Description);
        }
        if (token.Deprecated is not null)
        {
            if (token.Deprecated.Length > 0)
            {
                json.WriteString("$deprecated", token.Deprecated);
            }
            else
            {
                json.WriteBoolean("$deprecated", true);
            }
        }
        json.WriteEndObject();
    }
}
