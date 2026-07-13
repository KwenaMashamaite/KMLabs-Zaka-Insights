namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides request-consistent access to configured application feature states.
    /// </summary>
    public interface IFeatureAvailabilityService
    {
        /// <summary>
        /// Determines whether a named application feature is enabled for the current request.
        /// </summary>
        /// <param name="featureName">The stable feature name to evaluate.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns><c>true</c> when the feature is enabled; otherwise, <c>false</c>.</returns>
        Task<bool> IsEnabledAsync(string featureName, CancellationToken ct = default);
    }
}
