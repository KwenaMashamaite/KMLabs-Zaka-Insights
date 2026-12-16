using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Permissions;

namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>
    /// Applies role-based ceilings to agent capabilities. Account-selected grants can narrow this
    /// access but can never exceed it.
    /// </summary>
    public sealed class RoleAgentToolAuthorizationPolicy : IAgentToolAuthorizationPolicy
    {
        private static readonly IReadOnlyDictionary<AgentRole, IReadOnlySet<string>>
            DeniedWriteScopesByRole =
                new Dictionary<AgentRole, IReadOnlySet<string>>
                {
                    [AgentRole.User] = new HashSet<string>(StringComparer.Ordinal)
                    {
                        "settings", "security", "admin", "authentication", "documents"
                    }
                };

        /// <inheritdoc />
        public bool Allows(
            AgentRole role,
            string capabilityKey,
            string subAreaKey,
            AgentPermissionKind kind)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(capabilityKey);
            ArgumentException.ThrowIfNullOrWhiteSpace(subAreaKey);

            if (role != AgentRole.User)
            {
                return false;
            }

            if (kind == AgentPermissionKind.Read)
            {
                return true;
            }

            return !DeniedWriteScopesByRole.TryGetValue(role, out var deniedScopes)
                || (!deniedScopes.Contains(capabilityKey)
                    && !deniedScopes.Contains($"{capabilityKey}.{subAreaKey}"));
        }
    }
}
