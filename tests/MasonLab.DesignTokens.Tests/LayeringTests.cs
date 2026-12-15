namespace MasonLab.DesignTokens.Tests;

// The core package keeps clean-architecture layers as folders: SharedKernel <- Domain <- Application <- Infrastructure.
// A layer may use only the layers inside it; the namespace of every file follows its folder.
public sealed class LayeringTests
{
    private const string Root = "MasonLab.DesignTokens";

    private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.Ordinal)
    {
        ["SharedKernel"] = [],
        ["Domain"] = ["SharedKernel"],
        ["Application"] = ["SharedKernel", "Domain"],
        ["Infrastructure"] = ["SharedKernel", "Domain", "Application"],
    };

    [Fact]
    public void Each_layer_uses_only_the_layers_inside_it()
    {
        var problems = new List<string>();
        var project = Path.Combine(RepoRoot, "src", Root);
        foreach (var path in Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(project, path);
            if (relative.StartsWith("obj", StringComparison.Ordinal) || relative.StartsWith("bin", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = relative.Split(Path.DirectorySeparatorChar);
            if (parts.Length < 2 || !Allowed.TryGetValue(parts[0], out var allowed))
            {
                problems.Add($"{relative} is outside the layer folders ({string.Join(", ", Allowed.Keys)})");
                continue;
            }

            var lines = File.ReadAllLines(path);
            var expected = $"namespace {Root}.{string.Join('.', parts[..^1])};";
            if (!lines.Contains(expected, StringComparer.Ordinal)
                && !lines.Contains("namespace Microsoft.Extensions.DependencyInjection;", StringComparer.Ordinal))
            {
                problems.Add($"{relative} should declare {expected}");
            }

            foreach (var line in lines.Where(line => line.StartsWith($"using {Root}.", StringComparison.Ordinal)))
            {
                var layer = line[$"using {Root}.".Length..].TrimEnd(';').Split('.')[0];
                if (layer != parts[0] && !allowed.Contains(layer, StringComparer.Ordinal))
                {
                    problems.Add($"{relative} ({parts[0]}) uses {layer}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string RepoRoot { get; } = FindRepoRoot();

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !directory.EnumerateFiles("*.slnx").Any())
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("No .slnx found above the test output.");
    }
}
