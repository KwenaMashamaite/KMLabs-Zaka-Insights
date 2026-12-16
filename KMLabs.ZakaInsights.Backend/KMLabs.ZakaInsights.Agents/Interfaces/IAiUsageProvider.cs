using KMLabs.ZakaInsights.DTOs.Settings;

namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>Reads provider-reported usage and costs without exposing customer content.</summary>
public interface IAiUsageProvider
{
    /// <summary>Gets the provider key.</summary>
    string Key { get; }
    /// <summary>Gets an exact provider-scope report for the UTC interval.</summary>
    Task<AiUsageProviderReport> GetAsync(DateOnly from, DateOnly untilExclusive, bool includeUsage, CancellationToken ct);
}
