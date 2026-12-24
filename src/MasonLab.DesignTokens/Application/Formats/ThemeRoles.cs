using System.Globalization;
using System.Text.Json;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>
/// The semantic roles a UI library's theme is made of (primary, danger, surface, text, radius, ...), read from the tokens
/// by convention or by an explicit <c>roles</c> map, for a light and a dark scheme.
/// </summary>
/// <remarks>
/// The dark scheme reads the same paths under a prefix (<c>dark</c> by default): <c>dark.color.surface</c> overrides
/// <c>color.surface</c>; a role with no dark token keeps its light value.
/// </remarks>
internal sealed class ThemeRoles
{
    /// <summary>A role, the token type it needs, and the paths tried in order when the configuration does not name one.</summary>
    internal sealed record Role(string Name, string Type, string Description, params string[] Candidates);

    public static readonly IReadOnlyList<Role> All =
    [
        new("primary", TokenTypes.Color, "The brand or accent color.", "color.primary", "color.brand", "color.accent"),
        new("onPrimary", TokenTypes.Color, "Text on primary fills.", "color.onPrimary", "color.onBrand", "color.primaryForeground", "color.primaryContrast"),
        new("primaryHover", TokenTypes.Color, "Primary fills on hover.", "color.primaryHover", "color.primary.hover", "color.brandHover"),
        new("primaryActive", TokenTypes.Color, "Primary fills while pressed.", "color.primaryActive", "color.primary.active", "color.primaryPressed", "color.brandActive"),
        new("secondary", TokenTypes.Color, "The second accent.", "color.secondary"),
        new("success", TokenTypes.Color, "Positive status.", "color.success", "color.positive"),
        new("warning", TokenTypes.Color, "Caution status.", "color.warning", "color.caution"),
        new("danger", TokenTypes.Color, "Errors and destructive actions.", "color.danger", "color.error", "color.destructive", "color.negative"),
        new("info", TokenTypes.Color, "Neutral information status.", "color.info"),
        new("background", TokenTypes.Color, "The page background.", "color.background", "color.surface"),
        new("surface", TokenTypes.Color, "Cards, menus and dialogs.", "color.surface", "color.background"),
        new("text", TokenTypes.Color, "Body text.", "color.text", "color.foreground", "color.onSurface"),
        new("textMuted", TokenTypes.Color, "Secondary text.", "color.textMuted", "color.mutedForeground", "color.textSecondary"),
        new("border", TokenTypes.Color, "Borders and dividers.", "color.border", "color.outline", "color.divider"),
        new("radius", TokenTypes.Dimension, "The default corner radius.", "radius.md", "radius.base", "radius.default", "radius", "borderRadius.md", "borderRadius.base"),
        new("fontFamily", TokenTypes.FontFamily, "The body font stack.", "font.sans", "font.body", "font.base", "fontFamily.sans", "fontFamily.body", "fontFamily.base"),
        new("monoFontFamily", TokenTypes.FontFamily, "The code font stack.", "font.mono", "font.code", "fontFamily.mono", "fontFamily.code"),
        new("fontSize", TokenTypes.Dimension, "The body font size.", "fontSize.base", "fontSize.md", "font.size.base", "font.size.md"),
    ];

    private static readonly HashSet<string> Neutral = new(StringComparer.Ordinal) { "background", "surface", "text", "textMuted", "border" };

    // States picked for one scheme; the dark scheme works out its own rather than reuse the light picks.
    private static readonly HashSet<string> PerScheme = new(StringComparer.Ordinal) { "primaryHover", "primaryActive" };

    private static readonly TokenColor White = new(255, 255, 255);
    private static readonly TokenColor Black = new(0, 0, 0);

    private readonly HashSet<string> _ownDark;

    private ThemeRoles(Scheme light, Scheme dark, HashSet<string> ownDark)
    {
        Light = light;
        Dark = dark;
        _ownDark = ownDark;
    }

    public Scheme Light { get; }

    public Scheme Dark { get; }

    /// <summary>Whether any role has a dark token of its own (under the dark prefix or in <c>roles.dark</c>).</summary>
    public bool HasDark => _ownDark.Count > 0;

    /// <summary>Whether <paramref name="role"/> has a dark token of its own rather than the light one carried over.</summary>
    public bool HasOwnDark(string role) => _ownDark.Contains(role);

