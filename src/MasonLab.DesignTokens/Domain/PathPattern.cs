using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Domain;

/// <summary>A dotted-path glob: <c>*</c> matches one segment, <c>**</c> any number, <c>color.*</c> the tokens of color.</summary>
internal sealed class PathPattern
{
    private readonly string[] _parts;

    public PathPattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            throw new DesignTokenException("An include or exclude pattern is empty.");
        }

        _parts = pattern.Split('.');
    }

    public bool IsMatch(string path) => Match(_parts, 0, path.Split('.'), 0);

    // A pattern also matches everything under a group it names exactly: "color" covers color.primary.
    private static bool Match(string[] pattern, int p, string[] path, int s)
    {
        if (p == pattern.Length)
        {
            return true;
        }
        if (pattern[p] == "**")
        {
            for (var skip = s; skip <= path.Length; skip++)
            {
                if (Match(pattern, p + 1, path, skip))
                {
                    return true;
                }
            }
            return false;
        }

        return s < path.Length && (pattern[p] == "*" || pattern[p] == path[s]) && Match(pattern, p + 1, path, s + 1);
    }
}
