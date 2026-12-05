using Pantry.Common.Authentication.Constants;
using Pantry.Common.Authentication.Exceptions;

namespace Pantry.Common.Authentication.Extensions;

internal static class JwkUriBuilderExtensions
{
    /// <summary>
    /// Parses a URL and turns it into authority and discovery endpoint URL.
    /// </summary>
    /// <param name="input">Base url address where to append the well know endpoint absolute path.</param>
    /// <param name="path">The path to the discovery document. If not specified this defaults to .well-known/open-id-configuration.</param>
    /// <returns>URL to well know endpoint.</returns>
    /// <exception cref="System.InvalidOperationException">
    /// Malformed URL.
    /// </exception>
    internal static Uri ParseUrl(this string input, string? path = null)
    {
        if (string.IsNullOrEmpty(path))
        {
            path = JwtValues.WellKnownEndpoint;
        }

        bool success = Uri.TryCreate(input, UriKind.Absolute, out Uri? uri);
        if (!success)
        {
            throw new JwkUriException("Malformed URL.");
        }

        if (!IsValidScheme(uri!))
        {
            throw new JwkUriException("Url schema is not accepted.");
        }

        string url = input.RemoveTrailingSlash();
        if (path.StartsWith('/'))
        {
            path = path[1..];
        }

        return url.EndsWith(path, StringComparison.InvariantCultureIgnoreCase) ? new Uri(url) : new Uri(url.EnsureTrailingSlash() + path);
    }

    /// <summary>
    /// Determines whether the URL uses http or https.
    /// </summary>
    /// <param name="url">The Uri to check if the schema is valid.</param>
    /// <returns>
    ///   <c>true</c> if the the url schema is http or https; otherwise, <c>false</c>.
    /// </returns>
    private static bool IsValidScheme(Uri url)
        => string.Equals(url.Scheme, "http", StringComparison.OrdinalIgnoreCase) ||
           string.Equals(url.Scheme, "https", StringComparison.OrdinalIgnoreCase);
}
