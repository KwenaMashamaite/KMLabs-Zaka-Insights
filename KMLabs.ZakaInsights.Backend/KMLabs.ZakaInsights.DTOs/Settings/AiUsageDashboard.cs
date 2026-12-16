namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Assistant usage for a bounded UTC window; provider billing and app attribution are kept separate.</summary>
/// <param name="From">The first included UTC date.</param>
/// <param name="UntilExclusive">The UTC date that ends the interval and is not included.</param>
/// <param name="ProviderReport">The usage and cost as reported by the configured provider.</param>
/// <param name="LocalWorkloads">The separately measured application workloads, with no billed cost inferred.</param>
/// <param name="Budget">The current UTC month monitoring thresholds.</param>
public sealed record AiUsageDashboard(DateOnly From, DateOnly UntilExclusive, AiUsageProviderReport ProviderReport, IReadOnlyList<AiUsageWorkloadPoint> LocalWorkloads, AiUsageBudgetStatus Budget);
