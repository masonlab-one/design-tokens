using System.Text.Json;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>One entry of a build configuration's <c>outputs</c>.</summary>
internal sealed class OutputSpec(string format, string path, JsonElement options, TokenFilter filter, IReadOnlyList<string> header)
{
    public string Format { get; } = format;

    public string Path { get; } = path;

    public TokenFilter Filter { get; } = filter;

    public IReadOnlyList<string> Header { get; } = header;

    public JsonElement Options { get; } = options;

    public string? Text(string name)
    {
        if (!Options.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : throw Wrong(name, "a string");
    }

    public string Required(string name) => Text(name) ?? throw new DesignTokenException($"Output '{Path}': \"{name}\" is required for the {Format} format.");

    public bool Flag(string name) =>
        Options.TryGetProperty(name, out var value) && (value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : throw Wrong(name, "true or false"));

    public double Number(string name, double fallback)
    {
        if (!Options.TryGetProperty(name, out var value))
        {
            return fallback;
        }

        return value.ValueKind == JsonValueKind.Number ? value.GetDouble() : throw Wrong(name, "a number");
    }

    public IEnumerable<DesignToken> Select(TokenSet tokens) => tokens.Where(Filter.Includes);

    public DesignTokenException Unsupported(DesignToken token) =>
        new($"Output '{Path}': {Format} has no form for the {token.Type} token '{token.Path}'. Exclude it from this output.");

    private DesignTokenException Wrong(string name, string expected) => new($"Output '{Path}': \"{name}\" must be {expected}.");
}
