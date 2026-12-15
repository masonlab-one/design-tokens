namespace MasonLab.DesignTokens.Application;

/// <summary>A theme role, such as primary or surface.</summary>
/// <param name="Name">The role name used in <c>roles</c> and <c>--role</c>.</param>
/// <param name="Type">The token type it needs.</param>
/// <param name="Description">What the role is for.</param>
/// <param name="Paths">The token paths tried in order when the role is not mapped.</param>
public sealed record ThemeRole(string Name, string Type, string Description, IReadOnlyList<string> Paths);
