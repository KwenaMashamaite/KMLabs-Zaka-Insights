using Microsoft.Extensions.Configuration;

namespace KMLabs.ZakaInsights.Application.Extensions;

/// <summary>
/// Provides strict access to application feature states during service registration.
/// </summary>
public static class FeatureFlagConfigurationExtensions
{
    /// <summary>
    /// Gets an explicitly configured feature state.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="featureName">The stable feature name.</param>
    /// <returns>The configured enabled or disabled state.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the feature has no configured state.</exception>
    public static bool GetRequiredFeatureState(
        this IConfiguration configuration,
        string featureName)
    {
        var configuredValue = configuration.GetValue<bool?>(
            $"FeatureManagement:{featureName}");

        return configuredValue ?? throw new InvalidOperationException(
            $"FeatureManagement:{featureName} must explicitly specify true or false.");
    }
}
