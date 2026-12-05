namespace Pantry.Common.Authentication.Constants;

/// <summary>
/// Shared values to get OIDC information <see href="https://openid.net/specs/openid-connect-discovery-1_0.html">OpenID doc</see>.
/// </summary>
public static class JwtValues
{
    /// <summary>
    /// Predefined well-know endpoint.
    /// </summary>
    public const string WellKnownEndpoint = ".well-known/openid-configuration";

    /// <summary>
    /// Predefined jwks endpoint.
    /// </summary>
    public const string WebKeysEndpoint = WellKnownEndpoint + "/jwks";
}
