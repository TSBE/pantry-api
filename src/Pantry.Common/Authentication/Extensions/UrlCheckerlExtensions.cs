namespace Pantry.Common.Authentication.Extensions;

internal static class UrlCheckerlExtensions
{
    internal static string RemoveTrailingSlash(this string url)
    {
        if (url.EndsWith('/'))
        {
            url = url[..^1];
        }

        return url;
    }

    internal static string EnsureTrailingSlash(this string url)
    {
        if (!url.EndsWith('/'))
        {
            return url + "/";
        }

        return url;
    }
}
