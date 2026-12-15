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

    private static readonly TokenColor White = new(255, 255, 255);
    private static readonly TokenColor Black = new(0, 0, 0);

    private ThemeRoles(Scheme light, Scheme dark, bool hasDark)
    {
        Light = light;
        Dark = dark;
        HasDark = hasDark;
    }

    public Scheme Light { get; }

    public Scheme Dark { get; }

    /// <summary>Whether any role has a token under the dark prefix.</summary>
    public bool HasDark { get; }

    /// <summary>The roles for an output: its <c>roles</c> option first, then the conventional paths.</summary>
    public static ThemeRoles Resolve(TokenSet tokens, OutputSpec spec)
    {
        var mapped = new Dictionary<string, string>(StringComparer.Ordinal);
        if (spec.Options.TryGetProperty("roles", out var roles))
        {
            if (roles.ValueKind != JsonValueKind.Object)
            {
                throw new DesignTokenException($"Output '{spec.Path}': \"roles\" maps role names to token paths, like {{ \"primary\": \"color.button\" }}.");
            }
            foreach (var entry in roles.EnumerateObject())
            {
                if (!All.Any(r => r.Name == entry.Name))
                {
                    throw new DesignTokenException($"Output '{spec.Path}': unknown role \"{entry.Name}\" (roles: {string.Join(", ", All.Select(r => r.Name))}).");
                }
                mapped[entry.Name] = entry.Value.ValueKind == JsonValueKind.String
                    ? entry.Value.GetString()!.Trim('{', '}')
                    : throw new DesignTokenException($"Output '{spec.Path}': role \"{entry.Name}\" must name a token path.");
            }
        }

        var prefix = spec.Text("darkPrefix") ?? "dark";
        var light = new Dictionary<string, DesignToken>(StringComparer.Ordinal);
        var dark = new Dictionary<string, DesignToken>(StringComparer.Ordinal);
        var hasDark = false;
        foreach (var role in All)
        {
            var candidates = mapped.TryGetValue(role.Name, out var path) ? [path] : role.Candidates;
            var found = candidates.Select(p => tokens.TryGet(p, out var t) ? t : null).FirstOrDefault(t => t is not null);
            if (mapped.ContainsKey(role.Name) && found is null)
            {
                throw new DesignTokenException($"Output '{spec.Path}': role \"{role.Name}\" names '{path}', which is not a token.");
            }
            if (found is null)
            {
                continue;
            }
            if (found.Type != role.Type)
            {
                throw new DesignTokenException($"Output '{spec.Path}': role \"{role.Name}\" needs a {role.Type} token; '{found.Path}' is a {found.Type}.");
            }

            light[role.Name] = found;
            var darkToken = candidates.Select(p => tokens.TryGet($"{prefix}.{p}", out var t) ? t : null).FirstOrDefault(t => t is not null);
            if (darkToken is not null && darkToken.Type == role.Type)
            {
                dark[role.Name] = darkToken;
                hasDark = true;
            }
            else if (!Neutral.Contains(role.Name))
            {
                // Brand and status colors carry over to the dark scheme; light neutrals would make it light again.
                dark[role.Name] = found;
            }
        }

        if (!light.ContainsKey("primary"))
        {
            throw new DesignTokenException(
                $"Output '{spec.Path}': {spec.Format} needs a primary color. Name a token color.primary or color.brand, or map one: \"roles\": {{ \"primary\": \"<path>\" }}.");
        }

        return new ThemeRoles(new Scheme(tokens, light, isDark: false), new Scheme(tokens, dark, isDark: true), hasDark);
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
            foreach (var basePath in new[] { token.Path, token.AliasOf is { } alias ? alias[..Math.Max(0, alias.LastIndexOf('.'))] : null })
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
