using System.Globalization;
using System.Text;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>
/// Themes for CSS-first libraries, built from <see cref="ThemeRoles"/>: Bootstrap 5.3 (Sass variables or <c>--bs-*</c>
/// properties), shadcn/ui, daisyUI 5 and Material 3 system properties.
/// </summary>
internal static class CssThemeFormats
{
    // daisyUI's own light and dark values, for the colors the tokens leave out (daisyUI 5 needs every one).
    private static readonly (string Name, string Light, string Dark)[] DaisyDefaults =
    [
        ("secondary", "oklch(65% 0.241 354.308)", "oklch(65% 0.241 354.308)"),
        ("secondary-content", "oklch(94% 0.028 342.258)", "oklch(94% 0.028 342.258)"),
        ("accent", "oklch(77% 0.152 181.912)", "oklch(77% 0.152 181.912)"),
        ("accent-content", "oklch(38% 0.063 188.416)", "oklch(38% 0.063 188.416)"),
        ("neutral", "oklch(14% 0.005 285.823)", "oklch(14% 0.005 285.823)"),
        ("neutral-content", "oklch(92% 0.004 286.32)", "oklch(92% 0.004 286.32)"),
        ("info", "oklch(74% 0.16 232.661)", "oklch(74% 0.16 232.661)"),
        ("info-content", "oklch(29% 0.066 243.157)", "oklch(29% 0.066 243.157)"),
        ("success", "oklch(76% 0.177 163.223)", "oklch(76% 0.177 163.223)"),
        ("success-content", "oklch(37% 0.077 168.94)", "oklch(37% 0.077 168.94)"),
        ("warning", "oklch(82% 0.189 84.429)", "oklch(82% 0.189 84.429)"),
        ("warning-content", "oklch(41% 0.112 45.904)", "oklch(41% 0.112 45.904)"),
        ("error", "oklch(71% 0.194 13.428)", "oklch(71% 0.194 13.428)"),
        ("error-content", "oklch(27% 0.105 12.094)", "oklch(27% 0.105 12.094)"),
    ];

    /// <summary>
    /// Bootstrap 5.3. <c>mode: "scss"</c> (default) writes the Sass variables to import before Bootstrap, so every
    /// component is themed; <c>mode: "css"</c> writes <c>--bs-*</c> properties for a prebuilt bootstrap.css, plus the
    /// primary button's own properties, which Bootstrap compiles from Sass.
    /// </summary>
    public static string Bootstrap(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var mode = spec.Text("mode") ?? "scss";
        return mode switch
        {
            "scss" => BootstrapScss(roles, spec),
            "css" => BootstrapCss(roles, spec),
            _ => throw new DesignTokenException($"Output '{spec.Path}': bootstrap \"mode\" is scss or css."),
        };
    }

    private static string BootstrapScss(ThemeRoles roles, OutputSpec spec)
    {
        var scss = new StringBuilder();
        CssFormat.Comment(scss, spec, "//");
        scss.Append("// Import before Bootstrap: @import \"this-file\"; @import \"bootstrap/scss/bootstrap\";\n\n");
        var light = roles.Light;
        var dark = roles.Dark;
        void Var(string name, string? value)
        {
            if (value is not null)
            {
                scss.Append(CultureInfo.InvariantCulture, $"${name}: {value};\n");
            }
        }

        Var("primary", light.Hex("primary"));
        Var("secondary", light.Hex("secondary"));
        Var("success", light.Hex("success"));
        Var("info", light.Hex("info"));
        Var("warning", light.Hex("warning"));
        Var("danger", light.Hex("danger"));
        Var("body-bg", light.Hex("background"));
        Var("body-color", light.Hex("text"));
        Var("body-secondary-color", light.Hex("textMuted"));
        Var("border-color", light.Hex("border"));
        if (roles.HasDark)
        {
            Var("body-bg-dark", dark.Hex("background"));
            Var("body-color-dark", dark.Hex("text"));
            Var("body-secondary-color-dark", dark.Hex("textMuted"));
            Var("border-color-dark", dark.Hex("border"));
        }
        Var("border-radius", light.Measure("radius")?.ToString());
        Var("font-family-sans-serif", light.Fonts("fontFamily") is { } sans ? CssValues.FontList(sans) : null);
        Var("font-family-monospace", light.Fonts("monoFontFamily") is { } mono ? CssValues.FontList(mono) : null);
        Var("font-size-base", light.Measure("fontSize")?.ToString());
        return scss.ToString();
    }