    /// <summary>
    /// The roles for an output: <c>roles.light</c> / <c>roles.dark</c> for one scheme, then <c>roles</c>, then the
    /// conventional paths. A dark role without its own mapping is the light path's twin under the dark prefix.
    /// </summary>
    public static ThemeRoles Resolve(TokenSet tokens, OutputSpec spec)
    {
        var mapped = new Dictionary<string, string>(StringComparer.Ordinal);
        var lightMapped = new Dictionary<string, string>(StringComparer.Ordinal);
        var darkMapped = new Dictionary<string, string>(StringComparer.Ordinal);
        if (spec.Options.TryGetProperty("roles", out var roles))
        {
            if (roles.ValueKind != JsonValueKind.Object)
            {
                throw new DesignTokenException($"Output '{spec.Path}': \"roles\" maps role names to token paths, like {{ \"primary\": \"color.button\" }}.");
            }
            foreach (var entry in roles.EnumerateObject())
            {
                if (entry.Name is "light" or "dark")
                {
                    if (entry.Value.ValueKind != JsonValueKind.Object)
                    {
                        throw new DesignTokenException($"Output '{spec.Path}': \"roles.{entry.Name}\" maps role names to token paths for the {entry.Name} scheme.");
                    }
                    foreach (var scheme in entry.Value.EnumerateObject())
                    {
                        Map(entry.Name == "light" ? lightMapped : darkMapped, scheme, $"roles.{entry.Name}.");
                    }
                    continue;
                }
                Map(mapped, entry, "");
            }
        }

        void Map(Dictionary<string, string> into, JsonProperty entry, string where)
        {
            if (!All.Any(r => r.Name == entry.Name))
            {
                throw new DesignTokenException($"Output '{spec.Path}': unknown role \"{where}{entry.Name}\" (roles: {string.Join(", ", All.Select(r => r.Name))}).");
            }
            into[entry.Name] = entry.Value.ValueKind == JsonValueKind.String
                ? entry.Value.GetString()!.Trim('{', '}')
                : throw new DesignTokenException($"Output '{spec.Path}': role \"{where}{entry.Name}\" must name a token path.");
        }

        DesignToken? Named(Role role, string path, string where)
        {
            var token = tokens.TryGet(path, out var t) ? t
                : throw new DesignTokenException($"Output '{spec.Path}': role \"{where}{role.Name}\" names '{path}', which is not a token.");
            return token.Type == role.Type ? token
                : throw new DesignTokenException($"Output '{spec.Path}': role \"{where}{role.Name}\" needs a {role.Type} token; '{token.Path}' is a {token.Type}.");
        }

        var prefix = spec.Text("darkPrefix") ?? "dark";
        var light = new Dictionary<string, DesignToken>(StringComparer.Ordinal);
        var dark = new Dictionary<string, DesignToken>(StringComparer.Ordinal);
        var ownDark = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in All)
        {
            var lightPath = lightMapped.GetValueOrDefault(role.Name);
            var path = mapped.GetValueOrDefault(role.Name);
            string[] candidates = (lightPath ?? path) is { } chosen ? [chosen] : role.Candidates;
            DesignToken? found;
            if (lightPath is not null)
            {
                found = Named(role, lightPath, "light.");
            }
            else if (path is not null)
            {
                found = Named(role, path, string.Empty);
            }
            else
            {
                found = candidates.Select(p => tokens.TryGet(p, out var t) ? t : null).FirstOrDefault(t => t is not null);
                if (found is not null && found.Type != role.Type)
                {
                    throw new DesignTokenException($"Output '{spec.Path}': role \"{role.Name}\" needs a {role.Type} token; '{found.Path}' is a {found.Type}.");
                }
            }

            DesignToken? darkToken;
            if (darkMapped.TryGetValue(role.Name, out var darkPath))
            {
                darkToken = Named(role, darkPath, "dark.");
            }
            else if (found is null)
            {
                darkToken = null;
            }
            else
            {
                darkToken = candidates.Select(p => tokens.TryGet($"{prefix}.{p}", out var t) ? t : null).FirstOrDefault(t => t is not null);
                darkToken = darkToken?.Type == role.Type ? darkToken : null;
            }

            if (found is not null)
            {
                light[role.Name] = found;
            }
            if (darkToken is not null)
            {
                dark[role.Name] = darkToken;
                ownDark.Add(role.Name);
            }
            else if (found is not null && !Neutral.Contains(role.Name) && !PerScheme.Contains(role.Name))
            {
                // Brand and status colors carry over to the dark scheme; light neutrals would make it light again.
                dark[role.Name] = found;
            }
        }

        if (!light.TryGetValue("primary", out var lightPrimary))
        {
            throw new DesignTokenException(
                $"Output '{spec.Path}': {spec.Format} needs a primary color. Name a token color.primary or color.brand, or map one: \"roles\": {{ \"primary\": \"<path>\" }}.");
        }
        if (!dark.ContainsKey("primary"))
        {
            dark["primary"] = lightPrimary;
        }

