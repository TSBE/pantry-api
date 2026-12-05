using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Pantry.Common.Authentication;
using Pantry.Common.Authentication.Backdoor;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Adds the <c>AddJwtAuthentication</c> method to the <see cref="IServiceCollection" />.
/// </summary>
public static class ServiceCollectionExtensions
{
    private static readonly ErrorLoggingHelper ErrorLoggingHelper = new();

    private static HeadersHelper? _headersHelper;

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="configuration">
    ///     The entire <see cref="IConfiguration" />.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>
    ///     The <see cref="IServiceCollection" /> so that additional calls can be chained.
    /// </returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<AuthorizationOptions> configureAuthorizationAction) =>
        services.AddJwtAuthentication(
            configuration,
            "JwtToken",
            configureAuthorizationAction: configureAuthorizationAction);

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="configuration">
    ///     The entire <see cref="IConfiguration" />.
    /// </param>
    /// <param name="configSectionKey">
    ///     The key of the configuration sections containing the <see cref="JwtTokenSettings" />.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>
    ///     The <see cref="IServiceCollection" /> so that additional calls can be chained.
    /// </returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        string configSectionKey = "JwtToken",
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        return services.AddJwtAuthentication(
            configuration,
            new[] { configSectionKey },
            configureAuthorizationAction);
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="configuration">
    ///     The entire <see cref="IConfiguration" />.
    /// </param>
    /// <param name="configSectionsKeys">
    ///     The keys of the configuration sections containing the <see cref="JwtTokenSettings" />.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>
    ///     The <see cref="IServiceCollection" /> so that additional calls can be chained.
    /// </returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IEnumerable<string> configSectionsKeys,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        return services.AddJwtAuthentication(
            configSectionsKeys
                .Select(key => configuration.GetRequiredSection(key).Get<JwtTokenSettings>())
                .Where(setting => setting != null)!,
            CertificatesHelper.GetCertificatesViaJwks,
            configureAuthorizationAction);
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="tokenSettings">
    ///     The <see cref="JwtTokenSettings" /> to be used to validate the token.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>
    ///     The <see cref="IServiceCollection" /> so that additional calls can be chained.
    /// </returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        JwtTokenSettings tokenSettings,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    =>
        services.AddJwtAuthentication(
            new[] { tokenSettings },
            CertificatesHelper.GetCertificatesViaJwks,
            configureAuthorizationAction);

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="tokensSettings">
    ///     The multiple <see cref="JwtTokenSettings" /> to be used to validate the token.
    /// </param>
    /// <param name="certificateProvider">
    ///     A function to retrieve the security key to validate the JWT issuer, for default implementation.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <param name="httpClient">
    ///     Client to send the discovery request.
    /// </param>
    /// <returns>
    ///     The <see cref="IServiceCollection" /> so that additional calls can be chained.
    /// </returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IEnumerable<JwtTokenSettings> tokensSettings,
        Func<IReadOnlyCollection<JwtTokenSettings>, HttpClient?, IEnumerable<SecurityKey>> certificateProvider,
        Action<AuthorizationOptions>? configureAuthorizationAction = null,
        HttpClient? httpClient = null)
    {
        List<JwtTokenSettings> settingsList = tokensSettings.ToList();

        List<string?> issuers = settingsList
            .Select(settings => settings.Issuer)
            .Where(issuer => !string.IsNullOrEmpty(issuer))
            .ToList();

        IEnumerable<string?> jwtIssuers = settingsList
            .Select(settings => settings.JwksIssuer)
            .Where(issuer => !string.IsNullOrEmpty(issuer));

        issuers.AddRange(jwtIssuers);

        List<string?> audiences = settingsList
            .Select(settings => settings.Audience)
            .Where(audience => !string.IsNullOrEmpty(audience))
            .ToList();

        List<string> scopes = settingsList
            .Where(settings => settings.Scopes != null)
            .SelectMany(
                settings =>
                    settings.Scopes?
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(scope => scope.Trim()) ?? Array.Empty<string>())
            .Where(scope => !string.IsNullOrEmpty(scope))
            .ToList();

        IEnumerable<string?> headerNames = settingsList
            .Select(settings => settings.HeaderName)
            .Where(headerName => !string.IsNullOrEmpty(headerName));

        return services.AddJwtAuthentication(
            issuers!,
            audiences!,
            scopes,
            certificateProvider(settingsList, httpClient),
            headerNames!,
            configureAuthorizationAction);
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="validIssuer">
    ///     The valid issuer that will be used to check against the token's issuer.
    /// </param>
    /// <param name="validAudience">
    ///     The valid audience that will be used to check against the token's audience.
    ///     The audience validation will be disabled when null or an empty enumerable is supplied.
    /// </param>
    /// <param name="signingKeyCertificate">
    ///     The certificate to be used to check the token's signature.
    /// </param>
    /// <param name="headerName">
    ///     This is required only when receiving the token neither in the standard authorization header (Bearer) nor
    ///     in the <c>X-JWT_Token</c> header.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>The <see cref="IServiceCollection" /> so that additional calls can be chained.</returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        string validIssuer,
        string? validAudience,
        X509Certificate2 signingKeyCertificate,
        string? headerName = null,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        return AddJwtAuthentication(
            services,
            new[] { validIssuer },
            validAudience != null ? new[] { validAudience } : null,
            null,
            new[] { signingKeyCertificate }.GetSigningKeys(),
            headerName != null ? new[] { headerName } : null,
            configureAuthorizationAction);
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    ///     Both the standard authorization header (Bearer) or the <c>X-JWT_Token</c> are supported.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="validIssuer">
    ///     The valid issuer that will be used to check against the token's issuer.
    /// </param>
    /// <param name="validAudience">
    ///     The valid audience that will be used to check against the token's audience.
    ///     The audience validation will be disabled when null or an empty enumerable is supplied.
    /// </param>
    /// <param name="validScopes">
    ///     The valid scopes that will be used to check against the token's scopes. Multiple scopes can be provided
    ///     as a comma-separated list. The scope validation will be disabled when null or empty but it is
    ///     <b>strongly</b> recommended to enable it.
    /// </param>
    /// <param name="signingKeyCertificate">
    ///     The certificate to be used to check the token's signature.
    /// </param>
    /// <param name="headerName">
    ///     This is required only when receiving the token neither in the standard authorization header (Bearer) nor
    ///     in the <c>X-JWT_Token</c> header.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>The <see cref="IServiceCollection" /> so that additional calls can be chained.</returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        string validIssuer,
        string? validAudience,
        string? validScopes,
        X509Certificate2 signingKeyCertificate,
        string? headerName = null,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        IEnumerable<string> validIssuers = new[] { validIssuer };

        IEnumerable<string>? validAudiences = validAudience != null ? new[] { validAudience } : null;

        IEnumerable<string>? validScopesSplit =
            validScopes?.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(scope => scope.Trim())
                .ToList();

        IEnumerable<string>? headerNames = headerName != null ? new[] { headerName } : null;

        return AddJwtAuthentication(
            services,
            validIssuers,
            validAudiences,
            validScopesSplit,
            new[] { signingKeyCertificate }.GetSigningKeys(),
            headerNames,
            configureAuthorizationAction);
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="validIssuers">
    ///     The valid issuers that will be used to check against the token's issuer.
    /// </param>
    /// <param name="validAudiences">
    ///     The valid audiences that will be used to check against the token's audience.
    ///     The audience validation will be disabled when null or an empty enumerable is supplied.
    /// </param>
    /// <param name="signingKeyCertificates">
    ///     The certificates to be used to check the token's signature. If multiple ones are provided the <c>kid</c>
    ///     header is used to determine which key is to be used (the key identifier can either be the certificate's
    ///     subject or its thumbprint). As last resort all certificates will be tried.
    /// </param>
    /// <param name="headerNames">
    ///     This is required only when receiving the token neither in the standard authorization header (Bearer) nor
    ///     in the <c>X-JWT_Token</c> header.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>The <see cref="IServiceCollection" /> so that additional calls can be chained.</returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IEnumerable<string> validIssuers,
        IEnumerable<string>? validAudiences,
        IEnumerable<X509Certificate2> signingKeyCertificates,
        IEnumerable<string>? headerNames = null,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        return services.AddJwtAuthentication(
            validIssuers,
            validAudiences,
            null,
            signingKeyCertificates.GetSigningKeys(),
            headerNames,
            configureAuthorizationAction);
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="validIssuers">
    ///     The valid issuers that will be used to check against the token's issuer.
    /// </param>
    /// <param name="validAudiences">
    ///     The valid audiences that will be used to check against the token's audience.
    ///     The audience validation will be disabled when null or an empty enumerable is supplied.
    /// </param>
    /// <param name="validScopes">
    ///     The valid scopes that will be used to check against the token's scopes. The scope validation will be
    ///     disabled when null or empty but it is <b>strongly</b> recommended to enable it.
    /// </param>
    /// <param name="securityKeys">
    ///     The security keys to be used to validate the token's signature.
    /// </param>
    /// <param name="headerNames">
    ///     This is required only when receiving the token neither in the standard authorization header (Bearer) nor
    ///     in the <c>X-JWT_Token</c> header.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>The <see cref="IServiceCollection" /> so that additional calls can be chained.</returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IEnumerable<string> validIssuers,
        IEnumerable<string>? validAudiences,
        IEnumerable<string>? validScopes,
        IEnumerable<SecurityKey> securityKeys,
        IEnumerable<string>? headerNames = null,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        return AddJwtAuthentication(services, validScopes, CreateTokenValidationParametersAction, headerNames, configureAuthorizationAction);

        void CreateTokenValidationParametersAction(TokenValidationParameters tokenValidationParameters)
        {
            tokenValidationParameters.ValidIssuers = validIssuers;
            tokenValidationParameters.ValidateAudience = (validAudiences ?? []).Any();
            tokenValidationParameters.ValidAudiences = validAudiences ?? [];
            tokenValidationParameters.IssuerSigningKeys = securityKeys;
        }
    }

    /// <summary>
    ///     Registers the services necessary to enable the JWT based authentication (and authorization).
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> to add services to.
    /// </param>
    /// <param name="validScopes">
    ///     The valid scopes that will be used to check against the token's scopes. The scope validation will be
    ///     disabled when null or empty but it is <b>strongly</b> recommended to enable it.
    /// </param>
    /// <param name="tokenValidationParametersAction">
    ///     An action delegate to configure the parameters used to validate the token.
    /// </param>
    /// <param name="headerNames">
    ///     This is required only when receiving the token neither in the standard authorization header (Bearer) nor
    ///     in the <c>X-JWT_Token</c> header.
    /// </param>
    /// <param name="configureAuthorizationAction">
    ///     An action delegate to configure the provided <see cref="AuthorizationOptions" />.
    /// </param>
    /// <returns>The <see cref="IServiceCollection" /> so that additional calls can be chained.</returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IEnumerable<string>? validScopes,
        Action<TokenValidationParameters> tokenValidationParametersAction,
        IEnumerable<string>? headerNames = null,
        Action<AuthorizationOptions>? configureAuthorizationAction = null)
    {
        return services
            .AddAuthorization(
                options =>
                {
                    SetDefaultPolicies(options, validScopes?.ToList());
                    configureAuthorizationAction?.Invoke(options);
                })
            .AddAuthentication(
                options =>
                {
                    options.DefaultAuthenticateScheme =
                        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
            .AddJwtBearer(
                options =>
                {
                    TokenValidationParameters validationParameters = new() { ValidateIssuerSigningKey = true };
                    tokenValidationParametersAction(validationParameters);

                    ConfigureJwtBearer(
                        options,
                        validationParameters,
                        headerNames);
                })
            .Services;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "By design.")]
    private static void SetDefaultPolicies(AuthorizationOptions options, ICollection<string>? validScopes)
    {
        AuthorizationPolicyBuilder policyBuilder = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser();

        if (validScopes != null && validScopes.Count > 0)
        {
            // Allow backdoor authentication with default scope
            // it's not a security issue because this scope will never exist in a real token (and it also
            // have a randomly generated part, just in case)
            validScopes.Add(BackdoorAuthenticationMiddleware.DefaultScope);

            policyBuilder.RequireAnyScope(validScopes);
        }

        options.DefaultPolicy = options.FallbackPolicy = policyBuilder.Build();
    }

    private static void ConfigureJwtBearer(
        JwtBearerOptions options,
        TokenValidationParameters tokenValidationParameters,
        IEnumerable<string>? headerNames = null)
    {
        options.TokenValidationParameters = tokenValidationParameters;

        _headersHelper = new HeadersHelper(headerNames);

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                string? jwtToken = _headersHelper.GetTokenFromHeaders(context.HttpContext.Request.Headers);

                if (jwtToken != null)
                {
                    context.Token = jwtToken;
                    return Task.CompletedTask;
                }

                context.NoResult();
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = context =>
            {
                ErrorLoggingHelper.LogAuthenticationException(context);
                return Task.CompletedTask;
            }
        };
    }
}
