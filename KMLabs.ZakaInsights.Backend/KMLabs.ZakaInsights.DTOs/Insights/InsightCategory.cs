namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Category totals and an additive decomposition of the change between comparable periods.</summary>
public sealed record InsightCategory(
    string Name, string Flow, decimal Current, decimal? Previous, decimal? Change, decimal? PercentChange,
    int Count, int? PreviousCount, decimal? Average, decimal? PreviousAverage,
    decimal? FrequencyImpact, decimal? AverageImpact, IReadOnlyList<InsightMerchant> Merchants,
    string Explanation);
