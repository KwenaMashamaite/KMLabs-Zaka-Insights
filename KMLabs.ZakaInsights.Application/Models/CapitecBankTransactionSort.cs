namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record CapitecBankTransactionSort
    {
        public CapitecBankTransactionSortBy SortBy { get; init; } = CapitecBankTransactionSortBy.Date;
        public TransactionSortDirection Direction { get; init; } = TransactionSortDirection.Ascending;
    }
}