    private static string BootstrapCss(ThemeRoles roles, OutputSpec spec)
    {
        var css = new StringBuilder();
        CssFormat.Comment(css, spec, null);
        BootstrapScheme(css, ":root,\n[data-bs-theme=light]", roles.Light, withShared: true);
        if (roles.HasDark)
        {
            BootstrapScheme(css, "[data-bs-theme=dark]", roles.Dark, withShared: false);
        }

        // .btn-primary reads its colors from properties Bootstrap fills in from Sass at build time, not from --bs-primary.
        var l = roles.Light;
        var on = l.ContentOf("onPrimary", "primary").ToHex();
        css.Append("\n.btn-primary {\n");
        Prop(css, "--bs-btn-color", on);
        Prop(css, "--bs-btn-bg", l.Primary.ToHex());
        Prop(css, "--bs-btn-border-color", l.Primary.ToHex());
        Prop(css, "--bs-btn-hover-color", on);
        var hover = (l.Color("primaryHover") ?? l.Step(600)).ToHex();
        Prop(css, "--bs-btn-hover-bg", hover);
        Prop(css, "--bs-btn-hover-border-color", hover);
        Prop(css, "--bs-btn-active-color", on);
        var active = (l.Color("primaryActive") ?? l.Step(700)).ToHex();
        Prop(css, "--bs-btn-active-bg", active);
        Prop(css, "--bs-btn-active-border-color", active);
        Prop(css, "--bs-btn-disabled-color", on);
        Prop(css, "--bs-btn-disabled-bg", l.Primary.ToHex());
        Prop(css, "--bs-btn-disabled-border-color", l.Primary.ToHex());
        Prop(css, "--bs-btn-focus-shadow-rgb", Rgb(l.Primary));
        css.Append("}\n");
        return css.ToString();
    }

    private static void BootstrapScheme(StringBuilder css, string selector, ThemeRoles.Scheme scheme, bool withShared)
    {
        css.Append(CultureInfo.InvariantCulture, $"\n{selector} {{\n");
        foreach (var (role, name) in new[] { ("primary", "primary"), ("secondary", "secondary"), ("success", "success"), ("info", "info"), ("warning", "warning"), ("danger", "danger") })
        {
            if (scheme.Color(role) is { } color)
            {
                Prop(css, $"--bs-{name}", color.ToHex());
                Prop(css, $"--bs-{name}-rgb", Rgb(color));
            }
        }
        if (scheme.Color("primary") is { } link)
        {
            Prop(css, "--bs-link-color", link.ToHex());
            Prop(css, "--bs-link-color-rgb", Rgb(link));
            Prop(css, "--bs-link-hover-color", scheme.Step(scheme.IsDark ? 300 : 700).ToHex());
            Prop(css, "--bs-link-hover-color-rgb", Rgb(scheme.Step(scheme.IsDark ? 300 : 700)));
        }
        if (scheme.Color("background") is { } bg)
        {
            Prop(css, "--bs-body-bg", bg.ToHex());
            Prop(css, "--bs-body-bg-rgb", Rgb(bg));
        }
        if (scheme.Color("text") is { } text)
        {
            Prop(css, "--bs-body-color", text.ToHex());
            Prop(css, "--bs-body-color-rgb", Rgb(text));
            Prop(css, "--bs-emphasis-color", text.ToHex());
            Prop(css, "--bs-emphasis-color-rgb", Rgb(text));
        }
        if (scheme.Color("textMuted") is { } muted)
        {
            Prop(css, "--bs-secondary-color", muted.ToHex());
        }
        if (scheme.Color("border") is { } border)
        {
            Prop(css, "--bs-border-color", border.ToHex());
        }
        if (!withShared)
        {
            css.Append("}\n");
            return;
        }
        if (scheme.Measure("radius") is { } radius)
        {
            Prop(css, "--bs-border-radius", radius.ToString());
        }
        if (scheme.Fonts("fontFamily") is { } sans)
        {
            Prop(css, "--bs-font-sans-serif", CssValues.FontList(sans));
            Prop(css, "--bs-body-font-family", "var(--bs-font-sans-serif)");
        }
        if (scheme.Fonts("monoFontFamily") is { } mono)
        {
            Prop(css, "--bs-font-monospace", CssValues.FontList(mono));
        }
        if (scheme.Measure("fontSize") is { } size)
        {
            Prop(css, "--bs-body-font-size", size.ToString());
        }
        css.Append("}\n");
    }

