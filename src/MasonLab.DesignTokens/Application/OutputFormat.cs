namespace MasonLab.DesignTokens.Application;

/// <summary>An output format.</summary>
/// <param name="Name">The name used in <c>design-tokens.json</c> and on the command line.</param>
/// <param name="IsTheme">Whether it is a UI-library theme built from roles (primary, surface, ...) rather than every token.</param>
/// <param name="Description">What it writes.</param>
/// <param name="DefaultFileName">The file name <see cref="TokenBuild.Generate"/> writes it to.</param>
public sealed record OutputFormat(string Name, bool IsTheme, string Description, string DefaultFileName);
