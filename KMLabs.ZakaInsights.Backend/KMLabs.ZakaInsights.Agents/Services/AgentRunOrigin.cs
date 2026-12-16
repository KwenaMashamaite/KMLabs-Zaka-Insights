namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>The server-resolved presentation context for one assistant execution.</summary>
public enum AgentRunOrigin
{
    /// <summary>No recognized current application caller.</summary>
    Unknown,
    /// <summary>The interactive Web client.</summary>
    Web,
    /// <summary>The interactive Mobile client.</summary>
    Mobile,
    /// <summary>A headless run established only by the backend.</summary>
    System
}
