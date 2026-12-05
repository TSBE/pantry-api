using Microsoft.AspNetCore.Http;

namespace Pantry.Common.Authentication;

internal sealed class HeadersHelper
{
    private const int BearerTokenStartIndex = 7; // "Bearer ..."
    private readonly List<string>? _headerNames;

    public HeadersHelper(IEnumerable<string>? headerNames)
    {
        if (headerNames != null)
        {
            _headerNames = headerNames.Where(headerName => !string.IsNullOrEmpty(headerName)).ToList();

            if (_headerNames.Count <= 0)
            {
                _headerNames = null;
            }
        }
    }

    public string? GetTokenFromHeaders(IHeaderDictionary requestHeaders)
    {
        string token = _headerNames != null
            ? GetTokenFromCustomHeaders(requestHeaders)
            : GetTokenFromStandardHeaders(requestHeaders);

        return token.Length > 0 ? token : null;
    }

    private string GetTokenFromCustomHeaders(IHeaderDictionary requestHeaders)
    {
        for (int i = 0; i < _headerNames!.Count; i++)
        {
            string token = GetTokenFromHeader(requestHeaders, _headerNames[i]);

            if (token.Length > 0)
            {
                return token;
            }
        }

        return string.Empty;
    }

    private static string GetTokenFromStandardHeaders(IHeaderDictionary requestHeaders)
    {
        string token = GetTokenFromHeader(requestHeaders, "X-JWT_Token");

        if (token.Length == 0)
        {
            token = GetTokenFromHeader(requestHeaders, "Authorization", BearerTokenStartIndex);
        }

        return token;
    }

    private static string GetTokenFromHeader(
        IHeaderDictionary headers,
        string headerName,
        int tokenStartIndex = 0)
    {
        string token = headers[headerName].ToString();

        return tokenStartIndex > 0 && tokenStartIndex <= token.Length
            ? token[tokenStartIndex..]
            : token;
    }
}
