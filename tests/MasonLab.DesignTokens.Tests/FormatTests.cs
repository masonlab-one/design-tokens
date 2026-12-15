namespace MasonLab.DesignTokens.Tests;

public class FormatTests
{
    private const string Tokens = """
        {
          "color": {
            "$type": "color",
            "brand": { "$value": "#2563eb", "$description": "Brand." },
            "link": { "$value": "{color.brand}" },
            "overlay": { "$value": "#00000080" },
            "accent": { "$root": { "$value": "#ff0000" }, "soft": { "$value": "#ffcccc" } }
          },
          "radius": { "$type": "dimension", "md": { "$value": { "value": 6, "unit": "px" } }, "lg": { "$value": { "value": 1, "unit": "rem" } } },
          "font": { "body": { "$type": "fontFamily", "$value": ["Noto Nastaliq Urdu", "serif"] }, "bold": { "$type": "fontWeight", "$value": 700 } },
          "motion": { "fast": { "$type": "duration", "$value": { "value": 150, "unit": "ms" } }, "ease": { "$type": "cubicBezier", "$value": [0.4, 0, 0.2, 1] } },
          "opacity": { "half": { "$type": "number", "$value": 0.5, "$deprecated": "Use opacity.muted." } },
          "shadow": { "card": { "$type": "shadow", "$value": [
            { "color": "#0000001a", "offsetX": { "value": 0, "unit": "px" }, "offsetY": { "value": 1, "unit": "px" }, "blur": { "value": 3, "unit": "px" }, "spread": { "value": 0, "unit": "px" } },
            { "color": "#0000000d", "offsetX": { "value": 0, "unit": "px" }, "offsetY": { "value": 1, "unit": "px" }, "blur": { "value": 2, "unit": "px" }, "spread": { "value": -1, "unit": "px" }, "inset": true }
          ] } }
        }
        """;

    private static string Render(string output, string tokens = Tokens)
    {
        using var folder = new TempFolder();
        folder.Write("tokens.json", tokens);
        var config = folder.Write("design-tokens.json", $$"""{ "header": "Generated.", "outputs": [ {{output}} ] }""");
        return TokenBuild.Load(config).Files.Single().Content;
    }

