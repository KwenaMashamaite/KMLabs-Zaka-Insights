namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record DiscoveryBankTransactionSort
    {
        public DiscoveryBankTransactionSortBy SortBy { get; init; } = DiscoveryBankTransactionSortBy.Date;
        public TransactionSortDirection Direction { get; init; } = TransactionSortDirection.Ascending;
    }
}
