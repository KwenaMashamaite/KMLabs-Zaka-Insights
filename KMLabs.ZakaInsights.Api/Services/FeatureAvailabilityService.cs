using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.FeatureManagement;

namespace KMLabs.ZakaInsights.Api.Services
{
    /// <summary>
    /// Evaluates application features through the configured Microsoft feature manager.
    /// </summary>
    internal sealed class FeatureAvailabilityService : IFeatureAvailabilityService
    {
        private readonly IFeatureManagerSnapshot _featureManager;

        /// <summary>
        /// Creates a feature availability service with request-consistent feature values.
        /// </summary>
        /// <param name="featureManager">The Microsoft feature manager snapshot.</param>
        public FeatureAvailabilityService(IFeatureManagerSnapshot featureManager)
        {
            _featureManager = featureManager;
        }

        /// <inheritdoc />
        public Task<bool> IsEnabledAsync(string featureName, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return _featureManager.IsEnabledAsync(featureName);
        }
    }
}
