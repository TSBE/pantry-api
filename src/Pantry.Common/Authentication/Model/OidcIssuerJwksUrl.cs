using System.Text.Json.Serialization;

namespace Pantry.Common.Authentication.Model;

/// <summary>
/// Information retrived by Oidc issuer.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="OidcIssuerJwksUrl"/> class.
/// </remarks>
/// <param name="issuer">Issuer that will be used to check against the token's issuer.</param>
/// <param name="jwks">JSON Web Key Sets.</param>
public class OidcIssuerJwksUrl(string issuer, string jwks)
{
    /// <summary>
    /// Issuer that will be used to check against the token's issuer.
    /// </summary>
    public string Issuer { get; set; } = issuer;

    /// <summary>
    /// JSON Web Key Sets.
    /// </summary>
    [JsonPropertyName("jwks_uri")]
    public string Jwks { get; set; } = jwks;
}
