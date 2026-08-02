using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Integrations;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Resolves verified accounts that can be connected to another KMLabs application.
    /// </summary>
    public sealed class KmlabsIntegrationService : IKmlabsIntegrationService
    {
        private readonly IAuthService _authService;

        /// <summary>
        /// Creates the integration account resolver.
        /// </summary>
        /// <param name="authService">The authentication service that grants scoped user access.</param>
        public KmlabsIntegrationService(IAuthService authService)
        {
            _authService = authService;
        }

        /// <inheritdoc />
        public async Task<KmlabsAccountReference?> FindVerifiedAccountAsync(
            string email,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var authorization = await _authService
                .GrantIntegrationAccessAsync(email, ct);
            if (authorization is null)
            {
                return null;
            }

            return new KmlabsAccountReference(
                authorization.Profile.Id,
                authorization.Profile.Email,
                authorization);
        }
    }
}
