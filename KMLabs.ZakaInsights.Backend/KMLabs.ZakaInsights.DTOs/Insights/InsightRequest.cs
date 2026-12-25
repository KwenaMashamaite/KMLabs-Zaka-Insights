using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Financial activity scope; account selectors are validated against the signed-in user's accounts.</summary>
public sealed record InsightRequest(
    DateTime FromDate,
    DateTime ToDate,
    IReadOnlyList<string>? Providers,
    IReadOnlyList<ZInCreditAccountReference>? Accounts,
    ZInTransactionFilter? Filter,
    bool UseLatestCoveredDay = false);
