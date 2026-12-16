namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>An app-configured monthly threshold, not a provider limit.</summary>
/// <param name="ThresholdBudgetUsd">The app-configured monitoring threshold for the UTC month.</param>
/// <param name="MonthToDateReportedUsd">The verified provider project cost for the UTC month to date.</param>
/// <param name="UsedPercent">The percentage of the configured monitoring budget used.</param>
/// <param name="CrossedThresholds">The configured percentages reached in the current UTC month.</param>
/// <param name="ProviderLimitStatus">Whether a provider-enforced limit can be verified.</param>
public sealed record AiUsageBudgetStatus(decimal? ThresholdBudgetUsd, decimal? MonthToDateReportedUsd, decimal? UsedPercent, IReadOnlyList<int> CrossedThresholds, string ProviderLimitStatus);
