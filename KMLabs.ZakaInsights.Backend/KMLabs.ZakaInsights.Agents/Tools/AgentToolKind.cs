namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>The kind of access required by an assistant tool.</summary>
public enum AgentToolKind
{
    /// <summary>Reads only the current user's data.</summary>
    Read,
    /// <summary>Changes data; no operations of this kind are currently supported.</summary>
    Write
}
