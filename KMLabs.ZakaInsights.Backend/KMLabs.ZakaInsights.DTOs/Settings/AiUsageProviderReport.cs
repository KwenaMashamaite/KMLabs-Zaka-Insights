namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Provider-reported project usage and cost; null figures mean unavailable.</summary>
/// <param name="Provider">The configured provider key.</param>
/// <param name="Scope">The exact provider billing scope, not an app-only estimate.</param>
/// <param name="ProjectId">The verified requested project ID, when configured.</param>
/// <param name="Status">Whether the provider returned complete, partial, unavailable, or unsupported data.</param>
/// <param name="ReportedCost">The provider-reported cost, or null when unavailable.</param>
/// <param name="Currency">The currency supplied with the provider cost.</param>
/// <param name="Models">Provider-reported request and token totals by model.</param>
public sealed record AiUsageProviderReport(string Provider, string Scope, string? ProjectId, string Status, decimal? ReportedCost, string? Currency, IReadOnlyList<AiUsageProviderModel> Models);
