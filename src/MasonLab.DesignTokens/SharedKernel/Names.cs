using System.Text;

namespace MasonLab.DesignTokens.SharedKernel;

/// <summary>Token names as CSS, C#, Dart and Android identifiers.</summary>
internal static class Names
{
    private static readonly HashSet<string> CSharpKeywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
        "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
        "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected",
        "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
        "using", "virtual", "void", "volatile", "while",
    };

    /// <summary>The words of a name: split on anything but letters and digits, and before an inner capital.</summary>
    public static IEnumerable<string> Words(string name)
    {
        var word = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (!char.IsAsciiLetterOrDigit(c))
            {
                if (word.Length > 0)
                {
                    yield return word.ToString();
                    word.Clear();
                }
                continue;
            }
            if (char.IsAsciiLetterUpper(c) && word.Length > 0 && (char.IsAsciiLetterLower(name[i - 1]) || char.IsAsciiDigit(name[i - 1])))
            {
                yield return word.ToString();
                word.Clear();
            }
            word.Append(c);
        }
        if (word.Length > 0)
        {
            yield return word.ToString();
        }
    }

    /// <summary>primaryContrast, surface.light.0 -> primary-contrast, surface-light-0.</summary>
    public static string Kebab(IEnumerable<string> segments) =>
        string.Join('-', segments.SelectMany(Words).Select(w => w.ToLowerInvariant()));

    /// <summary>A C# identifier: PascalCase; a leading digit gets <c>Step</c> (500 is Step500); keywords cannot occur.</summary>
    public static string Pascal(IEnumerable<string> segments)
    {
        var name = string.Concat(segments.SelectMany(Words).Select(Capitalize));
        name = name.Length == 0 ? "Token" : name;
        return char.IsAsciiDigit(name[0]) ? "Step" + name : name;
    }

    /// <summary>A Dart identifier: camelCase, a leading digit prefixed.</summary>
    public static string Camel(IEnumerable<string> segments)
    {
        var name = Pascal(segments);
        name = char.ToLowerInvariant(name[0]) + name[1..];
        return CSharpKeywords.Contains(name) ? name + "Token" : name;
    }

    /// <summary>An Android resource name: lower snake_case starting with a letter.</summary>
    public static string Snake(IEnumerable<string> segments)
    {
        var name = string.Join('_', segments.SelectMany(Words).Select(w => w.ToLowerInvariant()));
        return name.Length > 0 && char.IsAsciiLetter(name[0]) ? name : "token_" + name;
    }

    private static string Capitalize(string word) =>
        char.ToUpperInvariant(word[0]) + (word.All(char.IsUpper) && word.Length > 1 ? word[1..].ToLowerInvariant() : word[1..]);
}
