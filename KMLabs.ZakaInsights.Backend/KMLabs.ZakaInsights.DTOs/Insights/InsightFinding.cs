namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>A prioritised deterministic finding with the supporting facts needed for navigation.</summary>
public sealed record InsightFinding(
    string Type, string Category, string Title, string Explanation, decimal Impact, decimal? Current,
    decimal? Previous, decimal? PercentChange, string Sentiment, decimal Priority, string Reliability,
    InsightPeriod Period, string Destination, string? CategoryName = null, int? ItemId = null,
    int? BudgetId = null, DateTime? BudgetMonth = null, bool IsProjection = false);
