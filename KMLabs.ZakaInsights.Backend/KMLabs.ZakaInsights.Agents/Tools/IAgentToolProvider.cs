using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools
{
    /// <summary>
    /// Supplies a cohesive set of financial-data tools to the insights agent.
    /// </summary>
    public interface IAgentToolProvider
    {
        /// <summary>
        /// Gets the customer-facing name of the financial capability exposed by this provider.
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Creates the functions that the financial insights agent can invoke.
        /// </summary>
        /// <returns>The functions exposed by this provider.</returns>
        IReadOnlyList<AIFunction> GetTools();
    }
}