    /// <summary>shadcn/ui's CSS variables for <c>:root</c> and <c>.dark</c>; colors it needs and the tokens lack are mixed from background and text.</summary>
    public static string Shadcn(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var css = new StringBuilder();
        CssFormat.Comment(css, spec, null);
        ShadcnScheme(css, ":root", roles.Light, roles.Light.Measure("radius"));
        ShadcnScheme(css, spec.Text("darkSelector") ?? ".dark", roles.Dark, null);
        return css.ToString();
    }

    private static void ShadcnScheme(StringBuilder css, string selector, ThemeRoles.Scheme s, TokenMeasure? radius)
    {
        var bg = s.Background;
        var text = s.Text;
        var surface = s.Color("surface") ?? bg;
        var subtle = ThemeRoles.Mix(bg, text, 0.06);
        var secondary = s.Color("secondary") ?? subtle;
        css.Append(CultureInfo.InvariantCulture, $"\n{selector} {{\n");
        if (radius is { } r)
        {
            Prop(css, "--radius", r.ToString());
        }
        Prop(css, "--background", bg.ToHex());
        Prop(css, "--foreground", text.ToHex());
        Prop(css, "--card", surface.ToHex());
        Prop(css, "--card-foreground", text.ToHex());
        Prop(css, "--popover", surface.ToHex());
        Prop(css, "--popover-foreground", text.ToHex());
        Prop(css, "--primary", s.Primary.ToHex());
        Prop(css, "--primary-foreground", s.ContentOf("onPrimary", "primary").ToHex());
        Prop(css, "--secondary", secondary.ToHex());
        Prop(css, "--secondary-foreground", (s.Has("secondary") ? ThemeRoles.ContentFor(secondary) : text).ToHex());
        Prop(css, "--muted", subtle.ToHex());
        Prop(css, "--muted-foreground", (s.Color("textMuted") ?? ThemeRoles.Mix(text, bg, 0.45)).ToHex());
        Prop(css, "--accent", subtle.ToHex());
        Prop(css, "--accent-foreground", text.ToHex());
        Prop(css, "--destructive", (s.Color("danger") ?? new TokenColor(220, 38, 38)).ToHex());
        Prop(css, "--border", (s.Color("border") ?? ThemeRoles.Mix(bg, text, 0.12)).ToHex());
        Prop(css, "--input", (s.Color("border") ?? ThemeRoles.Mix(bg, text, 0.15)).ToHex());
        Prop(css, "--ring", s.Primary.ToHex());
        css.Append("}\n");
    }

    /// <summary>daisyUI 5 <c>@plugin "daisyui/theme"</c> blocks, a light theme and (always) its dark twin.</summary>
    public static string DaisyUi(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var name = spec.Text("name") ?? "tokens";
        var css = new StringBuilder();
        CssFormat.Comment(css, spec, null);
        DaisyTheme(css, name, roles.Light, roles.Light.Measure("radius"));
        DaisyTheme(css, name + "-dark", roles.Dark, roles.Dark.Measure("radius"));
        return css.ToString();
    }

    private static void DaisyTheme(StringBuilder css, string name, ThemeRoles.Scheme s, TokenMeasure? radius)
    {
        var bg = s.Background;
        var text = s.Text;
        css.Append("\n@plugin \"daisyui/theme\" {\n");
        Prop(css, "name", $"\"{name}\"");
        Prop(css, "default", s.IsDark ? "false" : "true");
        Prop(css, "prefersdark", s.IsDark ? "true" : "false");
        Prop(css, "color-scheme", s.IsDark ? "dark" : "light");
        Prop(css, "--color-base-100", bg.ToHex());
        Prop(css, "--color-base-200", ThemeRoles.Mix(bg, text, 0.04).ToHex());
        Prop(css, "--color-base-300", ThemeRoles.Mix(bg, text, 0.09).ToHex());
        Prop(css, "--color-base-content", text.ToHex());
        Prop(css, "--color-primary", s.Primary.ToHex());
        Prop(css, "--color-primary-content", s.ContentOf("onPrimary", "primary").ToHex());
        foreach (var (role, daisy) in new[] { ("secondary", "secondary"), ("info", "info"), ("success", "success"), ("warning", "warning"), ("danger", "error") })
        {
            if (s.Color(role) is { } color)
            {
                Prop(css, $"--color-{daisy}", color.ToHex());
                Prop(css, $"--color-{daisy}-content", ThemeRoles.ContentFor(color).ToHex());
            }
            else
            {
                Prop(css, $"--color-{daisy}", Daisy(daisy, s.IsDark));
                Prop(css, $"--color-{daisy}-content", Daisy(daisy + "-content", s.IsDark));
            }
        }
        foreach (var other in new[] { "accent", "accent-content", "neutral", "neutral-content" })
        {
            Prop(css, $"--color-{other}", Daisy(other, s.IsDark));
        }
        Prop(css, "--radius-selector", radius?.ToString() ?? "0.5rem");
        Prop(css, "--radius-field", radius?.ToString() ?? "0.25rem");
        Prop(css, "--radius-box", radius?.ToString() ?? "0.5rem");
        Prop(css, "--size-selector", "0.25rem");
        Prop(css, "--size-field", "0.25rem");
        Prop(css, "--border", "1px");
        Prop(css, "--depth", "1");
        Prop(css, "--noise", "0");
        css.Append("}\n");
    }

