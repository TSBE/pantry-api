using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pantry.Common.Authentication.Diagnostics;

namespace Pantry.Common.Authentication;

internal sealed class ErrorLoggingHelper
{
    private ILogger<ErrorLoggingHelper>? _logger;

    [SuppressMessage("Design", "CA1031", Justification = "Specific exception isn't triggered")]
    public void LogAuthenticationException(AuthenticationFailedContext context)
    {
        try
        {
            _logger ??= context.HttpContext.RequestServices.GetRequiredService<ILogger<ErrorLoggingHelper>>();
            _logger.JwtAuthenticationFailed(context.Exception);
        }
        catch (Exception)
        {
            // In some corner case, general application failure, deploy process, can happen that the ILogger was already disposed.
            // To avoid to throw an exception a new ILogger object is create just to log the authentication failed.
            // To reproduce the error comment the catch part and run all the test with the option run until failure.
            using ILoggerFactory loggerFactory = LoggerFactory
                .Create(loggingBuilder => loggingBuilder.SetMinimumLevel(LogLevel.Warning));
            loggerFactory.CreateLogger<ErrorLoggingHelper>().JwtAuthenticationFailed(context.Exception);
        }
    }
}
