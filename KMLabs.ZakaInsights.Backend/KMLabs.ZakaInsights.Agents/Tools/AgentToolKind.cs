namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>The kind of access required by an assistant tool.</summary>
public enum AgentToolKind
{
    /// <summary>Reads only the current user's data.</summary>
    Read,
    /// <summary>Creates a new owned record.</summary>
    Create,
    /// <summary>Updates an existing owned record.</summary>
    Update,
    /// <summary>Deletes an existing owned record.</summary>
    Delete
}
