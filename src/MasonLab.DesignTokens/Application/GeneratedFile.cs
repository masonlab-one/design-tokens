using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application;

/// <summary>One generated output.</summary>
public sealed class GeneratedFile
{
    internal GeneratedFile(string path, string fullPath, string content)
    {
        Path = path;
        FullPath = fullPath;
        Content = content;
    }

    /// <summary>The path as the configuration names it.</summary>
    public string Path { get; }

    /// <summary>The absolute path.</summary>
    public string FullPath { get; }

    /// <summary>The generated text, LF line endings.</summary>
    public string Content { get; }

    /// <summary>Whether the file on disk matches (line endings ignored).</summary>
    /// <returns>Whether it is current.</returns>
    public bool IsCurrent() => File.Exists(FullPath) && File.ReadAllText(FullPath).Replace("\r\n", "\n", StringComparison.Ordinal) == Content;

    /// <summary>The lines that differ between the file on disk and the generated text.</summary>
    /// <param name="limit">The most lines to report.</param>
    /// <returns>Lines such as <c>- line 3: old</c> and <c>+ line 3: new</c>.</returns>
    public IReadOnlyList<string> Differences(int limit = 16)
    {
        var current = File.Exists(FullPath) ? File.ReadAllText(FullPath).Replace("\r\n", "\n", StringComparison.Ordinal) : string.Empty;
        return LineDiff.Lines(current, Content, limit);
    }
}
