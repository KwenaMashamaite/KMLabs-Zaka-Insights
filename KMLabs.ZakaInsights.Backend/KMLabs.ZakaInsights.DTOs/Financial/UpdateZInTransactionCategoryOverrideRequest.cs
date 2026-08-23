namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record UpdateZInTransactionCategoryOverrideRequest(
        string Category,
        bool ApplyToMatchingTransactions = false,
        bool ApplyToFutureTransactions = false);
}
