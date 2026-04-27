using System.ComponentModel;
using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Banking.Capitec
{
    public sealed record CapitecBankTransactionSort
    {
        [Description("The field to sort by. Defaults to Date.")]
        public CapitecBankTransactionSortBy SortBy { get; init; } = CapitecBankTransactionSortBy.Date;

        [Description("Sort direction. Defaults to Ascending.")]
        public TransactionSortDirection Direction { get; init; } = TransactionSortDirection.Ascending;
    }
}
