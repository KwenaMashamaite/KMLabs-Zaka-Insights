using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides client-visible application feature states.
    /// </summary>
    [ApiController]
    [Route("api/features")]
    [Authorize]
    public sealed class FeaturesController : ControllerBase
    {
        private readonly IFeatureAvailabilityService _featureAvailability;

        /// <summary>
        /// Creates a feature-state controller.
        /// </summary>
        /// <param name="featureAvailability">The service used to evaluate configured features.</param>
        public FeaturesController(IFeatureAvailabilityService featureAvailability)
        {
            _featureAvailability = featureAvailability;
        }

        /// <summary>
        /// Gets all feature states that may influence the authenticated client experience.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The current client-visible feature states.</returns>
        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken ct)
        {
            var states = new List<FeatureState>(FeatureNames.ClientVisible.Count);
            foreach (var featureName in FeatureNames.ClientVisible)
            {
                states.Add(new FeatureState(
                    featureName,
                    await _featureAvailability.IsEnabledAsync(featureName, ct)));
            }

            return Ok(ApiResponse<IReadOnlyCollection<FeatureState>>.SuccessResponse(
                "Feature states retrieved successfully.",
                states));
        }
    }
}
