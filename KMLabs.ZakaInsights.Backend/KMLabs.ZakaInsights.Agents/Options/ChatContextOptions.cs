namespace KMLabs.ZakaInsights.Agents.Options;

/// <summary>Administrator-controlled limits for optional Financial Chat context reduction.</summary>
public sealed class ChatContextOptions
{
    /// <summary>Gets the configuration section name.</summary>
    public const string SectionName = "ChatContext";

    /// <summary>Gets or sets the administrator's master gate. Defaults to false.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the available non-default strategy keys.</summary>
    public string[] AllowedStrategyKeys { get; set; } = ["sliding-window", "rolling-summary"];

    /// <summary>Gets or sets the target provider context budget, including the response.</summary>
    public int TokenLimit { get; set; } = 16_384;

    /// <summary>Gets or sets the headroom kept for the system prompt, schema and tool calls.</summary>
    public int SystemAndToolReserve { get; set; } = 6_144;

    /// <summary>Gets or sets the headroom kept for output generation.</summary>
    public int ResponseReserve { get; set; } = 2_048;

    /// <summary>Gets or sets the conservative estimate for an image or other media item.</summary>
    public int MediaTokenEstimate { get; set; } = 8_192;
}
