namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record UpdateZInTransactionDescriptionOverrideRequest(
        string Description,
        bool ApplyToMatchingTransactions = false);
}
