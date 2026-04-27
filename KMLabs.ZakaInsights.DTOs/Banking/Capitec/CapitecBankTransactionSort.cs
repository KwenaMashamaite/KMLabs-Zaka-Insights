using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Banking.Capitec
{
    public sealed record CapitecBankTransactionSort
    {
        public CapitecBankTransactionSortBy SortBy { get; init; } = CapitecBankTransactionSortBy.Date;
        public TransactionSortDirection Direction { get; init; } = TransactionSortDirection.Ascending;
    }
}
