using KMLabs.ZakaInsights.DTOs.Settings;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides access to the signed-in user's payslip and budget setup reminder settings.
    /// </summary>
    public interface IPaySlipUploadReminderSettingsService
    {
        /// <summary>
        /// Gets the effective reminder settings, including configured default values.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The effective reminder settings.</returns>
        Task<PaySlipUploadReminderSettings> GetAsync(CancellationToken ct = default);

        /// <summary>
        /// Validates and saves reminder settings for the signed-in user.
        /// </summary>
        /// <param name="request">The reminder settings to save.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The effective saved reminder settings.</returns>
        Task<PaySlipUploadReminderSettings> UpdateAsync(
            UpdatePaySlipUploadReminderSettings request,
            CancellationToken ct = default);
    }
}
