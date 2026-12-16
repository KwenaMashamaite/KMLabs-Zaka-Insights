namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>The role ceiling understood by the ZakaInsights permission service.</summary>
public enum AgentRole
{
    /// <summary>No authenticated, verified account was resolved.</summary>
    None,
    /// <summary>A regular authenticated ZakaInsights account.</summary>
    User
}
