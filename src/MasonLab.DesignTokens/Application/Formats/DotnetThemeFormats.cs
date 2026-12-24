using System.Globalization;
using System.Text;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>
/// .NET UI themes: a MudBlazor <c>MudTheme</c>, Fluent UI Blazor <c>ThemeSettings</c> (both from
/// <see cref="ThemeRoles"/>), and a XAML <c>ResourceDictionary</c> of every selected token for .NET MAUI, WPF, WinUI and
/// Avalonia.
/// </summary>
internal static class DotnetThemeFormats
{
    /// <summary>MudBlazor 7+: a static <c>MudTheme</c> with light and dark palettes, radius and the default typography.</summary>
    public static string MudBlazor(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var (cs, access, className) = Start(spec, "using MudBlazor;", "MudAppTheme");
        cs.Append(CultureInfo.InvariantCulture, $"/// <summary>The MudBlazor theme: <c>&lt;MudThemeProvider Theme=\"{className}.Theme\" /&gt;</c>.</summary>\n");
        cs.Append(CultureInfo.InvariantCulture, $"{access} static class {className}\n{{\n");
        cs.Append("    /// <summary>The theme.</summary>\n");
        cs.Append("    public static MudTheme Theme { get; } = new()\n    {\n");
        MudPalette(cs, "PaletteLight", roles.Light);
        MudPalette(cs, "PaletteDark", roles.Dark);
        var l = roles.Light;
        if (l.Measure("radius") is { } radius)
        {
            cs.Append(CultureInfo.InvariantCulture, $"        LayoutProperties = new LayoutProperties {{ DefaultBorderRadius = {S(radius.ToString())} }},\n");
        }
        if (l.Fonts("fontFamily") is not null || l.Measure("fontSize") is not null)
        {
            var parts = new List<string>();
            if (l.Fonts("fontFamily") is { } sans)
            {
                parts.Add($"FontFamily = [{string.Join(", ", sans.Select(S))}]");
            }
            if (l.Measure("fontSize") is { } size)
            {
                parts.Add($"FontSize = {S(size.ToString())}");
            }
            cs.Append(CultureInfo.InvariantCulture, $"        Typography = new Typography {{ Default = new DefaultTypography {{ {string.Join(", ", parts)} }} }},\n");
        }
        cs.Append("    };\n}\n");
        return cs.ToString();
    }

    private static void MudPalette(StringBuilder cs, string property, ThemeRoles.Scheme s)
    {
        cs.Append(CultureInfo.InvariantCulture, $"        {property} = new {property}\n        {{\n");
        void Set(string name, string? hex)
        {
            if (hex is not null)
            {
                cs.Append(CultureInfo.InvariantCulture, $"            {name} = {S(hex)},\n");
            }
        }

        Set("Primary", s.Primary.ToHex());
        Set("PrimaryContrastText", s.ContentOf("onPrimary", "primary").ToHex());
        Set("PrimaryDarken", s.Hex("primaryHover"));
        Set("Secondary", s.Hex("secondary"));
        Set("Success", s.Hex("success"));
        Set("Warning", s.Hex("warning"));
        Set("Error", s.Hex("danger"));
        Set("Info", s.Hex("info"));
        Set("Background", s.Hex("background"));
        Set("Surface", s.Hex("surface"));
        Set("TextPrimary", s.Hex("text"));
        Set("TextSecondary", s.Hex("textMuted"));
        Set("LinesDefault", s.Hex("border"));
        Set("Divider", s.Hex("border"));
        cs.Append("        },\n");
    }

    /// <summary>
    /// Fluent UI Blazor 5: light and dark <c>ThemeSettings</c> for <c>IThemeService.SetThemeAsync</c>. Fluent derives the
    /// whole theme from the brand color, so only the primary role is used.
    /// </summary>
    public static string FluentBlazor(TokenSet tokens, OutputSpec spec)
    {
        var roles = ThemeRoles.Resolve(tokens, spec);
        var exact = !spec.Options.TryGetProperty("exact", out _) || spec.Flag("exact");
        var hue = spec.Number("hueTorsion", 0);
        var vibrancy = spec.Number("vibrancy", 0);
        var (cs, access, className) = Start(spec, "using Microsoft.FluentUI.AspNetCore.Components;", "FluentAppTheme");
        cs.Append(CultureInfo.InvariantCulture, $"/// <summary>Fluent UI themes: <c>await themeService.SetThemeAsync({className}.Light);</c></summary>\n");
        cs.Append(CultureInfo.InvariantCulture, $"{access} static class {className}\n{{\n");
        string Settings(TokenColor color, string mode) => string.Create(CultureInfo.InvariantCulture,
            $"new({S(color.WithoutAlpha().ToHex())}, {CssValues.Number(hue)}, {CssValues.Number(vibrancy)}, ThemeMode.{mode}, {(exact ? "true" : "false")})");
        cs.Append("    /// <summary>The light theme.</summary>\n");
        cs.Append(CultureInfo.InvariantCulture, $"    public static ThemeSettings Light {{ get; }} = {Settings(roles.Light.Primary, "Light")};\n\n");
        cs.Append("    /// <summary>The dark theme.</summary>\n");
        cs.Append(CultureInfo.InvariantCulture, $"    public static ThemeSettings Dark {{ get; }} = {Settings(roles.Dark.Primary, "Dark")};\n}}\n");
        return cs.ToString();
    }

