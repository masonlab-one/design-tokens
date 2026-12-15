

namespace MasonLab.DesignTokens.SharedKernel;

/// <summary>A token file, a configuration or a contrast rule that cannot be honoured. The message names the token.</summary>
public sealed class DesignTokenException : Exception
{
    /// <summary>Creates the exception.</summary>
    public DesignTokenException()
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">What is wrong and where.</param>
    public DesignTokenException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and its cause.</summary>
    /// <param name="message">What is wrong and where.</param>
    /// <param name="innerException">The cause.</param>
    public DesignTokenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
