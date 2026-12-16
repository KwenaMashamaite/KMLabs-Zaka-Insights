using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.DTOs.Settings;

namespace KMLabs.ZakaInsights.Agents.Interfaces
{
    /// <summary>Resolves and persists one account's AI assistant tool permissions.</summary>
    public interface IAgentPermissionService
    {
        /// <summary>Resolves the account's permissions into an immutable set for agent-build-time gating.</summary>
        /// <param name="ownerUserId">The authenticated account identifier.</param>
        /// <param name="ct">A token used to cancel the query.</param>
        /// <returns>The resolved permission set, defaulting absent sub-areas to read-only.</returns>
        Task<AgentPermissionSet> GetPermissionSetAsync(string ownerUserId, CancellationToken ct = default);

        /// <summary>Gets the full catalog merged with the account's current grants for API consumers.</summary>
        /// <param name="ownerUserId">The authenticated account identifier.</param>
        /// <param name="ct">A token used to cancel the query.</param>
        /// <returns>Every capability and sub-area with its current grant and derived access level.</returns>
        Task<AgentPermissionSettings> GetSettingsAsync(string ownerUserId, CancellationToken ct = default);

        /// <summary>Validates against the catalog and persists the account's grants.</summary>
        /// <param name="ownerUserId">The authenticated account identifier.</param>
        /// <param name="request">The grants to persist.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The saved settings in the same shape returned by <see cref="GetSettingsAsync"/>.</returns>
        /// <exception cref="AgentPermissionValidationException">A supplied key is unknown, or a grant is unsupported.</exception>
        Task<AgentPermissionSettings> SaveSettingsAsync(
            string ownerUserId,
            SaveAgentPermissionsRequest request,
            CancellationToken ct = default);
    }
}
