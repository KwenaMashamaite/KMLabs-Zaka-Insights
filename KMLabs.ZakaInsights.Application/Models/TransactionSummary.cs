namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record TransactionSummary(
        string Name,
        decimal Total,
        IReadOnlyList<TransactionSummaryItem> Items);
}
