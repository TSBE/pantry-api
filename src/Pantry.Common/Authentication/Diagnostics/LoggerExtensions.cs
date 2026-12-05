using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Pantry.Common.Authentication.Diagnostics;

/// <summary>
/// Defines log messages for the Jwt authentication starting at EventId 1400.
/// </summary>
[ExcludeFromCodeCoverage]
public static partial class LoggerExtensions
{
    /// <summary>
    /// The user <paramref name="userId"/> was authenticated via backdoor.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="userId">The authenticated user.</param>
    [LoggerMessage(
        EventId = 1400,
        EventName = nameof(UserAuthenticatedViaBackdoor),
        Level = LogLevel.Warning,
        Message = "User {userId} authenticated via backdoor.",
        SkipEnabledCheck = true)]
    public static partial void UserAuthenticatedViaBackdoor(this ILogger logger, string? userId);

    /// <summary>
    /// Jwt authentication failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The occured exception.</param>
    [LoggerMessage(
        EventId = 1401,
        EventName = nameof(JwtAuthenticationFailed),
        Level = LogLevel.Error,
        Message = "Jwt authentication failed.",
        SkipEnabledCheck = true)]
    public static partial void JwtAuthenticationFailed(this ILogger logger, Exception exception);
}