        return new ThemeRoles(new Scheme(tokens, light, isDark: false), new Scheme(tokens, dark, isDark: true), ownDark);
    }

    /// <summary>Black or white, whichever reads better on <paramref name="background"/>.</summary>
    public static TokenColor ContentFor(TokenColor background) =>
        ColorContrast.Ratio(background.WithoutAlpha(), White) >= ColorContrast.Ratio(background.WithoutAlpha(), Black) ? White : Black;

    /// <summary><paramref name="from"/> moved toward <paramref name="to"/> by <paramref name="amount"/> (0 to 1).</summary>
    public static TokenColor Mix(TokenColor from, TokenColor to, double amount)
    {
        static byte Channel(byte a, byte b, double t) => (byte)Math.Round(a + ((b - a) * t), MidpointRounding.AwayFromZero);
        return new TokenColor(Channel(from.R, to.R, amount), Channel(from.G, to.G, amount), Channel(from.B, to.B, amount));
    }

    /// <summary>A pixel count for libraries that take a number: px as is, rem and em at 16px.</summary>
    public static double Pixels(TokenMeasure measure) => measure.Unit switch
    {
        "px" => measure.Value,
        "rem" or "em" => measure.Value * 16,
        _ => throw new DesignTokenException($"{measure} cannot be turned into pixels."),
    };

    public static string Px(TokenMeasure measure) => Pixels(measure).ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>One scheme's role values.</summary>
    internal sealed class Scheme
    {
        private readonly TokenSet _tokens;
        private readonly Dictionary<string, DesignToken> _roles;

        public Scheme(TokenSet tokens, Dictionary<string, DesignToken> roles, bool isDark)
        {
            _tokens = tokens;
            _roles = roles;
            IsDark = isDark;
        }

        public bool IsDark { get; }

        public TokenColor Primary => Color("primary")!.Value;

        private IReadOnlyList<RampShade>? _primaryRamp;

        /// <summary>The primary color's 50-950 ramp: its own derived steps when it has them, else computed. Built once.</summary>
        public IReadOnlyList<RampShade> PrimaryRamp => _primaryRamp ??= BuildPrimaryRamp();

        private IReadOnlyList<RampShade> BuildPrimaryRamp()
        {
            var token = _roles["primary"];
            // The token's own steps, the ramp it is a step of, or the ramp of the step it aliases.
            static string? Parent(string path) =>
                int.TryParse(path[(path.LastIndexOf('.') + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var step) && ColorRamp.Steps.Contains(step)
                    ? path[..Math.Max(0, path.LastIndexOf('.'))]
                    : null;
            foreach (var basePath in new[] { token.Path, Parent(token.Path), token.AliasOf is { } alias ? Parent(alias) : null })
            {
                if (basePath is { Length: > 0 } && ColorRamp.Steps.All(s => _tokens.TryGet($"{basePath}.{s}", out var t) && t.Type == TokenTypes.Color))
                {
                    return [.. ColorRamp.Steps.Select(s => new RampShade(s, _tokens[$"{basePath}.{s}"].GetColor()))];
                }
            }
            return ColorRamp.Generate(Primary.WithoutAlpha());
        }

        public TokenColor Step(int step) => PrimaryRamp.First(s => s.Step == step).Color;

        /// <summary>The ramp step equal to <paramref name="color"/>, if there is one.</summary>
        public int? StepOf(TokenColor color) => PrimaryRamp.Where(s => s.Color == color.WithoutAlpha()).Select(s => (int?)s.Step).FirstOrDefault();

        public TokenColor? Color(string role) => _roles.TryGetValue(role, out var token) ? token.GetColor() : null;

        public string? Hex(string role) => Color(role)?.ToHex();

        /// <summary>The role's color, else readable text for the color of <paramref name="on"/>.</summary>
        public TokenColor ContentOf(string role, string on) => Color(role) ?? ContentFor(Color(on) ?? Primary);

        public TokenMeasure? Measure(string role) => _roles.TryGetValue(role, out var token) ? token.GetDimension() : null;

        public IReadOnlyList<string>? Fonts(string role) => _roles.TryGetValue(role, out var token) ? token.GetFontFamily() : null;

        public bool Has(string role) => _roles.ContainsKey(role);

        /// <summary>The background, else white or near-black.</summary>
        public TokenColor Background => Color("background") ?? (IsDark ? new TokenColor(18, 18, 18) : White);

        /// <summary>The text color, else readable text on the background.</summary>
        public TokenColor Text => Color("text") ?? ContentFor(Background);
    }
}
