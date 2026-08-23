using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInTransactionQueryResult(
        IReadOnlyList<ZInTransaction> Transactions,
        IReadOnlyList<TransactionSummary> Summaries);
}
