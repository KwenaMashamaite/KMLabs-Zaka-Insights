using System.Security.Cryptography;
using System.Text;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.DTOs.Integrations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Establishes trusted, user-scoped access for other KMLabs applications.
    /// </summary>
    [ApiController]
    [AllowAnonymous]
    [Route("api/integrations/kmlabs")]
    public sealed class KmlabsIntegrationsController : ControllerBase
    {
        private const string IntegrationKeyHeader = "X-KMLabs-Integration-Key";

        private readonly IKmlabsIntegrationService _integrationService;
        private readonly KmlabsIntegrationOptions _options;

        /// <summary>
        /// Creates the trusted KMLabs integration controller.
        /// </summary>
        /// <param name="integrationService">The verified-account resolver.</param>
        /// <param name="options">The trusted integration configuration.</param>
        public KmlabsIntegrationsController(
            IKmlabsIntegrationService integrationService,
            IOptions<KmlabsIntegrationOptions> options)
        {
            _integrationService = integrationService;
            _options = options.Value;
        }

        /// <summary>
        /// Resolves a verified account and grants short-lived user-scoped ZakaInsights access.
        /// </summary>
        /// <param name="request">The shared account email address.</param>
        /// <param name="ct">Stops the lookup when the caller disconnects.</param>
        /// <returns>The verified account reference when a matching account exists.</returns>
        [HttpPost("accounts/resolve")]
        public async Task<IActionResult> ResolveAccount(
            KmlabsAccountLookupRequest request,
            CancellationToken ct)
        {
            if (!HasValidIntegrationKey())
            {
                return Unauthorized(ApiResponse<object>.ErrorResponse(
                    "The integration request could not be authorized."));
            }

            var account = await _integrationService.FindVerifiedAccountAsync(request.Email, ct);
            if (account is null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse(
                    "A matching verified account could not be connected."));
            }

            return Ok(ApiResponse<KmlabsAccountReference>.SuccessResponse(
                "Verified account resolved successfully.",
                account));
        }

        private bool HasValidIntegrationKey()
        {
            var suppliedKey = Request.Headers[IntegrationKeyHeader].ToString();
            if (string.IsNullOrWhiteSpace(suppliedKey)
                || string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                return false;
            }

            var suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey));
            var configuredHash = SHA256.HashData(Encoding.UTF8.GetBytes(_options.ApiKey));

            return CryptographicOperations.FixedTimeEquals(suppliedHash, configuredHash);
        }
    }
}
