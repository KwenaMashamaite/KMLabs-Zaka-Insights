namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Compact account-scoped activity, current financial position, and ranked findings.</summary>
public sealed record InsightSnapshot(
    InsightPeriod Period, InsightPeriod Comparison, InsightMovement? Movement, InsightMovement? PreviousMovement,
    IReadOnlyList<InsightCategory> Categories, IReadOnlyList<InsightFinding> Findings,
    InsightPosition Position, int AccountCount, bool AllAccounts, IReadOnlyList<string> AvailableMonths);
