namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Classifies a write for approval policy independently of the permission hierarchy.</summary>
public enum AgentMutationKind
{
    /// <summary>Creates an owned record.</summary>
    Create,
    /// <summary>Updates an existing owned record.</summary>
    Update,
    /// <summary>Deletes an existing owned record and always requires manual approval.</summary>
    Delete
}
