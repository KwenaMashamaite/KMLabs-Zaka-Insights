namespace KMLabs.ZakaInsights.DataAccess.Settings.Entities;

/// <summary>Daily application usage without user identifiers or content.</summary>
public sealed class AiWorkloadUsage
{
    public DateOnly Day { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Workload { get; init; } = string.Empty;
    public long Requests { get; init; }
    public long RequestsWithUsage { get; init; }
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
}
