namespace MasonLab.DesignTokens.Domain;

/// <summary>Which tokens an output takes, and the name parts it drops.</summary>
internal sealed class TokenFilter(IReadOnlyList<PathPattern> include, IReadOnlyList<PathPattern> exclude, IReadOnlyList<string> strip)
{
    public static TokenFilter All { get; } = new([], [], []);

    public bool Includes(DesignToken token) =>
        (include.Count == 0 || include.Any(p => p.IsMatch(token.Path))) && !exclude.Any(p => p.IsMatch(token.Path));

    public IReadOnlyList<string> Name(DesignToken token) =>
        strip.Count > 0 && token.NameSegments.Count > strip.Count && token.NameSegments.Take(strip.Count).SequenceEqual(strip, StringComparer.Ordinal)
            ? [.. token.NameSegments.Skip(strip.Count)]
            : token.NameSegments;
}
