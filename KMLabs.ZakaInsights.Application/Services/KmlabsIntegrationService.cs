using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DTOs.Integrations;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Resolves verified accounts that can be connected to another KMLabs application.
    /// </summary>
    public sealed class KmlabsIntegrationService : IKmlabsIntegrationService
    {
        private readonly AuthDbContext _authDb;

        /// <summary>
        /// Creates the integration account resolver.
        /// </summary>
        /// <param name="authDb">The authentication data context.</param>
        public KmlabsIntegrationService(AuthDbContext authDb)
        {
            _authDb = authDb;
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

            var normalizedEmail = email.Trim().ToUpperInvariant();
            var account = await _authDb.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    user => user.NormalizedEmail == normalizedEmail && user.EmailVerified,
                    ct);

            return account is null
                ? null
                : new KmlabsAccountReference(account.Id, account.Email);
        }
    }
}