    /// <summary>
    /// A XAML <c>ResourceDictionary</c>: colors as <c>Color</c> plus a <c>SolidColorBrush</c>, radius groups as
    /// <c>CornerRadius</c>, other dimensions as doubles (rem at 16), font families and numbers. <c>flavor</c> is maui,
    /// wpf, winui or avalonia. Token types XAML has no resource for (durations, shadows, ...) are left out.
    /// </summary>
    public static string Xaml(TokenSet tokens, OutputSpec spec)
    {
        var flavor = spec.Text("flavor") ?? "maui";
        var (root, doubleTag) = flavor switch
        {
            "maui" => ("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\"\n                    xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\">", "x:Double"),
            "wpf" => ("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\n                    xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"\n                    xmlns:sys=\"clr-namespace:System;assembly=mscorlib\">", "sys:Double"),
            "winui" => ("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\n                    xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">", "x:Double"),
            "avalonia" => ("<ResourceDictionary xmlns=\"https://github.com/avaloniaui\"\n                    xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">", "x:Double"),
            _ => throw new DesignTokenException($"Output '{spec.Path}': xaml \"flavor\" is maui, wpf, winui or avalonia."),
        };

        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<!--\n");
        foreach (var line in spec.Header)
        {
            xml.Append(("  " + line.Replace("--", "- -", StringComparison.Ordinal)).TrimEnd()).Append('\n');
        }
        xml.Append("-->\n").Append(root).Append('\n');
        var used = new Dictionary<string, string>(StringComparer.Ordinal);
        void Claim(string key, string path)
        {
            if (!used.TryAdd(key, path))
            {
                throw new DesignTokenException($"'{path}' and '{used[key]}' would both be the resource {key}. Rename or exclude one.");
            }
        }

        foreach (var token in spec.Select(tokens))
        {
            var name = spec.Filter.Name(token);
            var key = Names.Pascal(name);
            switch (token.Type)
            {
                case TokenTypes.Color:
                    Claim(key, token.Path);
                    Claim(key + "Brush", token.Path);
                    xml.Append(CultureInfo.InvariantCulture, $"    <Color x:Key=\"{key}\">{Argb(token.GetColor())}</Color>\n");
                    xml.Append(CultureInfo.InvariantCulture, $"    <SolidColorBrush x:Key=\"{key}Brush\" Color=\"{{StaticResource {key}}}\" />\n");
                    break;
                case TokenTypes.Dimension:
                    Claim(key, token.Path);
                    var px = ThemeRoles.Px(token.GetDimension());
                    xml.Append(name[0] is "radius" or "radii" or "borderRadius" or "rounded" && flavor != "maui"
                        ? $"    <CornerRadius x:Key=\"{key}\">{px}</CornerRadius>\n"
                        : $"    <{doubleTag} x:Key=\"{key}\">{px}</{doubleTag}>\n");
                    break;
                case TokenTypes.Number:
                case TokenTypes.FontWeight:
                    Claim(key, token.Path);
                    var number = CssValues.Number(token.Type == TokenTypes.Number ? token.GetNumber() : token.GetFontWeight());
                    xml.Append(CultureInfo.InvariantCulture, $"    <{doubleTag} x:Key=\"{key}\">{number}</{doubleTag}>\n");
                    break;
                case TokenTypes.FontFamily:
                    Claim(key, token.Path);
                    var families = token.GetFontFamily();
                    // MAUI resolves one registered font alias; the desktop frameworks take a fallback list.
                    xml.Append(flavor == "maui"
                        ? $"    <x:String x:Key=\"{key}\">{Escape(families[0])}</x:String>\n"
                        : $"    <FontFamily x:Key=\"{key}\">{Escape(string.Join(", ", families))}</FontFamily>\n");
                    break;
            }
        }
        xml.Append("</ResourceDictionary>\n");
        return xml.ToString();
    }

    private static string Argb(TokenColor c) => c.IsOpaque
        ? string.Create(CultureInfo.InvariantCulture, $"#{c.R:X2}{c.G:X2}{c.B:X2}")
        : string.Create(CultureInfo.InvariantCulture, $"#{(int)Math.Round(c.Alpha * 255):X2}{c.R:X2}{c.G:X2}{c.B:X2}");

    private static string Escape(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);

    private static (StringBuilder Cs, string Access, string ClassName) Start(OutputSpec spec, string usingLine, string defaultClass)
    {
        var ns = spec.Text("namespace") ?? "DesignTokens";
        var className = spec.Text("className") ?? defaultClass;
        var access = spec.Text("accessibility") ?? "public";
        if (access is not ("public" or "internal"))
        {
            throw new DesignTokenException($"Output '{spec.Path}': \"accessibility\" is public or internal.");
        }

        var cs = new StringBuilder("// <auto-generated>\n");
        foreach (var line in spec.Header)
        {
            cs.Append($"// {line}".TrimEnd()).Append('\n');
        }
        cs.Append("// </auto-generated>\n\n");
        cs.Append(usingLine).Append("\n\n");
        cs.Append(CultureInfo.InvariantCulture, $"namespace {ns};\n\n");
        return (cs, access, className);
    }

    /// <summary>A C# string literal.</summary>
    private static string S(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
