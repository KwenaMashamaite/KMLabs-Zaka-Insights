namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Observed transaction description or name and its contribution.</summary>
public sealed record InsightMerchant(string Name, decimal Amount, int Count, decimal PreviousAmount, int PreviousCount);
