namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Inclusive period and whether imported statements support a complete comparison.</summary>
public sealed record InsightPeriod(DateTime From, DateTime To, bool Complete, bool HasRecords);
