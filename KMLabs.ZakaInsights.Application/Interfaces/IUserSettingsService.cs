using KMLabs.ZakaInsights.DTOs.Settings;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    public interface IUserSettingsService
    {
        Task<FinancialSettings> GetFinancialSettingsAsync(CancellationToken ct = default);

        Task<FinancialSettings> UpdateFinancialSettingsAsync(
            FinancialSettings settings,
            CancellationToken ct = default);

        Task<bool> IsInternalTransferMatchingEnabledAsync(CancellationToken ct = default);

        Task<bool> IsCrossBankTransferMatchingEnabledAsync(CancellationToken ct = default);
    }
}
