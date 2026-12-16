namespace KMLabs.ZakaInsights.Agents.Tools
{
    /// <summary>Supplies a cohesive set of tagged tools from one ZakaInsights capability to an agent.</summary>
    public interface IAgentToolProvider
    {
        /// <summary>Gets the catalog capability key this provider supplies tools for.</summary>
        string CapabilityKey { get; }

        /// <summary>Creates the tagged functions an agent can invoke for this capability.</summary>
        /// <returns>The tools exposed by this provider, each tagged with its sub-area and kind.</returns>
        IReadOnlyList<AgentTool> GetTools();
    }
}
