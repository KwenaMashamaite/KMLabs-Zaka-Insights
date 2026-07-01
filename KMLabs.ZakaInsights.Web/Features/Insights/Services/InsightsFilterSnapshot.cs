using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.Web.Features.Insights.Services
{
    public sealed record InsightsFilterSnapshot(
        IReadOnlyList<string> ProviderKeys,
        IReadOnlyList<string> AccountNumbers,
        string? AccountType,
        DateTime? FromDate,
        DateTime? ToDate,
        string? Category,
        string? Description,
        bool? IsCredit,
        decimal? MinimumAmount,
        decimal? MaximumAmount,
        string SortBy,
        TransactionSortDirection SortDirection,
        bool FiltersExpanded,
        bool SortExpanded,
        DateTime? CategoryFromDate,
        DateTime? CategoryToDate);
}
