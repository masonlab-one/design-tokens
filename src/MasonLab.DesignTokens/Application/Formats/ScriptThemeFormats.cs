using System.Globalization;
using System.Text;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>
/// TypeScript themes for JavaScript UI libraries, built from <see cref="ThemeRoles"/>: MUI, Ant Design, Chakra UI v3,
/// PrimeUIX (PrimeNG, PrimeVue, PrimeReact), Vuetify and Fluent UI React v9; plus a Tailwind v3 theme from every token.
/// </summary>
internal static class ScriptThemeFormats
{
    private static readonly int[] FluentSteps = [10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 150, 160];

    /// <summary>MUI: <c>createTheme</c> with light and dark <c>colorSchemes</c>.</summary>
    public static string Mui(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var ts = Header(spec);
        ts.Append("import { createTheme } from '@mui/material/styles';\n\n");
        ts.Append(CultureInfo.InvariantCulture, $"export const {spec.Text("name") ?? "theme"} = createTheme({{\n");
        ts.Append("  colorSchemes: {\n");
        MuiPalette(ts, "light", roles.Light);
        MuiPalette(ts, "dark", roles.Dark);
        ts.Append("  },\n");
        var light = roles.Light;
        if (light.Measure("radius") is { } radius)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  shape: {{ borderRadius: {ThemeRoles.Px(radius)} }},\n");
        }
        if (light.Fonts("fontFamily") is not null || light.Measure("fontSize") is not null)
        {
            ts.Append("  typography: {\n");
            if (light.Fonts("fontFamily") is { } sans)
            {
                ts.Append(CultureInfo.InvariantCulture, $"    fontFamily: {Q(CssValues.FontList(sans))},\n");
            }
            if (light.Measure("fontSize") is { } size)
            {
                ts.Append(CultureInfo.InvariantCulture, $"    fontSize: {ThemeRoles.Px(size)},\n");
            }
            ts.Append("  },\n");
        }
        ts.Append("});\n");
        return ts.ToString();
    }

    private static void MuiPalette(StringBuilder ts, string scheme, ThemeRoles.Scheme s)
    {
        ts.Append(CultureInfo.InvariantCulture, $"    {scheme}: {{\n      palette: {{\n");
        ts.Append(CultureInfo.InvariantCulture, $"        primary: {{ main: {Q(s.Primary.ToHex())}, contrastText: {Q(s.ContentOf("onPrimary", "primary").ToHex())} }},\n");
        foreach (var (role, name) in new[] { ("secondary", "secondary"), ("danger", "error"), ("warning", "warning"), ("info", "info"), ("success", "success") })
        {
            if (s.Hex(role) is { } hex)
            {
                ts.Append(CultureInfo.InvariantCulture, $"        {name}: {{ main: {Q(hex)} }},\n");
            }
        }
        if (s.Has("background") || s.Has("surface"))
        {
            var parts = new List<string>();
            if (s.Hex("background") is { } bg)
            {
                parts.Add($"default: {Q(bg)}");
            }
            if (s.Hex("surface") is { } paper)
            {
                parts.Add($"paper: {Q(paper)}");
            }
            ts.Append(CultureInfo.InvariantCulture, $"        background: {{ {string.Join(", ", parts)} }},\n");
        }
        if (s.Has("text") || s.Has("textMuted"))
        {
            var parts = new List<string>();
            if (s.Hex("text") is { } text)
            {
                parts.Add($"primary: {Q(text)}");
            }
            if (s.Hex("textMuted") is { } muted)
            {
                parts.Add($"secondary: {Q(muted)}");
            }
            ts.Append(CultureInfo.InvariantCulture, $"        text: {{ {string.Join(", ", parts)} }},\n");
        }
        if (s.Hex("border") is { } divider)
        {
            ts.Append(CultureInfo.InvariantCulture, $"        divider: {Q(divider)},\n");
        }
        ts.Append("      },\n    },\n");
    }

    /// <summary>Ant Design 5/6: a light <c>ThemeConfig</c> and a dark one on <c>theme.darkAlgorithm</c>.</summary>
    public static string Antd(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var ts = Header(spec);
        ts.Append("import { theme, type ThemeConfig } from 'antd';\n\n");
        AntdTheme(ts, "lightTheme", roles.Light, "theme.defaultAlgorithm");
        ts.Append('\n');
        AntdTheme(ts, "darkTheme", roles.Dark, "theme.darkAlgorithm");
        return ts.ToString();
    }

    private static void AntdTheme(StringBuilder ts, string name, ThemeRoles.Scheme s, string algorithm)
    {
        ts.Append(CultureInfo.InvariantCulture, $"export const {name}: ThemeConfig = {{\n  algorithm: {algorithm},\n  token: {{\n");
        void Seed(string key, string? value)
        {
            if (value is not null)
            {
                ts.Append(CultureInfo.InvariantCulture, $"    {key}: {value},\n");
            }
        }

        Seed("colorPrimary", Q(s.Primary.ToHex()));
        Seed("colorSuccess", s.Hex("success") is { } success ? Q(success) : null);
        Seed("colorWarning", s.Hex("warning") is { } warning ? Q(warning) : null);
        Seed("colorError", s.Hex("danger") is { } error ? Q(error) : null);
        Seed("colorInfo", s.Hex("info") is { } info ? Q(info) : null);
        Seed("colorTextBase", s.Hex("text") is { } text ? Q(text) : null);
        Seed("colorBgBase", s.Hex("background") is { } bg ? Q(bg) : null);
        Seed("borderRadius", s.Measure("radius") is { } radius ? ThemeRoles.Px(radius) : null);
        Seed("fontFamily", s.Fonts("fontFamily") is { } sans ? Q(CssValues.FontList(sans)) : null);
        Seed("fontFamilyCode", s.Fonts("monoFontFamily") is { } mono ? Q(CssValues.FontList(mono)) : null);
        Seed("fontSize", s.Measure("fontSize") is { } size ? ThemeRoles.Px(size) : null);
        ts.Append("  },\n};\n");
    }

    /// <summary>
    /// Chakra UI v3: the primary ramp as a color palette (<c>colorPalette="brand"</c>) with the semantic tokens Chakra's
    /// own palettes have, fonts and the default radius, merged into <c>defaultConfig</c> by <c>createSystem</c>.
    /// </summary>
    public static string Chakra(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var palette = spec.Text("palette") ?? "brand";
        var l = roles.Light;
        var d = roles.Dark;
        var ts = Header(spec);
        ts.Append("import { createSystem, defaultConfig, defineConfig } from '@chakra-ui/react';\n\n");
        ts.Append("const config = defineConfig({\n  theme: {\n    tokens: {\n      colors: {\n");
        ts.Append(CultureInfo.InvariantCulture, $"        {Key(palette)}: {{\n");
        foreach (var shade in l.PrimaryRamp)
        {
            ts.Append(CultureInfo.InvariantCulture, $"          {shade.Step}: {{ value: {Q(shade.Color.ToHex())} }},\n");
        }
        ts.Append("        },\n      },\n");
        if (l.Fonts("fontFamily") is not null || l.Fonts("monoFontFamily") is not null)
        {
            ts.Append("      fonts: {\n");
            if (l.Fonts("fontFamily") is { } sans)
            {
                ts.Append(CultureInfo.InvariantCulture, $"        body: {{ value: {Q(CssValues.FontList(sans))} }},\n");
                ts.Append(CultureInfo.InvariantCulture, $"        heading: {{ value: {Q(CssValues.FontList(sans))} }},\n");
            }
            if (l.Fonts("monoFontFamily") is { } mono)
            {
                ts.Append(CultureInfo.InvariantCulture, $"        mono: {{ value: {Q(CssValues.FontList(mono))} }},\n");
            }
            ts.Append("      },\n");
        }
        ts.Append("    },\n    semanticTokens: {\n      colors: {\n");
        ts.Append(CultureInfo.InvariantCulture, $"        {Key(palette)}: {{\n");
        string Ref(int step) => Q($"{{colors.{palette}.{step}}}");
        string Of(ThemeRoles.Scheme s) => s.StepOf(s.Primary) is { } step ? Ref(step) : Q(s.Primary.ToHex());
        void Semantic(string name, string light, string dark) =>
            ts.Append(CultureInfo.InvariantCulture, $"          {name}: {{ value: {{ _light: {light}, _dark: {dark} }} }},\n");
        Semantic("solid", Of(l), Of(d));
        Semantic("contrast", Q(l.ContentOf("onPrimary", "primary").ToHex()), Q(d.ContentOf("onPrimary", "primary").ToHex()));
        Semantic("fg", Ref(700), Ref(300));
        Semantic("subtle", Ref(100), Ref(900));
        Semantic("muted", Ref(200), Ref(800));
        Semantic("emphasized", Ref(300), Ref(700));
        Semantic("focusRing", Ref(500), Ref(500));
        Semantic("border", Ref(500), Ref(400));
        ts.Append("        },\n");
        if (l.Has("background") || d.Has("background"))
        {
            ts.Append(CultureInfo.InvariantCulture, $"        bg: {{ DEFAULT: {{ value: {{ _light: {Q(l.Background.ToHex())}, _dark: {Q(d.Background.ToHex())} }} }} }},\n");
        }
        if (l.Has("text") || d.Has("text"))
        {
            ts.Append(CultureInfo.InvariantCulture, $"        fg: {{ DEFAULT: {{ value: {{ _light: {Q(l.Text.ToHex())}, _dark: {Q(d.Text.ToHex())} }} }} }},\n");
        }
        ts.Append("      },\n");
        if (l.Measure("radius") is { } radius)
        {
            ts.Append(CultureInfo.InvariantCulture, $"      radii: {{ l2: {{ value: {Q(radius.ToString())} }} }},\n");
        }
        ts.Append("    },\n  },\n});\n\n");
        ts.Append(CultureInfo.InvariantCulture, $"export const {spec.Text("name") ?? "system"} = createSystem(defaultConfig, config);\n");
        return ts.ToString();
    }

    /// <summary>
    /// PrimeUIX (PrimeNG 20+, PrimeVue 4, PrimeReact 11): a <c>definePreset</c> over Aura, Lara, Nora or Material with
    /// the primary ramp, the primary color per scheme and the default radius. <c>module</c> names the package the
    /// preset imports from (default <c>@primeuix/themes</c>), for a compatible theme package under another name.
    /// </summary>
    public static string PrimeUix(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var preset = spec.Text("preset") ?? "aura";
        if (preset is not ("aura" or "lara" or "nora" or "material"))
        {
            throw new DesignTokenException($"Output '{spec.Path}': primeuix \"preset\" is aura, lara, nora or material.");
        }

        var module = spec.Text("module") ?? "@primeuix/themes";
        var basePreset = char.ToUpperInvariant(preset[0]) + preset[1..];
        var l = roles.Light;
        var d = roles.Dark;
        var ts = Header(spec);
        ts.Append(CultureInfo.InvariantCulture, $"import {{ definePreset }} from {Q(module)};\n");
        ts.Append(CultureInfo.InvariantCulture, $"import {basePreset} from {Q(module + "/" + preset)};\n\n");
        ts.Append(CultureInfo.InvariantCulture, $"export const {spec.Text("name") ?? "Preset"} = definePreset({basePreset}, {{\n");
        if (l.Measure("radius") is { } radius)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  primitive: {{\n    borderRadius: {{ md: {Q(radius.ToString())} }},\n  }},\n");
        }
        ts.Append("  semantic: {\n    primary: {\n");
        foreach (var shade in l.PrimaryRamp)
        {
            ts.Append(CultureInfo.InvariantCulture, $"      {shade.Step}: {Q(shade.Color.ToHex())},\n");
        }
        ts.Append("    },\n    colorScheme: {\n");
        static string Color(ThemeRoles.Scheme s) => s.StepOf(s.Primary) is { } step ? Q($"{{primary.{step}}}") : Q(s.Primary.ToHex());
        var lightStep = l.StepOf(l.Primary) ?? 500;
        ts.Append("      light: {\n        primary: {\n");
        ts.Append(CultureInfo.InvariantCulture, $"          color: {Color(l)},\n");
        ts.Append(CultureInfo.InvariantCulture, $"          contrastColor: {Q(l.ContentOf("onPrimary", "primary").ToHex())},\n");
        ts.Append(CultureInfo.InvariantCulture, $"          hoverColor: {Q($"{{primary.{Math.Min(lightStep + 100, 900)}}}")},\n");
        ts.Append(CultureInfo.InvariantCulture, $"          activeColor: {Q($"{{primary.{Math.Min(lightStep + 200, 950)}}}")},\n");
        ts.Append("        },\n      },\n");
        ts.Append("      dark: {\n        primary: {\n");
        if (roles.HasDark && d.Primary != l.Primary)
        {
            var darkStep = d.StepOf(d.Primary) ?? 400;
            ts.Append(CultureInfo.InvariantCulture, $"          color: {Color(d)},\n");
            ts.Append(CultureInfo.InvariantCulture, $"          contrastColor: {Q(d.ContentOf("onPrimary", "primary").ToHex())},\n");
            ts.Append(CultureInfo.InvariantCulture, $"          hoverColor: {Q($"{{primary.{Math.Max(darkStep - 100, 50)}}}")},\n");
            ts.Append(CultureInfo.InvariantCulture, $"          activeColor: {Q($"{{primary.{Math.Max(darkStep - 200, 50)}}}")},\n");
        }
        else
        {
            ts.Append("          color: '{primary.400}',\n          contrastColor: '{surface.900}',\n");
            ts.Append("          hoverColor: '{primary.300}',\n          activeColor: '{primary.200}',\n");
        }
        ts.Append("        },\n      },\n    },\n  },\n});\n");
        return ts.ToString();
    }

    /// <summary>Vuetify 3/4: light and dark <c>ThemeDefinition</c>s for <c>createVuetify({ theme: { themes } })</c>.</summary>
    public static string Vuetify(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var ts = Header(spec);
        ts.Append("import type { ThemeDefinition } from 'vuetify';\n\n");
        VuetifyTheme(ts, "lightTheme", roles.Light);
        ts.Append('\n');
        VuetifyTheme(ts, "darkTheme", roles.Dark);
        ts.Append("\nexport const themes = { light: lightTheme, dark: darkTheme };\n");
        return ts.ToString();
    }

    private static void VuetifyTheme(StringBuilder ts, string name, ThemeRoles.Scheme s)
    {
        ts.Append(CultureInfo.InvariantCulture, $"export const {name}: ThemeDefinition = {{\n  dark: {(s.IsDark ? "true" : "false")},\n  colors: {{\n");
        void Color(string key, string? hex)
        {
            if (hex is not null)
            {
                ts.Append(CultureInfo.InvariantCulture, $"    {Key(key)}: {Q(hex)},\n");
            }
        }

        Color("background", s.Hex("background"));
        Color("surface", s.Hex("surface"));
        Color("primary", s.Primary.ToHex());
        Color("secondary", s.Hex("secondary"));
        Color("success", s.Hex("success"));
        Color("warning", s.Hex("warning"));
        Color("error", s.Hex("danger"));
        Color("info", s.Hex("info"));
        Color("on-primary", s.ContentOf("onPrimary", "primary").ToHex());
        Color("on-background", s.Hex("text"));
        Color("on-surface", s.Hex("text"));
        ts.Append("  },\n};\n");
    }

    /// <summary>
    /// Fluent UI React v9: a 16-step <c>BrandVariants</c> ramp with the primary color at 80 (the step Fluent's light theme
    /// fills buttons with), then <c>createLightTheme</c> and <c>createDarkTheme</c> with radius and fonts. The ramp mixes
    /// toward black and white; Fluent's own theme designer bends hue, so its shades differ slightly.
    /// </summary>
    public static string FluentReact(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var module = spec.Text("module") ?? "@fluentui/react-components";
        var primary = roles.Light.Primary.WithoutAlpha();
        var black = new TokenColor(0, 0, 0);
        var white = new TokenColor(255, 255, 255);
        var ts = Header(spec);
        ts.Append(CultureInfo.InvariantCulture, $"import {{ createDarkTheme, createLightTheme, type BrandVariants, type Theme }} from {Q(module)};\n\n");
        ts.Append("export const brand: BrandVariants = {\n");
        foreach (var step in FluentSteps)
        {
            var shade = step switch
            {
                < 80 => ThemeRoles.Mix(primary, black, (80 - step) / 70.0 * 0.85),
                > 80 => ThemeRoles.Mix(primary, white, (step - 80) / 80.0 * 0.85),
                _ => primary,
            };
            ts.Append(CultureInfo.InvariantCulture, $"  {step}: {Q(shade.ToHex())},\n");
        }
        ts.Append("};\n\n");
        FluentTheme(ts, "lightTheme", "createLightTheme", roles.Light, []);
        ts.Append('\n');
        FluentTheme(ts, "darkTheme", "createDarkTheme", roles.Dark, ["  colorBrandForeground1: brand[110],\n", "  colorBrandForeground2: brand[120],\n"]);
        return ts.ToString();
    }

    private static void FluentTheme(StringBuilder ts, string name, string factory, ThemeRoles.Scheme s, string[] extra)
    {
        ts.Append(CultureInfo.InvariantCulture, $"export const {name}: Theme = {{\n  ...{factory}(brand),\n");
        foreach (var line in extra)
        {
            ts.Append(line);
        }
        if (s.Hex("background") is { } bg)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  colorNeutralBackground1: {Q(bg)},\n");
        }
        if (s.Hex("text") is { } text)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  colorNeutralForeground1: {Q(text)},\n");
        }
        if (s.Measure("radius") is { } radius)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  borderRadiusMedium: {Q(radius.ToString())},\n");
        }
        if (s.Fonts("fontFamily") is { } sans)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  fontFamilyBase: {Q(CssValues.FontList(sans))},\n");
        }
        if (s.Fonts("monoFontFamily") is { } mono)
        {
            ts.Append(CultureInfo.InvariantCulture, $"  fontFamilyMonospace: {Q(CssValues.FontList(mono))},\n");
        }
        ts.Append("};\n");
    }

    /// <summary>
    /// Tailwind CSS v3: a <c>theme.extend</c> object for <c>tailwind.config</c>. Each token goes to the key its type and
    /// group fit (colors, borderRadius, spacing, fontSize, fontFamily, fontWeight, boxShadow, transitionDuration,
    /// transitionTimingFunction); dimensions outside radius, spacing and fontSize groups are left out.
    /// </summary>
    public static string Tailwind3(TokenSet tokens, OutputSpec spec)
    {
        var sections = new Dictionary<string, List<(string Key, string Value)>>(StringComparer.Ordinal);
        foreach (var token in spec.Select(tokens))
        {
            var name = spec.Filter.Name(token);
            var (section, rest) = Tailwind3Section(token.Type, name);
            if (section is null)
            {
                continue;
            }

            var key = rest.Count == 0 ? "DEFAULT" : Names.Kebab(rest);
            var value = token.Type switch
            {
                TokenTypes.FontFamily => "[" + string.Join(", ", token.GetFontFamily().Select(Q)) + "]",
                _ => Q(CssValues.Of(token, spec)),
            };
            if (!sections.TryGetValue(section, out var list))
            {
                list = [];
                sections[section] = list;
            }
            if (list.Any(e => e.Key == key))
            {
                throw new DesignTokenException($"'{token.Path}' would be theme.extend.{section}['{key}'] twice. Rename or exclude one.");
            }
            list.Add((key, value));
        }

        var js = Header(spec);
        js.Append("/** @type {import('tailwindcss').Config['theme']} */\nexport default {\n  extend: {\n");
        foreach (var (section, entries) in sections)
        {
            js.Append(CultureInfo.InvariantCulture, $"    {section}: {{\n");
            foreach (var (key, value) in entries)
            {
                js.Append(CultureInfo.InvariantCulture, $"      {Key(key)}: {value},\n");
            }
            js.Append("    },\n");
        }
        js.Append("  },\n};\n");
        return js.ToString();
    }

    private static (string? Section, IReadOnlyList<string> Remainder) Tailwind3Section(string type, IReadOnlyList<string> name)
    {
        IReadOnlyList<string> Strip(params string[] groups) => name.Count > 1 && groups.Contains(name[0]) ? [.. name.Skip(1)] : name;
        var first = name[0];
        return type switch
        {
            TokenTypes.Color => ("colors", Strip("color", "colors")),
            TokenTypes.FontFamily => ("fontFamily", Strip("font", "fonts", "fontFamily")),
            TokenTypes.FontWeight => ("fontWeight", Strip("font", "fontWeight", "fontWeights")),
            TokenTypes.Duration => ("transitionDuration", Strip("motion", "duration", "durations")),
            TokenTypes.CubicBezier => ("transitionTimingFunction", Strip("motion", "ease", "easing")),
            TokenTypes.Shadow => ("boxShadow", Strip("shadow", "shadows", "boxShadow", "elevation")),
            TokenTypes.Dimension when first is "radius" or "radii" or "borderRadius" or "rounded" => ("borderRadius", Strip(first)),
            TokenTypes.Dimension when first is "spacing" or "space" => ("spacing", Strip(first)),
            TokenTypes.Dimension when first is "fontSize" or "fontSizes" => ("fontSize", Strip(first)),
            _ => (null, name),
        };
    }

    private static StringBuilder Header(OutputSpec spec)
    {
        var ts = new StringBuilder();
        foreach (var line in spec.Header)
        {
            ts.Append($"// {line}".TrimEnd()).Append('\n');
        }
        return ts.Append('\n');
    }

    /// <summary>A JavaScript string: single-quoted, or double-quoted when the text has a single quote (font names).</summary>
    internal static string Q(string text)
    {
        var escaped = text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        return text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal)
            ? "\"" + escaped + "\""
            : "'" + escaped.Replace("'", "\\'", StringComparison.Ordinal) + "'";
    }

    /// <summary>An object key: bare when it is an identifier or a number, quoted otherwise.</summary>
    private static string Key(string key) =>
        key.Length > 0 && (key.All(char.IsAsciiDigit) || ((char.IsAsciiLetter(key[0]) || key[0] is '_' or '$') && key.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '$')))
            ? key
            : Q(key);
}
