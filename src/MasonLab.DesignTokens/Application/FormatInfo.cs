using MasonLab.DesignTokens.Application.Formats;
using MasonLab.DesignTokens.Domain;

namespace MasonLab.DesignTokens.Application;

/// <summary>An output format.</summary>
internal sealed record FormatInfo(string Name, string Kind, string Description, string DefaultFile, Func<TokenSet, OutputSpec, string> Render, string[] Options);
