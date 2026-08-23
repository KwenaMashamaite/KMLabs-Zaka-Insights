namespace KMLabs.ZakaInsights.DTOs.Settings
{
    public sealed record FinancialSettings(
        bool InternalTransferMatchingEnabled,
        bool CrossBankTransferMatchingEnabled);
}
