using System.Globalization;

namespace MasonLab.DesignTokens.Domain;

/// <summary>A number with a unit: a DTCG dimension (<c>px</c>, <c>rem</c>) or duration (<c>ms</c>, <c>s</c>).</summary>
/// <param name="Value">The number.</param>
/// <param name="Unit">The unit.</param>
public readonly record struct TokenMeasure(double Value, string Unit)
{
    /// <summary>The value in milliseconds, for a duration.</summary>
    /// <exception cref="InvalidOperationException">The unit is not <c>ms</c> or <c>s</c>.</exception>
    public double Milliseconds => Unit switch
    {
        "ms" => Value,
        "s" => Value * 1000,
        _ => throw new InvalidOperationException($"'{this}' is not a duration."),
    };

    /// <summary>The value with its unit, as CSS writes it: <c>4px</c>, <c>0.75rem</c>, <c>200ms</c>.</summary>
    /// <returns>The CSS text.</returns>
    public override string ToString() => Value.ToString("0.####", CultureInfo.InvariantCulture) + Unit;
}
