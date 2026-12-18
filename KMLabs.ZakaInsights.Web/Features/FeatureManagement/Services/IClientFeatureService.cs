namespace KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services
{
    /// <summary>
    /// Provides cached access to feature states exposed by the application API.
    /// </summary>
    public interface IClientFeatureService
    {
        /// <summary>
        /// Determines whether a client-visible feature is currently enabled.
        /// </summary>
        /// <param name="featureName">The stable feature name to evaluate.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns><c>true</c> when the feature is enabled; otherwise, <c>false</c>.</returns>
        Task<bool> IsEnabledAsync(string featureName, CancellationToken ct = default);

        /// <summary>
        /// Gets the client-visible features explicitly reported as disabled, or none if unavailable.
        /// </summary>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The names of explicitly disabled features.</returns>
        Task<IReadOnlySet<string>> GetExplicitlyDisabledFeaturesAsync(CancellationToken ct = default);
    }
}