    private static string Daisy(string name, bool dark)
    {
        var entry = DaisyDefaults.First(d => d.Name == name);
        return dark ? entry.Dark : entry.Light;
    }

    /// <summary>
    /// Material 3 system properties: <c>--md-sys-*</c> for Material Web (<c>prefix: "md"</c>, default) or
    /// <c>--mat-sys-*</c> for Angular Material (<c>prefix: "mat"</c>). Containers come from the primary ramp, not
    /// Material's HCT tonal palettes, so they are close to but not the same as Material's own generator.
    /// </summary>
    public static string Material3(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var prefix = spec.Text("prefix") ?? "md";
        var (color, corner) = prefix switch
        {
            "md" => ("--md-sys-color-", "--md-sys-shape-corner-medium"),
            "mat" => ("--mat-sys-", "--mat-sys-corner-medium"),
            _ => throw new DesignTokenException($"Output '{spec.Path}': material3 \"prefix\" is md (Material Web) or mat (Angular Material)."),
        };
        var css = new StringBuilder();
        CssFormat.Comment(css, spec, null);
        MaterialScheme(css, spec.Text("selector") ?? ":root", roles.Light, color, corner, prefix, shared: true);
        MaterialScheme(css, spec.Text("darkSelector") ?? ".dark", roles.Dark, color, corner, prefix, shared: false);
        return css.ToString();
    }

    private static void MaterialScheme(StringBuilder css, string selector, ThemeRoles.Scheme s, string color, string corner, string prefix, bool shared)
    {
        var bg = s.Background;
        var text = s.Text;
        var surface = s.Color("surface") ?? bg;
        var dark = s.IsDark;
        css.Append(CultureInfo.InvariantCulture, $"\n{selector} {{\n");
        Prop(css, color + "primary", s.Primary.ToHex());
        Prop(css, color + "on-primary", s.ContentOf("onPrimary", "primary").ToHex());
        Prop(css, color + "primary-container", s.Step(dark ? 800 : 100).ToHex());
        Prop(css, color + "on-primary-container", s.Step(dark ? 100 : 900).ToHex());
        if (s.Color("secondary") is { } secondary)
        {
            Prop(css, color + "secondary", secondary.ToHex());
            Prop(css, color + "on-secondary", ThemeRoles.ContentFor(secondary).ToHex());
        }
        if (s.Color("danger") is { } error)
        {
            Prop(css, color + "error", error.ToHex());
            Prop(css, color + "on-error", ThemeRoles.ContentFor(error).ToHex());
        }
        Prop(css, color + "background", bg.ToHex());
        Prop(css, color + "on-background", text.ToHex());
        Prop(css, color + "surface", surface.ToHex());
        Prop(css, color + "on-surface", text.ToHex());
        Prop(css, color + "surface-variant", ThemeRoles.Mix(surface, text, 0.08).ToHex());
        Prop(css, color + "on-surface-variant", (s.Color("textMuted") ?? ThemeRoles.Mix(text, bg, 0.3)).ToHex());
        Prop(css, color + "outline", (s.Color("border") ?? ThemeRoles.Mix(bg, text, 0.45)).ToHex());
        Prop(css, color + "outline-variant", ThemeRoles.Mix(bg, text, 0.15).ToHex());
        if (shared && s.Measure("radius") is { } radius)
        {
            Prop(css, corner, radius.ToString());
        }
        if (shared && prefix == "md" && s.Fonts("fontFamily") is { } sans)
        {
            Prop(css, "--md-ref-typeface-plain", CssValues.FontList(sans));
            Prop(css, "--md-ref-typeface-brand", CssValues.FontList(sans));
        }
        css.Append("}\n");
    }

    private static string Rgb(TokenColor c) => string.Create(CultureInfo.InvariantCulture, $"{c.R}, {c.G}, {c.B}");

    private static void Prop(StringBuilder css, string name, string value) => css.Append(CultureInfo.InvariantCulture, $"  {name}: {value};\n");
}
