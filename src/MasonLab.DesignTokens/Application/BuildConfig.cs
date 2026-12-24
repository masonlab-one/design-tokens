using System.Text.Json;
using MasonLab.DesignTokens.Application.Formats;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application;

/// <summary>Reads <c>design-tokens.json</c>: the token files and the outputs to generate from them.</summary>
internal static class BuildConfig
{
    private static readonly string[] Common = ["format", "path", "include", "exclude", "strip"];

    private static readonly string[] Theme = ["roles", "darkPrefix"];
    private static readonly string[] CSharp = ["namespace", "className", "accessibility"];

    /// <summary>Every output format: what it writes, its file name under <c>generate</c>, and its options.</summary>
    public static readonly IReadOnlyList<FormatInfo> All =
    [
        new("css", "Tokens", "CSS custom properties, with optional :root and .dark blocks", "tokens.css", CssFormat.Css, ["selector", "blocks", "prefix", "useVariables"]),
        new("scss", "Tokens", "SCSS variables", "_tokens.scss", CssFormat.Scss, ["prefix"]),
        new("tailwind", "Tokens", "Tailwind CSS v4 @theme block", "tailwind.theme.css", CssFormat.Tailwind, ["selector", "blocks", "prefix", "useVariables"]),
        new("tailwind3", "Tokens", "Tailwind CSS v3 theme.extend object for tailwind.config", "tailwind.theme.js", ScriptThemeFormats.Tailwind3, []),
        new("typescript", "Tokens", "TypeScript `as const` object", "tokens.ts", TypeScriptFormat.Render, ["name"]),
        new("json", "Tokens", "Resolved DTCG JSON (aliases and ramps written out)", "tokens.resolved.json", PlatformFormats.Json, []),
        new("csharp", "Tokens", "C# static class of constants", "DesignTokens.cs", CSharpFormat.Render, [.. CSharp, "childNames"]),
        new("xaml", "Tokens", "XAML ResourceDictionary for .NET MAUI, WPF, WinUI or Avalonia", "Tokens.xaml", DotnetThemeFormats.Xaml, ["flavor"]),
        new("dart", "Tokens", "Dart class for Flutter", "design_tokens.dart", DartFormat.Render, ["className", "remPixels"]),
        new("android", "Tokens", "Android colors.xml resources", "colors.xml", PlatformFormats.Android, []),
        new("ios-colorset", "Tokens", "iOS asset-catalog color set (one token; config only)", "Contents.json", PlatformFormats.IosColorSet, ["token"]),
        new("bootstrap", "Theme", "Bootstrap 5.3 Sass variables (or --bs-* CSS with mode: css)", "_bootstrap-theme.scss", CssThemeFormats.Bootstrap, [.. Theme, "mode"]),
        new("shadcn", "Theme", "shadcn/ui CSS variables for :root and .dark", "shadcn-theme.css", CssThemeFormats.Shadcn, [.. Theme, "darkSelector"]),
        new("daisyui", "Theme", "daisyUI 5 light and dark @plugin \"daisyui/theme\" blocks", "daisyui-theme.css", CssThemeFormats.DaisyUi, [.. Theme, "name"]),
        new("material3", "Theme", "Material 3 system properties (Material Web --md-sys-* or Angular Material --mat-sys-*)", "material-theme.css", CssThemeFormats.Material3, [.. Theme, "prefix", "selector", "darkSelector"]),
        new("mui", "Theme", "MUI createTheme with light and dark color schemes", "mui-theme.ts", ScriptThemeFormats.Mui, [.. Theme, "name"]),
        new("antd", "Theme", "Ant Design light and dark ThemeConfig", "antd-theme.ts", ScriptThemeFormats.Antd, Theme),
        new("chakra", "Theme", "Chakra UI v3 system with a brand color palette", "chakra-system.ts", ScriptThemeFormats.Chakra, [.. Theme, "name", "palette"]),
        new("primeuix", "Theme", "PrimeNG / PrimeVue / PrimeReact preset (definePreset)", "prime-preset.ts", ScriptThemeFormats.PrimeUix, [.. Theme, "name", "preset", "module", "surface", "chartSeries", "presetExtend"]),
        new("vuetify", "Theme", "Vuetify light and dark ThemeDefinition", "vuetify-themes.ts", ScriptThemeFormats.Vuetify, Theme),
        new("fluent-react", "Theme", "Fluent UI React v9 BrandVariants and light/dark themes", "fluent-theme.ts", ScriptThemeFormats.FluentReact, [.. Theme, "module"]),
        new("fluent-blazor", "Theme", "Fluent UI Blazor ThemeSettings (light and dark)", "FluentAppTheme.cs", DotnetThemeFormats.FluentBlazor, [.. Theme, .. CSharp, "exact", "hueTorsion", "vibrancy"]),
        new("mudblazor", "Theme", "MudBlazor MudTheme with light and dark palettes", "MudAppTheme.cs", DotnetThemeFormats.MudBlazor, [.. Theme, .. CSharp]),
    ];

