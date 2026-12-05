using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Pantry.Common.Authentication.Exceptions;
using Pantry.Common.Authentication.Extensions;
using Pantry.Common.Authentication.Model;

namespace Pantry.Common.Authentication;

/// <summary>
/// Allows to fetch the public certificates of the issuers.
/// </summary>
public static class CertificatesHelper
{
    /// <summary>
    /// Get the certificates from the settings.
    /// </summary>
    /// <param name="tokensSettings">The token settings.</param>
    /// <returns>The certificates.</returns>
    public static IEnumerable<X509Certificate2> GetCertificates(IReadOnlyCollection<JwtTokenSettings> tokensSettings) =>
        tokensSettings.SelectMany(GetCertificates);

    /// <summary>
    /// Get the certificates from the settings asynchronously.
    /// </summary>
    /// <param name="tokensSettings">The token settings.</param>
    /// <param name="httpClient">The HTTP client.</param>
    /// <returns>The security key.</returns>
    public static IEnumerable<SecurityKey> GetCertificatesViaJwks(
        IReadOnlyCollection<JwtTokenSettings> tokensSettings,
        HttpClient? httpClient = null) =>
        Task.Run(async () => await GetCertificatesAsync(tokensSettings, httpClient)).GetAwaiter().GetResult();

    /// <summary>
    /// Get the certificates from the settings asynchronously.
    /// </summary>
    /// <param name="tokensSettings">The token settings.</param>
    /// <param name="httpClient">The HTTP client.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The security keys.</returns>
    public static async Task<IEnumerable<SecurityKey>> GetCertificatesAsync(IReadOnlyCollection<JwtTokenSettings> tokensSettings, HttpClient? httpClient, CancellationToken cancellationToken = default)
    {
        List<SecurityKey> securityKeys = [];
        foreach (JwtTokenSettings setting in tokensSettings)
        {
            List<SecurityKey> securities = [];
            if (setting.JwksIssuer != null)
            {
                securities.AddRange(
                    await GetByIssuerAsync(
                        setting.JwksIssuer,
                        httpClient,
                        cancellationToken));
            }

            if (!string.IsNullOrEmpty(setting.Base64EncodedPfx))
            {
                securities.AddRange(GetCertificates(setting).GetSigningKeys());
            }

            securityKeys.AddRange(securities);
        }

        return securityKeys;
    }

    internal static IEnumerable<SecurityKey> GetSigningKeys(this IEnumerable<X509Certificate2> signingKeyCertificates)
    {
        foreach (X509Certificate2 certificate in signingKeyCertificates)
        {
            yield return new X509SecurityKey(certificate, certificate.Thumbprint);
            yield return new X509SecurityKey(certificate, certificate.Subject);
        }
    }

    private static IEnumerable<X509Certificate2> GetCertificates(JwtTokenSettings settings)
    {
        if (string.IsNullOrEmpty(settings.Base64EncodedPfx))
        {
            throw new ArgumentException("The certificate cannot be null or an empty string.");
        }

        return GetCertificatesCollection(settings.Base64EncodedPfx, settings.PasswordPfx);
    }

    private static IEnumerable<X509Certificate2> GetCertificatesCollection(string certificate, string? password)
    {
        var collection = new X509Certificate2Collection();
        byte[] certificateRawContent = Convert.FromBase64String(certificate);
        if (!string.IsNullOrEmpty(password))
        {
            collection.AddRange(
                X509CertificateLoader.LoadPkcs12Collection(
                    certificateRawContent,
                    password,
                    X509KeyStorageFlags.PersistKeySet));
        }
        else
        {
            collection.AddRange(
                X509CertificateLoader.LoadPkcs12Collection(
                    certificateRawContent,
                    null));
        }

        return collection.AsEnumerable();
    }

    private static async Task<IList<SecurityKey>> GetByIssuerAsync(
        string issuer,
        HttpClient? httpClient,
        CancellationToken cancellationToken = default)
    {
        using HttpClient client = httpClient ?? new HttpClient();
        Uri wellKnowUrl = issuer.ParseUrl();
        using HttpGetJsonRequest apimRequest = new(wellKnowUrl.AbsoluteUri);
        HttpResponseMessage httpResponse = await client.SendAsync(apimRequest, cancellationToken);
        if (!httpResponse.IsSuccessStatusCode)
        {
            throw new WellKnowEndpointException(httpResponse.StatusCode, apimRequest.Address);
        }

        OidcIssuerJwksUrl? oidcResponse;
        try
        {
            oidcResponse = await httpResponse.Content.ReadFromJsonAsync<OidcIssuerJwksUrl>(
                JsonSerializerOptions.Default,
                cancellationToken);
        }
        catch (ArgumentNullException argumentNull)
        {
            throw new WellKnowEndpointException(
                $"Empty response received by the endpoint {apimRequest.Address}",
                argumentNull);
        }
        catch (JsonException notSupported)
        {
            throw new WellKnowEndpointException(
                $"Wasn't possible to deserialize the endpoint answer by the endpoint {apimRequest.Address}",
                notSupported);
        }

        if (oidcResponse == null || string.IsNullOrEmpty(oidcResponse.Jwks))
        {
            throw new WellKnowEndpointException("Jwks Uri not provided");
        }

        using HttpGetJsonRequest apimJwksRequest = new(oidcResponse.Jwks);
        httpResponse = await client.SendAsync(apimJwksRequest, cancellationToken);
        if (!httpResponse.IsSuccessStatusCode)
        {
            throw new WellKnowEndpointException(
                $"Error on request JWKS key, return code {httpResponse.StatusCode}");
        }

        string keys = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        JsonWebKeySet jsonWebKeySet = JsonWebKeySet.Create(keys);
        return jsonWebKeySet.GetSigningKeys();
    }
}
