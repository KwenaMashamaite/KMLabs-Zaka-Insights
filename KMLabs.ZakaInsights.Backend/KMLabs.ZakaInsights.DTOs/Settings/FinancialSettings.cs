using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>Represents the user's financial-data interpretation and reporting preferences.</summary>
    /// <param name="InternalTransferMatchingEnabled">Whether transfers between the user's accounts are matched.</param>
    /// <param name="CrossBankTransferMatchingEnabled">Whether transfers between the user's banks are matched.</param>
    /// <param name="SpendingAnalysisPeriod">The number of completed budget periods included in report comparisons.</param>
    public sealed record FinancialSettings(
        bool InternalTransferMatchingEnabled,
        bool CrossBankTransferMatchingEnabled,
        SpendingAnalysisPeriod SpendingAnalysisPeriod = SpendingAnalysisPeriod.PreviousMonth);
}
