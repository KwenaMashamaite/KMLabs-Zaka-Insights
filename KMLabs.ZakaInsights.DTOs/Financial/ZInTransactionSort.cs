using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInTransactionSort(
        ZInTransactionSortBy SortBy,
        TransactionSortDirection Direction);
}
