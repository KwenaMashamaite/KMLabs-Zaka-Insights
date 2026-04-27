namespace KMLabs.ZakaInsights.DTOs.Banking.Common
{
    public sealed record TransactionSummary(
        string Name,
        decimal Total,
        IReadOnlyList<TransactionSummaryItem> Items);
}
