using MasonLab.DesignTokens.Domain;

namespace MasonLab.DesignTokens.Application.Formats;

/// <summary>Tokens arranged by their name parts, for outputs that nest (C# classes, TypeScript objects, JSON).</summary>
internal sealed class TokenTree
{
    public List<(string Name, TokenTree Child)> Groups { get; } = [];

    public List<(string Name, DesignToken Token)> Tokens { get; } = [];

    public static TokenTree Of(IEnumerable<DesignToken> tokens, Func<DesignToken, IReadOnlyList<string>> name)
    {
        var root = new TokenTree();
        foreach (var token in tokens)
        {
            var parts = name(token);
            var node = root;
            foreach (var part in parts.Take(parts.Count - 1))
            {
                node = node.Group(part);
            }
            node.Tokens.Add((parts[^1], token));
        }
        return root;
    }

    public TokenTree Group(string name)
    {
        foreach (var (existing, child) in Groups)
        {
            if (existing == name)
            {
                return child;
            }
        }

        var group = new TokenTree();
        Groups.Add((name, group));
        return group;
    }
}
