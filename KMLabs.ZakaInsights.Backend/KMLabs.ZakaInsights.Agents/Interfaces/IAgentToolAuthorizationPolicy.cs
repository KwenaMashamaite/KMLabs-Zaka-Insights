using KMLabs.ZakaInsights.Agents.Permissions;

namespace KMLabs.ZakaInsights.Agents.Interfaces
{
    /// <summary>
    /// Defines the maximum agent-tool access an application role may receive, independently of the
    /// narrower grants selected by an account.
    /// </summary>
    public interface IAgentToolAuthorizationPolicy
    {
        /// <summary>Determines whether a role may use one kind of tool in a capability sub-area.</summary>
        /// <param name="role">The application role assigned to the account running the agent.</param>
        /// <param name="capabilityKey">The stable capability key.</param>
        /// <param name="subAreaKey">The stable capability sub-area key.</param>
        /// <param name="kind">The requested read or write operation kind.</param>
        /// <returns><see langword="true" /> when the role's authorization ceiling permits the tool.</returns>
        bool Allows(
            AgentRole role,
            string capabilityKey,
            string subAreaKey,
            AgentPermissionKind kind);
    }
}
