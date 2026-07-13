using KMLabs.ZakaInsights.DTOs.Settings;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides access to the signed-in user's automated budget report delivery preference.
    /// </summary>
    public interface IBudgetDocumentDeliverySettingsService
    {
        /// <summary>
        /// Gets the effective automated report delivery schedule, including configured default values.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The effective report delivery schedule.</returns>
        Task<BudgetDocumentDeliverySettings> GetAsync(CancellationToken ct = default);

        /// <summary>
        /// Validates and saves an automated report delivery schedule for the signed-in user.
        /// </summary>
        /// <param name="request">The default-selection or user-specific schedule to save.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The effective saved report delivery schedule.</returns>
        Task<BudgetDocumentDeliverySettings> UpdateAsync(
            UpdateBudgetDocumentDeliverySettings request,
            CancellationToken ct = default);
    }
}
