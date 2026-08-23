namespace KMLabs.ZakaInsights.Api.Auth;

/// <summary>
/// Configures API-key authentication for trusted personal access token validation requests.
/// </summary>
public sealed class IntegrationApiKeyOptions
{
    /// <summary>
    /// Gets the configuration section name.
    /// </summary>
    public const string SectionName = "IntegrationApiKey";

    /// <summary>
    /// Gets or sets the shared API key required from trusted token-validation providers.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}
