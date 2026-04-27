using System.ComponentModel;
using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransactionSort
    {
        [Description("The field to sort by. Defaults to Date.")]
        public DiscoveryBankTransactionSortBy SortBy { get; init; } = DiscoveryBankTransactionSortBy.Date;

        [Description("Sort direction. Defaults to Ascending.")]
        public TransactionSortDirection Direction { get; init; } = TransactionSortDirection.Ascending;
    }
}
