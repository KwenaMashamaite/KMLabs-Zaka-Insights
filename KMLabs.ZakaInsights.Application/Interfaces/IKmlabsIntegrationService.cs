using KMLabs.ZakaInsights.DTOs.Integrations;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Resolves verified ZakaInsights accounts for trusted KMLabs integrations.
    /// </summary>
    public interface IKmlabsIntegrationService
    {
        /// <summary>
        /// Finds a verified account by its shared KMLabs email address.
        /// </summary>
        /// <param name="email">The account email address.</param>
        /// <param name="ct">Stops the lookup when the calling request is cancelled.</param>
        /// <returns>The verified account reference, or <see langword="null"/> when none exists.</returns>
        Task<KmlabsAccountReference?> FindVerifiedAccountAsync(
            string email,
            CancellationToken ct = default);
    }
}
