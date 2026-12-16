namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>The coarse access level derived from a capability's sub-area read and write grants.</summary>
    public enum AgentAccessLevel
    {
        /// <summary>No sub-area grants any access.</summary>
        None = 0,

        /// <summary>Every supported read is granted and no writes are granted.</summary>
        ReadOnly = 1,

        /// <summary>Every supported write is granted and no reads are granted.</summary>
        WriteOnly = 2,

        /// <summary>Every supported read and write is granted.</summary>
        ReadWrite = 3,

        /// <summary>Any other mix of sub-area grants.</summary>
        Custom = 4
    }
}
