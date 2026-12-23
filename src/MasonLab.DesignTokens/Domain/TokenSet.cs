using System.Collections;
using System.Diagnostics.CodeAnalysis;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Domain;

/// <summary>
/// The tokens of one or more DTCG 2025.10 files, in source order, with every alias resolved. Later files override
/// earlier ones path by path, so a theme file can sit on top of a base file.
/// </summary>
public sealed class TokenSet : IReadOnlyList<DesignToken>
{
    /// <summary>The <c>$extensions</c> key this library reads: <c>{ "ramp": true }</c>, <c>"minContrast"</c>, <c>"against"</c>, <c>"after"</c> and <c>"steps"</c>.</summary>
    public const string ExtensionKey = "one.masonlab.tokens";

    private readonly IReadOnlyList<DesignToken> _tokens;
    private readonly Dictionary<string, DesignToken> _byPath;

    private TokenSet(IReadOnlyList<DesignToken> tokens)
    {
        _tokens = tokens;
        _byPath = tokens.ToDictionary(token => token.Path, StringComparer.Ordinal);
    }

    /// <summary>The number of tokens, derived ramp steps included.</summary>
    public int Count => _tokens.Count;

    /// <summary>The token at an index, in source order.</summary>
    /// <param name="index">The index.</param>
    public DesignToken this[int index] => _tokens[index];

    /// <summary>The token at a dotted path.</summary>
    /// <param name="path">The path, such as <c>color.primary</c>.</param>
    /// <exception cref="KeyNotFoundException">There is no such token.</exception>
    public DesignToken this[string path] =>
        _byPath.TryGetValue(path, out var token) ? token : throw new KeyNotFoundException($"No token '{path}'.");

    /// <summary>Reads tokens from JSON text.</summary>
    /// <param name="json">A DTCG token document.</param>
    /// <returns>The resolved tokens.</returns>
    /// <exception cref="DesignTokenException">A token is invalid, an alias is missing or a rule cannot be met.</exception>
    public static TokenSet Parse(string json) => Parse([json]);

    /// <summary>Reads tokens from several JSON documents, later ones overriding earlier ones.</summary>
    /// <param name="documents">DTCG token documents, base first.</param>
    /// <returns>The resolved tokens.</returns>
    /// <exception cref="DesignTokenException">A token is invalid, an alias is missing or a rule cannot be met.</exception>
    public static TokenSet Parse(IEnumerable<string> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);
        return new(TokenReader.Read([.. documents.Select((json, i) => (json, $"document {i + 1}"))]));
    }

    /// <summary>Reads token files, later ones overriding earlier ones.</summary>
    /// <param name="paths">The files, base first.</param>
    /// <returns>The resolved tokens.</returns>
    /// <exception cref="DesignTokenException">A token is invalid, an alias is missing or a rule cannot be met.</exception>
    public static TokenSet Load(params string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new(TokenReader.Read([.. paths.Select(path => (File.ReadAllText(path), Path.GetFileName(path)))]));
    }

    /// <summary>Finds a token by path.</summary>
    /// <param name="path">The dotted path.</param>
    /// <param name="token">The token, when found.</param>
    /// <returns>Whether it exists.</returns>
    public bool TryGet(string path, [NotNullWhen(true)] out DesignToken? token) => _byPath.TryGetValue(path, out token);

    /// <inheritdoc />
    public IEnumerator<DesignToken> GetEnumerator() => _tokens.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
