namespace KMLabs.ZakaInsights.Agents.Options;

/// <summary>Host-only credentials and explicit project scope for provider billing telemetry.</summary>
public sealed class OpenAiUsageOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "AiUsage:OpenAI";
    /// <summary>Gets or sets the dedicated organization Admin credential used for usage reports.</summary>
    public string? AdminApiKey { get; set; }
    /// <summary>Gets or sets the exact project ID to report; organization-wide fallback is prohibited.</summary>
    public string? ProjectId { get; set; }
    /// <summary>Gets or sets an optional local USD monitoring threshold, not a provider budget.</summary>
    public decimal? MonthlyBudgetUsd { get; set; }
    /// <summary>Gets or sets the percentages whose first monthly threshold crossing is recorded.</summary>
    public int[] Thresholds { get; set; } = [50, 80, 100];
}
