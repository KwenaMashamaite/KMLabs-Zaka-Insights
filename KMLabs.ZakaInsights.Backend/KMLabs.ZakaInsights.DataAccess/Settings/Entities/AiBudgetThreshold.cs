namespace KMLabs.ZakaInsights.DataAccess.Settings.Entities;

/// <summary>One threshold crossed per provider project and UTC billing month.</summary>
public sealed class AiBudgetThreshold
{
    public string Provider { get; init; } = string.Empty;
    public string ProjectId { get; init; } = string.Empty;
    public DateOnly Month { get; init; }
    public int Threshold { get; init; }
}
