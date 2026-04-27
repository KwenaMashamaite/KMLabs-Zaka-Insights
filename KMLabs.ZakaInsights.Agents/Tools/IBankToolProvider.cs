using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools
{
    /// <summary>
    /// Implemented once per bank. Exposes the bank's operations as <see cref="AIFunction"/>
    /// instances that the agent can call. Adding a new bank integration means adding a new
    /// implementation of this interface — no other agent code changes.
    /// </summary>
    public interface IBankToolProvider
    {
        /// <summary>
        /// A human-readable name for the bank (e.g. "Capitec", "Discovery").
        /// Used in tool descriptions so the LLM knows which bank each tool belongs to.
        /// </summary>
        string BankName { get; }

        /// <summary>
        /// Returns all AI-callable functions this bank exposes.
        /// </summary>
        IReadOnlyList<AIFunction> GetTools();
    }
}
