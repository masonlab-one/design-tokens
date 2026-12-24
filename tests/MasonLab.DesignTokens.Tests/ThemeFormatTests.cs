using MasonLab.DesignTokens.Tool;

namespace MasonLab.DesignTokens.Tests;

[CollectionDefinition(nameof(CurrentFolder), DisableParallelization = true)]
public sealed class CurrentFolder;

[Collection(nameof(CurrentFolder))]
public class ThemeFormatTests
{
    private const string Tokens = """
        {
          "color": {
            "$type": "color",
            "brand": { "$value": "#2563eb", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
            "button": { "$value": "{color.brand.700}" },
            "error": { "$value": "#dc2626" },
            "success": { "$value": "#16a34a" },
            "surface": { "$value": "#ffffff" },
            "text": { "$value": "#0f172a" },
            "border": { "$value": "#e2e8f0" }
          },
          "dark": { "color": { "$type": "color", "surface": { "$value": "#18181b" }, "text": { "$value": "#fafafa" } } },
          "radius": { "$type": "dimension", "md": { "$value": { "value": 0.5, "unit": "rem" } } },
          "font": { "$type": "fontFamily", "sans": { "$value": ["Inter", "Segoe UI", "sans-serif"] }, "mono": { "$value": ["JetBrains Mono", "monospace"] } },
          "motion": { "fast": { "$type": "duration", "$value": { "value": 150, "unit": "ms" } } }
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
    public void Every_format_is_described_with_a_distinct_file_name()
    {
        Assert.Equal(TokenBuild.Formats.Count, TokenBuild.OutputFormats.Count);
        Assert.Equal(TokenBuild.OutputFormats.Count, TokenBuild.OutputFormats.Select(f => f.DefaultFileName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(TokenBuild.OutputFormats, f => f is { Name: "bootstrap", IsTheme: true });
        Assert.Contains(TokenBuild.OutputFormats, f => f is { Name: "css", IsTheme: false });
    }

    [Fact]
    public void Roles_are_found_by_name_and_the_dark_scheme_under_dark()
    {
        var scss = Render("""{ "format": "bootstrap", "path": "b.scss" }""");

        Assert.Contains("$primary: #2563eb;\n", scss, StringComparison.Ordinal);
        Assert.Contains("$danger: #dc2626;\n", scss, StringComparison.Ordinal);
        Assert.Contains("$success: #16a34a;\n", scss, StringComparison.Ordinal);
        Assert.Contains("$body-bg: #ffffff;\n$body-color: #0f172a;\n", scss, StringComparison.Ordinal);
        Assert.Contains("$body-bg-dark: #18181b;\n$body-color-dark: #fafafa;\n", scss, StringComparison.Ordinal);
        Assert.Contains("$border-radius: 0.5rem;\n", scss, StringComparison.Ordinal);
        Assert.Contains("$font-family-monospace: 'JetBrains Mono', monospace;\n", scss, StringComparison.Ordinal);
        Assert.DoesNotContain("$warning", scss, StringComparison.Ordinal);
    }

    [Fact]
    public void A_mapped_role_wins_and_a_ramp_step_is_referenced()
    {
        var preset = Render("""{ "format": "primeuix", "path": "p.ts", "roles": { "primary": "color.button" } }""");

        Assert.Contains("import Aura from '@primeuix/themes/aura';", preset, StringComparison.Ordinal);
        Assert.Contains("      500: '#2563eb',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          color: '{primary.700}',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          hoverColor: '{primary.800}',\n", preset, StringComparison.Ordinal);
        Assert.Contains("borderRadius: { md: '0.5rem' }", preset, StringComparison.Ordinal);
    }

    [Fact]
    public void A_primeuix_preset_imports_from_the_named_module()
    {
        var preset = Render("""{ "format": "primeuix", "path": "p.ts", "preset": "lara", "module": "@scope/fork-themes" }""");

        Assert.Contains("import { definePreset } from '@scope/fork-themes';\n", preset, StringComparison.Ordinal);
        Assert.Contains("import Lara from '@scope/fork-themes/lara';\n", preset, StringComparison.Ordinal);
        Assert.DoesNotContain("@primeuix/themes", preset, StringComparison.Ordinal);
    }

    [Fact]
    public void A_primeuix_preset_takes_surface_ramps_and_chart_series_per_scheme()
    {
        var tokens = Tokens.Replace("\"radius\":", """
            "surface": { "$type": "color", "0": { "$value": "#ffffff" }, "50": { "$value": "#f8fafc" }, "950": { "$value": "#020617" } },
            "chart": { "$type": "color", "1": { "$value": "#2563eb" }, "2": { "$value": "#16a34a" } },
            "night": { "surface": { "$type": "color", "0": { "$value": "#000000" }, "950": { "$value": "#fafafa" } },
                       "chart": { "$type": "color", "1": { "$value": "#93c5fd" } } },
            "radius":
            """, StringComparison.Ordinal);
        var preset = Render("""
            { "format": "primeuix", "path": "p.ts", "darkPrefix": "night", "surface": "surface", "chartSeries": "chart" }
            """, tokens);

        Assert.Contains("      light: {\n        surface: {\n          0: '#ffffff',\n          50: '#f8fafc',\n          950: '#020617',\n        },\n        primary: {\n", preset, StringComparison.Ordinal);
        Assert.Contains("      dark: {\n        surface: {\n          0: '#000000',\n          950: '#fafafa',\n        },\n", preset, StringComparison.Ordinal);
        Assert.Contains(
            "  extend: {\n    colorScheme: {\n      light: {\n        chart: {\n          series: {\n            1: '#2563eb',\n            2: '#16a34a',\n          },\n        },\n      },\n" +
            "      dark: {\n        chart: {\n          series: {\n            1: '#93c5fd',\n          },\n        },\n      },\n    },\n  },\n});\n",
            preset, StringComparison.Ordinal);
    }

    [Fact]
    public void Per_scheme_roles_made_with_after_on_another_brand_stay_ramp_references()
    {
        var preset = Render("""
            { "format": "primeuix", "path": "p.ts", "roles": {
                "light": { "primary": "light.color", "primaryHover": "light.hoverColor", "primaryActive": "light.activeColor", "onPrimary": "light.contrastColor" },
                "dark": { "primary": "night.color", "primaryHover": "night.hoverColor", "primaryActive": "night.activeColor" } } }
            """, """
            { "brand": { "$type": "color", "$value": "#10b981", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
              "light": { "$type": "color",
                "color": { "$value": "{brand.500}", "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "#ffffff" } } },
                "hoverColor": { "$value": "{brand.500}", "$extensions": { "one.masonlab.tokens": { "after": "{light.color}" } } },
                "activeColor": { "$value": "{brand.500}", "$extensions": { "one.masonlab.tokens": { "after": "{light.color}", "steps": 2 } } },
                "contrastColor": { "$value": "#fefefe" } },
              "night": { "$type": "color",
                "color": { "$value": "{brand.400}" },
                "hoverColor": { "$value": "{brand.500}", "$extensions": { "one.masonlab.tokens": { "after": "{night.color}", "steps": -1 } } },
                "activeColor": { "$value": "{brand.500}", "$extensions": { "one.masonlab.tokens": { "after": "{night.color}", "steps": -2 } } } } }
            """);

        Assert.Contains("          color: '{primary.700}',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          hoverColor: '{primary.800}',\n          activeColor: '{primary.900}',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          contrastColor: '#fefefe',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          color: '{primary.400}',\n", preset, StringComparison.Ordinal);
        Assert.Contains("      500: '#10b981',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          hoverColor: '{primary.300}',\n          activeColor: '{primary.200}',\n", preset, StringComparison.Ordinal);
    }

    [Fact]
    public void A_dark_pick_equal_to_the_light_one_is_still_used()
    {
        var preset = Render("""
            { "format": "primeuix", "path": "p.ts", "roles": { "light": { "primary": "color.brand.600" }, "dark": { "primary": "color.brand.600" } } }
            """);

        Assert.Contains("      dark: {\n        primary: {\n          color: '{primary.600}',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          hoverColor: '{primary.500}',\n          activeColor: '{primary.400}',\n", preset, StringComparison.Ordinal);
    }

    [Fact]
    public void Hover_and_active_roles_reach_every_library_with_a_slot_for_them()
    {
        var tokens = Tokens.Replace("\"error\":", """
            "primaryHover": { "$value": "#111111" }, "primaryActive": { "$value": "#222222" },
            "error":
            """, StringComparison.Ordinal);

        Assert.Contains("    colorPrimaryHover: '#111111',\n    colorPrimaryActive: '#222222',\n", Render("""{ "format": "antd", "path": "a.ts" }""", tokens), StringComparison.Ordinal);
        Assert.Contains("dark: '#111111'", Render("""{ "format": "mui", "path": "m.ts" }""", tokens), StringComparison.Ordinal);
        Assert.Contains("  colorBrandBackgroundHover: '#111111',\n  colorBrandBackgroundPressed: '#222222',\n", Render("""{ "format": "fluent-react", "path": "f.ts" }""", tokens), StringComparison.Ordinal);
        Assert.Contains("PrimaryDarken = \"#111111\"", Render("""{ "format": "mudblazor", "path": "M.cs", "namespace": "App" }""", tokens), StringComparison.Ordinal);
        Assert.Contains("  --bs-btn-hover-bg: #111111;\n", Render("""{ "format": "bootstrap", "path": "b.css", "mode": "css" }""", tokens), StringComparison.Ordinal);
        var preset = Render("""{ "format": "primeuix", "path": "p.ts" }""", tokens);
        Assert.Contains("          hoverColor: '#111111',\n          activeColor: '#222222',\n", preset, StringComparison.Ordinal);
        Assert.Contains("          hoverColor: '{primary.300}',\n", preset, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "dark": { "colour": "color.brand" } }""", "unknown role \"roles.dark.colour\"")]
    [InlineData("""{ "light": { "primaryHover": "color.missing" } }""", "role \"light.primaryHover\" names 'color.missing', which is not a token")]
    [InlineData("""{ "dark": "color.brand" }""", "\"roles.dark\" maps role names to token paths for the dark scheme")]
    public void Per_scheme_roles_name_what_is_wrong(string roles, string message)
    {
        var ex = Assert.Throws<DesignTokenException>(() => Render($$"""{ "format": "primeuix", "path": "p.ts", "roles": {{roles}} }"""));

        Assert.Contains(message, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_primeuix_preset_extend_is_merged_as_a_third_argument()
    {
        var preset = Render("""
            { "format": "primeuix", "path": "p.ts",
              "presetExtend": { "components": { "button": { "root": { "borderRadius": "{border.radius.xl}" } } }, "semantic": { "focus-ring": { "width": "2px" } } } }
            """);

        Assert.Contains(
            "}, {\n  components: {\n    button: {\n      root: {\n        borderRadius: '{border.radius.xl}',\n      },\n    },\n  },\n" +
            "  semantic: {\n    'focus-ring': {\n      width: '2px',\n    },\n  },\n});\n",
            preset, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"surface\": \"color.brand.nothing\"", "\"surface\" 'color.brand.nothing' has no color steps")]
    [InlineData("\"chartSeries\": 3", "\"chartSeries\" is a token path or")]
    [InlineData("\"presetExtend\": []", "\"presetExtend\" must be a JSON object")]
    public void A_primeuix_option_names_what_is_wrong(string option, string message)
    {
        var ex = Assert.Throws<DesignTokenException>(() => Render($$"""{ "format": "primeuix", "path": "p.ts", {{option}} }"""));

        Assert.Contains(message, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Light_neutrals_never_reach_the_dark_scheme()
    {
        var tokens = Tokens.Replace("\"dark\": { \"color\": { \"$type\": \"color\", \"surface\": { \"$value\": \"#18181b\" }, \"text\": { \"$value\": \"#fafafa\" } } },", string.Empty, StringComparison.Ordinal);
        var mui = Render("""{ "format": "mui", "path": "m.ts" }""", tokens);

        var dark = mui[mui.IndexOf("    dark: {", StringComparison.Ordinal)..];
        Assert.Contains("primary: { main: '#2563eb', contrastText: '#ffffff' }", dark, StringComparison.Ordinal);
        Assert.DoesNotContain("background:", dark, StringComparison.Ordinal);
        Assert.DoesNotContain("#0f172a", dark, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_primary_and_bad_roles_are_explained()
    {
        var noPrimary = Assert.Throws<DesignTokenException>(() => Render("""{ "format": "mui", "path": "m.ts" }""", """{ "color": { "text": { "$type": "color", "$value": "#000000" } } }"""));
        Assert.Contains("needs a primary color", noPrimary.Message, StringComparison.Ordinal);

        var unknown = Assert.Throws<DesignTokenException>(() => Render("""{ "format": "mui", "path": "m.ts", "roles": { "brandy": "color.brand" } }"""));
        Assert.Contains("unknown role \"brandy\"", unknown.Message, StringComparison.Ordinal);

        var wrongType = Assert.Throws<DesignTokenException>(() => Render("""{ "format": "mui", "path": "m.ts", "roles": { "primary": "radius.md" } }"""));
        Assert.Contains("needs a color token", wrongType.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Script_themes_use_each_library_entry_point()
    {
        Assert.Contains("export const theme = createTheme({", Render("""{ "format": "mui", "path": "m.ts" }"""), StringComparison.Ordinal);
        Assert.Contains("shape: { borderRadius: 8 }", Render("""{ "format": "mui", "path": "m.ts" }"""), StringComparison.Ordinal);

        var antd = Render("""{ "format": "antd", "path": "a.ts" }""");
        Assert.Contains("algorithm: theme.darkAlgorithm,", antd, StringComparison.Ordinal);
        Assert.Contains("    colorError: '#dc2626',\n", antd, StringComparison.Ordinal);
        Assert.Contains("    borderRadius: 8,\n", antd, StringComparison.Ordinal);

        var chakra = Render("""{ "format": "chakra", "path": "c.ts", "palette": "acme" }""");
        Assert.Contains("export const system = createSystem(defaultConfig, config);", chakra, StringComparison.Ordinal);
        Assert.Contains("solid: { value: { _light: '{colors.acme.500}', _dark: '{colors.acme.500}' } }", chakra, StringComparison.Ordinal);
        Assert.Contains("body: { value: \"Inter, 'Segoe UI', sans-serif\" }", chakra, StringComparison.Ordinal);

        var vuetify = Render("""{ "format": "vuetify", "path": "v.ts" }""");
        Assert.Contains("export const darkTheme: ThemeDefinition = {\n  dark: true,", vuetify, StringComparison.Ordinal);
        Assert.Contains("    'on-primary': '#ffffff',\n", vuetify, StringComparison.Ordinal);

        var fluent = Render("""{ "format": "fluent-react", "path": "f.ts" }""");
        Assert.Contains("  80: '#2563eb',\n", fluent, StringComparison.Ordinal);
        Assert.Contains("  ...createDarkTheme(brand),\n  colorBrandForeground1: brand[110],", fluent, StringComparison.Ordinal);
    }

    [Fact]
    public void Css_themes_write_the_variables_each_library_reads()
    {
        var shadcn = Render("""{ "format": "shadcn", "path": "s.css" }""");
        Assert.Contains(":root {\n  --radius: 0.5rem;\n  --background: #ffffff;\n  --foreground: #0f172a;\n", shadcn, StringComparison.Ordinal);
        Assert.Contains(".dark {\n  --background: #18181b;\n", shadcn, StringComparison.Ordinal);
        Assert.Contains("  --destructive: #dc2626;\n", shadcn, StringComparison.Ordinal);

        var daisy = Render("""{ "format": "daisyui", "path": "d.css", "name": "acme" }""");
        Assert.Contains("@plugin \"daisyui/theme\" {\n  name: \"acme\";\n  default: true;", daisy, StringComparison.Ordinal);
        Assert.Contains("  name: \"acme-dark\";\n  default: false;\n  prefersdark: true;", daisy, StringComparison.Ordinal);
        Assert.Contains("  --color-error: #dc2626;\n", daisy, StringComparison.Ordinal);
        Assert.Contains("  --color-warning: oklch(", daisy, StringComparison.Ordinal);

        var material = Render("""{ "format": "material3", "path": "m.css", "prefix": "mat" }""");
        Assert.Contains("  --mat-sys-primary: #2563eb;\n", material, StringComparison.Ordinal);
        Assert.Contains("  --mat-sys-corner-medium: 0.5rem;\n", material, StringComparison.Ordinal);

        var bootstrap = Render("""{ "format": "bootstrap", "path": "b.css", "mode": "css" }""");
        Assert.Contains("  --bs-primary-rgb: 37, 99, 235;\n", bootstrap, StringComparison.Ordinal);
        Assert.Contains("[data-bs-theme=dark] {\n", bootstrap, StringComparison.Ordinal);
        Assert.Contains(".btn-primary {\n  --bs-btn-color: #ffffff;\n  --bs-btn-bg: #2563eb;\n", bootstrap, StringComparison.Ordinal);
    }

    [Fact]
    public void Dotnet_themes_and_xaml()
    {
        var mud = Render("""{ "format": "mudblazor", "path": "M.cs", "namespace": "Acme.Ui" }""");
        Assert.Contains("namespace Acme.Ui;", mud, StringComparison.Ordinal);
        Assert.Contains("public static class MudAppTheme", mud, StringComparison.Ordinal);
        Assert.Contains("            Error = \"#dc2626\",\n", mud, StringComparison.Ordinal);
        Assert.Contains("DefaultBorderRadius = \"0.5rem\"", mud, StringComparison.Ordinal);

        var fluent = Render("""{ "format": "fluent-blazor", "path": "F.cs" }""");
        Assert.Contains("public static ThemeSettings Dark { get; } = new(\"#2563eb\", 0, 0, ThemeMode.Dark, true);", fluent, StringComparison.Ordinal);

        var wpf = Render("""{ "format": "xaml", "path": "T.xaml", "flavor": "wpf", "exclude": "dark" }""");
        Assert.Contains("xmlns:sys=\"clr-namespace:System;assembly=mscorlib\"", wpf, StringComparison.Ordinal);
        Assert.Contains("    <Color x:Key=\"ColorBrand500\">#2563EB</Color>\n", wpf, StringComparison.Ordinal);
        Assert.Contains("    <CornerRadius x:Key=\"RadiusMd\">8</CornerRadius>\n", wpf, StringComparison.Ordinal);
        Assert.Contains("    <FontFamily x:Key=\"FontSans\">Inter, Segoe UI, sans-serif</FontFamily>\n", wpf, StringComparison.Ordinal);
        Assert.DoesNotContain("MotionFast", wpf, StringComparison.Ordinal);

        var maui = Render("""{ "format": "xaml", "path": "T.xaml", "exclude": "dark" }""");
        Assert.Contains("    <x:Double x:Key=\"RadiusMd\">8</x:Double>\n", maui, StringComparison.Ordinal);
        Assert.Contains("    <x:String x:Key=\"FontSans\">Inter</x:String>\n", maui, StringComparison.Ordinal);
    }

    [Fact]
    public void Tailwind3_sorts_tokens_into_theme_keys()
    {
        var js = Render("""{ "format": "tailwind3", "path": "t.js", "exclude": "dark" }""");

        Assert.Contains("    colors: {\n      brand: '#2563eb',\n      'brand-50': ", js, StringComparison.Ordinal);
        Assert.Contains("    borderRadius: {\n      md: '0.5rem',\n    },\n", js, StringComparison.Ordinal);
        Assert.Contains("      mono: ['JetBrains Mono', 'monospace'],\n", js, StringComparison.Ordinal);
        Assert.Contains("    transitionDuration: {\n      fast: '150ms',\n", js, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_writes_formats_without_a_configuration_and_can_save_one()
    {
        using var folder = new TempFolder();
        var tokens = folder.Write("tokens.json", Tokens);
        var output = new StringWriter();
        var error = new StringWriter();
        var current = Directory.GetCurrentDirectory();
        Directory.SetCurrentDirectory(folder.Path);
        try
        {
            Assert.Equal(0, Cli.Run(["generate", "tokens.json", "--format", "css", "mui", "-f", "bootstrap,csharp", "-o", "out", "--role", "primary=color.button", "--save-config"], output, error));

            Assert.Contains("[tokens] 4 output(s), 4 written.", output.ToString(), StringComparison.Ordinal);
            Assert.Contains(".dark {\n  --color-surface: #18181b;", folder.Read("out/tokens.css"), StringComparison.Ordinal);
            Assert.Contains("main: '#1a45a5'", folder.Read("out/mui-theme.ts"), StringComparison.Ordinal);
            Assert.DoesNotContain("Dark", folder.Read("out/DesignTokens.cs"), StringComparison.Ordinal);
            Assert.Contains("\"primary\": \"color.button\"", folder.Read("design-tokens.json"), StringComparison.Ordinal);
            Assert.Equal(0, Cli.Run(["check"], output, error));
        }
        finally
        {
            Directory.SetCurrentDirectory(current);
        }
        Assert.True(File.Exists(tokens));
    }

    [Fact]
    public void Generate_asks_the_picker_or_fails_without_one()
    {
        using var folder = new TempFolder();
        var tokens = folder.Write("tokens.json", Tokens);
        var outFolder = Path.Combine(folder.Path, "out");
        var error = new StringWriter();

        Assert.Equal(2, Cli.Run(["generate", tokens, "-o", outFolder], TextWriter.Null, error));
        Assert.Contains("Name the formats with --format", error.ToString(), StringComparison.Ordinal);

        IReadOnlyList<OutputFormat>? offered = null;
        Assert.Equal(0, Cli.Run(["generate", tokens, "-o", outFolder], TextWriter.Null, TextWriter.Null, formats =>
        {
            offered = formats;
            return ["vuetify", "daisyui"];
        }));
        Assert.NotNull(offered);
        Assert.True(File.Exists(Path.Combine(outFolder, "vuetify-themes.ts")));
        Assert.True(File.Exists(Path.Combine(outFolder, "daisyui-theme.css")));

        Assert.Equal(2, Cli.Run(["generate", tokens, "-f", "ios-colorset", "-o", outFolder], TextWriter.Null, error));
        Assert.Equal(2, Cli.Run(["generate", tokens, "-f", "mui", "-r", "primary", "-o", outFolder], TextWriter.Null, error));
        Assert.Contains("--role takes key=value; got 'primary'.", error.ToString(), StringComparison.Ordinal);

        var unknown = new StringWriter();
        Assert.Equal(2, Cli.Run(["generate", tokens, "-f", "css,bootstrapp", "-o", outFolder], TextWriter.Null, unknown));
        Assert.StartsWith("[tokens] Unknown format 'bootstrapp'. Formats: ", unknown.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Formats_lists_formats_and_roles()
    {
        var output = new StringWriter();

        Assert.Equal(0, Cli.Run(["formats"], output, TextWriter.Null));

        Assert.Contains("  mudblazor      MudBlazor MudTheme", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("  primary        color.primary, color.brand", output.ToString(), StringComparison.Ordinal);
    }
}