    public static readonly IReadOnlyDictionary<string, FormatInfo> Formats = All.ToDictionary(f => f.Name, StringComparer.Ordinal);

    private static readonly JsonDocumentOptions Lenient = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    public static (IReadOnlyList<string> TokenFiles, IReadOnlyList<OutputSpec> Outputs) Read(string json, string configName)
    {
        using var document = Parse(json, configName);
        var root = document.RootElement;
        var unknown = root.EnumerateObject().FirstOrDefault(p => p.Name is not ("$schema" or "tokens" or "header" or "outputs"));
        if (unknown.Value.ValueKind != JsonValueKind.Undefined)
        {
            throw new DesignTokenException($"{configName}: unknown setting \"{unknown.Name}\" (expected tokens, header, outputs).");
        }

        var tokens = root.TryGetProperty("tokens", out var t)
            ? t.ValueKind switch
            {
                JsonValueKind.String => [t.GetString()!],
                JsonValueKind.Array => t.EnumerateArray().Select(e => e.GetString() ?? throw new DesignTokenException($"{configName}: \"tokens\" lists file names.")).ToList(),
                _ => throw new DesignTokenException($"{configName}: \"tokens\" is a file name or a list of them."),
            }
            : (IReadOnlyList<string>)["tokens.json"];
        IReadOnlyList<string> header = root.TryGetProperty("header", out var h) && h.ValueKind == JsonValueKind.String
            ? h.GetString()!.Split('\n')
            : [$"Generated by MasonLab.DesignTokens from {string.Join(", ", tokens)}. Do not edit:", "change the tokens and run `design-tokens build`."];

        if (!root.TryGetProperty("outputs", out var outputs) || outputs.ValueKind != JsonValueKind.Array || outputs.GetArrayLength() == 0)
        {
            throw new DesignTokenException($"{configName}: \"outputs\" must list at least one output.");
        }

        var specs = new List<OutputSpec>();
        foreach (var output in outputs.EnumerateArray())
        {
            var format = Field(output, "format", configName);
            var path = Field(output, "path", configName);
            if (!Formats.TryGetValue(format, out var entry))
            {
                throw new DesignTokenException($"{configName}: output '{path}' has format '{format}'; formats are {string.Join(", ", Formats.Keys)}.");
            }
            var option = output.EnumerateObject().FirstOrDefault(o => !Common.Contains(o.Name) && !entry.Options.Contains(o.Name));
            if (option.Value.ValueKind != JsonValueKind.Undefined)
            {
                throw new DesignTokenException(
                    $"{configName}: output '{path}' has unknown option \"{option.Name}\" for {format} (options: {string.Join(", ", Common.Concat(entry.Options))}).");
            }
            if (specs.Any(s => string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DesignTokenException($"{configName}: two outputs write '{path}'.");
            }

            specs.Add(new OutputSpec(format, path, output.Clone(), Filter(output, $"{configName}: output '{path}'"), header));
        }

        return (tokens, specs);
    }

    /// <summary>The <c>design-tokens.json</c> for <see cref="TokenBuild.Generate"/>: each format at its default file name.</summary>
    public static string Create(IReadOnlyList<string> tokenFiles, IEnumerable<string> formats, string outputFolder, IReadOnlyDictionary<string, string> roles, bool hasDark)
    {
        var unknownRole = roles.Keys.FirstOrDefault(r => !ThemeRoles.All.Any(role => role.Name == r));
        if (unknownRole is not null)
        {
            throw new DesignTokenException($"Unknown role \"{unknownRole}\" (roles: {string.Join(", ", ThemeRoles.All.Select(r => r.Name))}).");
        }

        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteString("$schema", "https://raw.githubusercontent.com/masonlab-one/design-tokens/main/schema/design-tokens.schema.json");
            json.WriteStartArray("tokens");
            foreach (var file in tokenFiles)
            {
                json.WriteStringValue(file.Replace('\\', '/'));
            }
            json.WriteEndArray();
            json.WriteStartArray("outputs");
            foreach (var name in formats.Distinct(StringComparer.Ordinal))
            {
                if (!Formats.TryGetValue(name, out var format))
                {
                    throw new DesignTokenException($"Unknown format '{name}'; formats are {string.Join(", ", Formats.Keys)}.");
                }
                if (name == "ios-colorset")
                {
                    throw new DesignTokenException("ios-colorset writes one token's color set; add it to design-tokens.json with \"token\" instead.");
                }

                json.WriteStartObject();
                json.WriteString("format", name);
                json.WriteString("path", Path.Combine(outputFolder, format.DefaultFile).Replace('\\', '/'));
                if (format.Kind == "Theme")
                {
                    if (roles.Count > 0)
                    {
                        json.WriteStartObject("roles");
                        foreach (var (role, path) in roles)
                        {
                            json.WriteString(role, path);
                        }
                        json.WriteEndObject();
                    }
                }
                else if (name == "css" && hasDark)
                {
                    json.WriteBoolean("useVariables", true);
                    json.WriteStartArray("blocks");
                    json.WriteStartObject();
                    json.WriteString("selector", ":root");
                    json.WriteString("exclude", "dark");
                    json.WriteEndObject();
                    json.WriteStartObject();
                    json.WriteString("selector", ".dark");
                    json.WriteString("include", "dark");
                    json.WriteString("strip", "dark");
                    json.WriteEndObject();
                    json.WriteEndArray();
                }
                else if (hasDark)
                {
                    json.WriteString("exclude", "dark");
                }
                if (name == "csharp")
                {
                    json.WriteString("namespace", "DesignTokens");
                }
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    public static TokenFilter Filter(JsonElement element, string where)
    {
        IReadOnlyList<string> List(string name)
        {
            if (!element.TryGetProperty(name, out var value))
            {
                return [];
            }
            if (value.ValueKind == JsonValueKind.String)
            {
                return [value.GetString()!];
            }

            return value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String)
                ? [.. value.EnumerateArray().Select(e => e.GetString()!)]
                : throw new DesignTokenException($"{where}: \"{name}\" is a path pattern or a list of them.");
        }

        var strip = element.TryGetProperty("strip", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString()!.Split('.') : [];
        return new TokenFilter([.. List("include").Select(p => new PathPattern(p))], [.. List("exclude").Select(p => new PathPattern(p))], strip);
    }

    private static string Field(JsonElement output, string name, string configName) =>
        output.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && value.GetString()!.Length > 0
            ? value.GetString()!
            : throw new DesignTokenException($"{configName}: every output needs \"{name}\".");

    private static JsonDocument Parse(string json, string configName)
    {
        try
        {
            var document = JsonDocument.Parse(json, Lenient);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document
                : throw new DesignTokenException($"{configName} must be a JSON object.");
        }
        catch (JsonException ex)
        {
            throw new DesignTokenException($"{configName} is not valid JSON: {ex.Message}", ex);
        }
    }
}
