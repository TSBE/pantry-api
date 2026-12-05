namespace Pantry.Common.Authentication.Exceptions;

/// <summary>
///     The exception thrown when the process to build the Uri to request the Oidc information failed.
/// </summary>
public class JwkUriException : Exception
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="JwkUriException" /> class.
    /// </summary>
    public JwkUriException()
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="JwkUriException" /> class.
    /// </summary>
    /// <param name="message">Detailed exception message to provide at the consumer.</param>
    public JwkUriException(string? message)
        : base(message)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="JwkUriException" /> class.
    /// </summary>
    /// <param name="message">Detailed exception message to provide at the consumer.</param>
    /// <param name="innerException">Could be another excetpion that was triggered before this.</param>
    public JwkUriException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
