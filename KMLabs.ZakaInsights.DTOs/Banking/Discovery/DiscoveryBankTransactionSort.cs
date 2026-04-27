using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransactionSort
    {
        public DiscoveryBankTransactionSortBy SortBy { get; init; } = DiscoveryBankTransactionSortBy.Date;
        public TransactionSortDirection Direction { get; init; } = TransactionSortDirection.Ascending;
    }
}
