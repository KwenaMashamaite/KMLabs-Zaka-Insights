namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>Identifies whether an agent tool reads data or modifies data.</summary>
    public enum AgentPermissionKind
    {
        /// <summary>A tool that only retrieves data.</summary>
        Read = 0,

        /// <summary>A tool that creates, updates, or deletes data.</summary>
        Write = 1
    }
}
