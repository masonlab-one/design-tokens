namespace MasonLab.DesignTokens.Domain;

/// <summary>One step of a color ramp.</summary>
/// <param name="Step">The step: 50, 100, ... 900, 950.</param>
/// <param name="Color">The shade.</param>
public readonly record struct RampShade(int Step, TokenColor Color);