    [Fact]
    public void Css_writes_custom_properties_with_css_values()
    {
        var css = Render("""{ "format": "css", "path": "t.css", "exclude": "shadow" }""");

        Assert.StartsWith("/*\n * Generated.\n */\n\n:root {\n", css, StringComparison.Ordinal);
        Assert.Contains("  --color-brand: #2563eb;\n  --color-link: #2563eb;\n  --color-overlay: #00000080;\n", css, StringComparison.Ordinal);
        Assert.Contains("  --color-accent: #ff0000;\n  --color-accent-soft: #ffcccc;\n", css, StringComparison.Ordinal);
        Assert.Contains("  --radius-lg: 1rem;\n", css, StringComparison.Ordinal);
        Assert.Contains("  --font-body: 'Noto Nastaliq Urdu', serif;\n  --font-bold: 700;\n", css, StringComparison.Ordinal);
        Assert.Contains("  --motion-fast: 150ms;\n  --motion-ease: cubic-bezier(0.4, 0, 0.2, 1);\n", css, StringComparison.Ordinal);
        Assert.EndsWith("  --opacity-half: 0.5;\n}\n", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Css_writes_shadows_and_can_refer_to_aliases()
    {
        var css = Render("""{ "format": "css", "path": "t.css", "useVariables": true, "prefix": "app", "include": ["color.link", "color.brand", "shadow"] }""");

        Assert.Contains("  --app-color-link: var(--app-color-brand);\n", css, StringComparison.Ordinal);
        Assert.Contains("  --app-shadow-card: 0px 1px 3px 0px #0000001a, inset 0px 1px 2px -1px #0000000d;\n", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Css_blocks_strip_a_prefix_so_overrides_share_names()
    {
        var css = Render("""
            { "format": "css", "path": "t.css", "blocks": [
              { "selector": ":root", "include": "color.brand" },
              { "selector": "[data-theme=\"club\"]", "include": "club", "strip": "club" } ] }
            """, """{ "color": { "$type": "color", "brand": { "$value": "#111111" } }, "club": { "color": { "brand": { "$type": "color", "$value": "#d4a017" } } } }""");

        Assert.Contains(":root {\n  --color-brand: #111111;\n}\n\n[data-theme=\"club\"] {\n  --color-brand: #d4a017;\n}\n", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Tailwind_writes_a_theme_block()
    {
        var css = Render("""{ "format": "tailwind", "path": "t.css", "include": ["color.brand", "radius"] }""");

        Assert.Contains("@theme {\n  --color-brand: #2563eb;\n  --radius-md: 6px;\n  --radius-lg: 1rem;\n}\n", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Scss_writes_variables()
    {
        var scss = Render("""{ "format": "scss", "path": "_t.scss", "include": "radius" }""");

        Assert.Equal("// Generated.\n\n$radius-md: 6px;\n$radius-lg: 1rem;\n", scss);
    }

    [Fact]
    public void CSharp_nests_groups_and_types_members()
    {
        var cs = Render("""{ "format": "csharp", "path": "T.cs", "namespace": "App", "className": "Theme", "exclude": "shadow" }""");

        Assert.Contains("namespace App;\n", cs, StringComparison.Ordinal);
        Assert.Contains("public static class Theme\n{\n    /// <summary>The color tokens.</summary>\n    public static class Color\n", cs, StringComparison.Ordinal);
        Assert.Contains("        /// <summary>Brand.</summary>\n        public const string Brand = \"#2563eb\";\n", cs, StringComparison.Ordinal);
        Assert.Contains("        public static class Accent\n        {\n            /// <summary>color.accent.$root</summary>\n            public const string Default = \"#ff0000\";\n", cs, StringComparison.Ordinal);
        Assert.Contains("public const int Bold = 700;", cs, StringComparison.Ordinal);
        Assert.Contains("public static readonly global::System.TimeSpan Fast = global::System.TimeSpan.FromMilliseconds(150);", cs, StringComparison.Ordinal);
        Assert.Contains("        [global::System.Obsolete(\"Use opacity.muted.\")]\n        public const double Half = 0.5;\n", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void CSharp_reports_two_tokens_with_one_name()
    {
        var ex = Assert.Throws<DesignTokenException>(() => Render(
            """{ "format": "csharp", "path": "T.cs", "namespace": "App" }""",
            """{ "c": { "$type": "number", "a-b": { "$value": 1 }, "aB": { "$value": 2 } } }"""));

        Assert.Contains("'c.aB' and 'c.a-b' would both be C.AB in C#", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TypeScript_writes_a_const_object()
    {
        var ts = Render("""{ "format": "typescript", "path": "t.ts", "include": ["color.brand", "color.accent", "font", "opacity"] }""");

        Assert.Equal(
            "// Generated.\n\nexport const tokens = {\n" +
            "  color: {\n    /** Brand. */\n    brand: '#2563eb',\n    accent: {\n      DEFAULT: '#ff0000',\n      soft: '#ffcccc',\n    },\n  },\n" +
            "  font: {\n    body: ['Noto Nastaliq Urdu', 'serif'],\n    bold: 700,\n  },\n" +
            "  opacity: {\n    /** @deprecated Use opacity.muted. */\n    half: 0.5,\n  },\n" +
            "} as const;\n\nexport type Tokens = typeof tokens;\n",
            ts);
    }

    [Fact]
    public void Dart_writes_flutter_constants()
    {
        var dart = Render("""{ "format": "dart", "path": "t.dart", "exclude": "shadow" }""");

        Assert.Contains("import 'dart:ui' show Color, FontWeight;\n", dart, StringComparison.Ordinal);
        Assert.Contains("  static const Color colorBrand = Color(0xFF2563EB);\n", dart, StringComparison.Ordinal);
        Assert.Contains("  static const Color colorOverlay = Color(0x80000000);\n", dart, StringComparison.Ordinal);
        Assert.Contains("  static const double radiusLg = 16.0;\n", dart, StringComparison.Ordinal);
        Assert.Contains("  static const FontWeight fontBold = FontWeight.w700;\n", dart, StringComparison.Ordinal);
        Assert.Contains("  static const Duration motionFast = Duration(microseconds: 150000);\n", dart, StringComparison.Ordinal);
        Assert.Contains("  static const List<String> fontBody = <String>['Noto Nastaliq Urdu', 'serif'];\n", dart, StringComparison.Ordinal);
    }

    [Fact]
    public void Dart_names_a_composite_it_cannot_write()
    {
        var ex = Assert.Throws<DesignTokenException>(() => Render("""{ "format": "dart", "path": "t.dart" }"""));

        Assert.Contains("dart has no form for the shadow token 'shadow.card'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Android_writes_color_resources_only()
    {
        var xml = Render("""{ "format": "android", "path": "colors.xml" }""");

        Assert.Contains("    <color name=\"color_brand\">#2563EB</color>\n    <color name=\"color_link\">#2563EB</color>\n    <color name=\"color_overlay\">#80000000</color>\n", xml, StringComparison.Ordinal);
        Assert.DoesNotContain("radius", xml, StringComparison.Ordinal);
    }

    [Fact]
    public void Ios_writes_one_color_set()
    {
        var json = Render("""{ "format": "ios-colorset", "path": "Brand.colorset/Contents.json", "token": "color.brand" }""");

        Assert.Contains("\"red\" : \"0x25\"", json, StringComparison.Ordinal);
        Assert.Contains("\"alpha\" : \"1.000\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Json_writes_resolved_dtcg()
    {
        var json = Render("""{ "format": "json", "path": "t.json", "include": ["color.link", "color.accent"] }""");
        var tokens = TokenSet.Parse(json);

        Assert.Equal("#2563eb", tokens["color.link"].GetColor().ToHex());
        Assert.Equal("#ff0000", tokens["color.accent.$root"].GetColor().ToHex());
        Assert.Null(tokens["color.link"].AliasOf);
    }

    [Theory]
    [InlineData("""{ "format": "sass", "path": "a" }""", "formats are css")]
    [InlineData("""{ "format": "css", "path": "a", "selectr": ":root" }""", "unknown option \"selectr\"")]
    [InlineData("""{ "format": "csharp", "path": "a" }""", "\"namespace\" is required")]
    [InlineData("""{ "format": "css" }""", "every output needs \"path\"")]
    public void Bad_outputs_fail_clearly(string output, string message)
    {
        var ex = Assert.Throws<DesignTokenException>(() => Render(output));

        Assert.Contains(message, ex.Message, StringComparison.Ordinal);
    }
}
