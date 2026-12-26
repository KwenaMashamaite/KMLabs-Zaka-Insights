namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Reported movement, with expenditure including separately charged bank fees.</summary>
public sealed record InsightMovement(decimal Income, decimal Spending, decimal Fees, decimal Net, decimal? PercentSpent);
