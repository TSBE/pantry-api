using System.Net;

namespace Pantry.Common.Authentication.Exceptions;

/// <summary>
/// The exception thrown when the wellknow endpoint response isn't well formatted or if the request failed.
/// </summary>
public class WellKnowEndpointException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WellKnowEndpointException"/> class.
    /// </summary>
    public WellKnowEndpointException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WellKnowEndpointException"/> class.
    /// </summary>
    public WellKnowEndpointException(string? message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WellKnowEndpointException"/> class.
    /// </summary>
    public WellKnowEndpointException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WellKnowEndpointException"/> class.
    /// </summary>
    public WellKnowEndpointException(HttpStatusCode httpStatusCode, string absolutePath)
        : base($"Error on call well know endpont at uri {absolutePath}, return status code {httpStatusCode}")
    {
    }
}
