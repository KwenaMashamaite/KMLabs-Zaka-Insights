using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Api.Auth;

/// <summary>
/// Authenticates trusted third-party requests using the configured KMLabs integration API key.
/// </summary>
public sealed class IntegrationApiKeyAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    /// <summary>
    /// Gets the integration API key authentication scheme name.
    /// </summary>
    public const string SchemeName = "IntegrationApiKey";

    /// <summary>
    /// Gets the request header used to supply the integration API key.
    /// </summary>
    public const string HeaderName = "X-KMLabs-Integration-Key";

    private readonly IntegrationApiKeyOptions _integrationOptions;

    /// <summary>
    /// Creates an integration API key authentication handler.
    /// </summary>
    /// <param name="options">The authentication scheme options.</param>
    /// <param name="logger">The authentication logger factory.</param>
    /// <param name="encoder">The URL encoder.</param>
    /// <param name="integrationOptions">The trusted integration configuration.</param>
    public IntegrationApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<IntegrationApiKeyOptions> integrationOptions)
        : base(options, logger, encoder)
    {
        _integrationOptions = integrationOptions.Value;
    }

    /// <inheritdoc />
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var suppliedKey = Request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(suppliedKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (string.IsNullOrWhiteSpace(_integrationOptions.ApiKey))
        {
            return Task.FromResult(AuthenticateResult.Fail(
                "Integration API key authentication is not configured."));
        }

        var suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey));
        var configuredHash = SHA256.HashData(
            Encoding.UTF8.GetBytes(_integrationOptions.ApiKey));

        if (!CryptographicOperations.FixedTimeEquals(suppliedHash, configuredHash))
        {
            return Task.FromResult(AuthenticateResult.Fail(
                "Invalid integration API key."));
        }

        var claims = new[]
        {
            new Claim("credential_type", "integration_api_key")
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
