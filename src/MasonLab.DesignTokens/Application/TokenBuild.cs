using System.Text;
using Formats_ = MasonLab.DesignTokens.Application.Formats;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Application;

/// <summary>
/// A build configuration (<c>design-tokens.json</c>) and the files it generates. Outputs are LF-terminated and carry no
/// timestamp, so building an unchanged source changes nothing and <see cref="FindStale"/> can gate CI.
/// </summary>
public sealed class TokenBuild
{
    /// <summary>The configuration file name the tool looks for.</summary>
    public const string DefaultConfigFile = "design-tokens.json";

    private TokenBuild(string configPath, TokenSet tokens, IReadOnlyList<GeneratedFile> files)
    {
        ConfigPath = configPath;
        Tokens = tokens;
        Files = files;
    }

    /// <summary>The configuration file; output and token paths are relative to its folder.</summary>
    public string ConfigPath { get; }

    /// <summary>The resolved tokens.</summary>
    public TokenSet Tokens { get; }

    /// <summary>The generated files, in configuration order.</summary>
    public IReadOnlyList<GeneratedFile> Files { get; }

    /// <summary>The output format names a configuration can use.</summary>
    public static IReadOnlyCollection<string> Formats { get; } = [.. BuildConfig.Formats.Keys];

    /// <summary>Every output format, token formats first, then UI-library themes.</summary>
    public static IReadOnlyList<OutputFormat> OutputFormats { get; } =
        [.. BuildConfig.All.Select(f => new OutputFormat(f.Name, f.Kind == "Theme", f.Description, f.DefaultFile))];

    /// <summary>The roles UI-library theme formats are built from, with the token paths each is looked for at.</summary>
    public static IReadOnlyList<ThemeRole> ThemeRoles { get; } =
        [.. Formats_.ThemeRoles.All.Select(r => new ThemeRole(r.Name, r.Type, r.Description, r.Candidates))];

    /// <summary>The configuration this build was made from, as JSON; <see cref="Generate"/> makes one to save and edit.</summary>
    public string Configuration { get; private init; } = string.Empty;

    /// <summary>Reads a configuration and its tokens, and renders every output in memory.</summary>
    /// <param name="configPath">The path of <c>design-tokens.json</c>.</param>
    /// <returns>The build.</returns>
    /// <exception cref="DesignTokenException">The configuration or a token is invalid.</exception>
    public static TokenBuild Load(string configPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(configPath);
        var full = Path.GetFullPath(configPath);
        if (!File.Exists(full))
        {
            throw new DesignTokenException($"{configPath} not found. Run `design-tokens init` to create one.");
        }

        return FromConfiguration(File.ReadAllText(full), full);
    }

    /// <summary>
    /// A build without a configuration file: each format written to its default file name in
    /// <paramref name="outputFolder"/>. Tokens under a top-level <c>dark</c> group become the CSS <c>.dark</c> block and
    /// the themes' dark scheme, and are left out of the other formats.
    /// </summary>
    /// <param name="tokenFiles">The token files, merged in order.</param>
    /// <param name="formats">Format names from <see cref="OutputFormats"/>.</param>
    /// <param name="outputFolder">The folder to write to, relative to the current folder.</param>
    /// <param name="roles">Theme roles mapped to token paths, such as <c>primary</c> to <c>color.button</c>; the rest are found by name.</param>
    /// <returns>The build; <see cref="Configuration"/> holds the equivalent <c>design-tokens.json</c>.</returns>
    /// <exception cref="DesignTokenException">A format, a token file or a token is invalid.</exception>
    public static TokenBuild Generate(IReadOnlyList<string> tokenFiles, IReadOnlyCollection<string> formats, string outputFolder, IReadOnlyDictionary<string, string>? roles = null)
    {
        ArgumentNullException.ThrowIfNull(tokenFiles);
        ArgumentNullException.ThrowIfNull(formats);
        ArgumentNullException.ThrowIfNull(outputFolder);
        if (tokenFiles.Count == 0 || formats.Count == 0)
        {
            throw new DesignTokenException("Name at least one token file and one format.");
        }
        var missing = tokenFiles.FirstOrDefault(f => !File.Exists(f));
        if (missing is not null)
        {
            throw new DesignTokenException($"Token file '{missing}' not found.");
        }

        var tokens = TokenSet.Load([.. tokenFiles]);
        var json = BuildConfig.Create(tokenFiles, formats, outputFolder, roles ?? new Dictionary<string, string>(), tokens.Any(t => t.Path.StartsWith("dark.", StringComparison.Ordinal)));
        return FromConfiguration(json, Path.Combine(Directory.GetCurrentDirectory(), DefaultConfigFile));
    }

    private static TokenBuild FromConfiguration(string json, string full)
    {
        var folder = Path.GetDirectoryName(full)!;
        var (tokenFiles, outputs) = BuildConfig.Read(json, Path.GetFileName(full));
        var missing = tokenFiles.FirstOrDefault(f => !File.Exists(Path.Combine(folder, f)));
        if (missing is not null)
        {
            throw new DesignTokenException($"{Path.GetFileName(full)}: token file '{missing}' not found.");
        }

        var tokens = TokenSet.Load([.. tokenFiles.Select(f => Path.Combine(folder, f))]);
        var files = outputs.Select(spec => new GeneratedFile(
            spec.Path.Replace('\\', '/'),
            Path.GetFullPath(Path.Combine(folder, spec.Path)),
            Normalize(BuildConfig.Formats[spec.Format].Render(tokens, spec)))).ToList();
        return new TokenBuild(full, tokens, files) { Configuration = json };
    }

    /// <summary>The outputs whose file is missing or differs from what the tokens generate.</summary>
    /// <returns>The stale files.</returns>
    public IReadOnlyList<GeneratedFile> FindStale() => [.. Files.Where(file => !file.IsCurrent())];

    /// <summary>Writes every stale output (UTF-8, no BOM), creating folders as needed.</summary>
    /// <returns>The files written.</returns>
    public IReadOnlyList<GeneratedFile> Write()
    {
        var stale = FindStale();
        foreach (var file in stale)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file.FullPath)!);
            File.WriteAllText(file.FullPath, file.Content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        return stale;
    }

    private static string Normalize(string content)
    {
        content = content.Replace("\r\n", "\n", StringComparison.Ordinal);
        return content.EndsWith('\n') ? content : content + "\n";
    }
}
