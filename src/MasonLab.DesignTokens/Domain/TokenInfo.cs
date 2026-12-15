using System.Text.Json;

namespace MasonLab.DesignTokens.Domain;

/// <summary>The parts of a token besides its path, type and value.</summary>
internal sealed record TokenInfo(
    string? Description,
    string? Deprecated,
    string? AliasOf,
    bool IsDerived,
    bool IsRoot,
    IReadOnlyDictionary<string, JsonElement> Extensions);
