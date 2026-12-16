using KMLabs.ZakaInsights.Agents.Permissions;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools
{
    /// <summary>
    /// An agent function tagged with the sub-area and kind that gate it. The agent factory only exposes
    /// the underlying <see cref="Function"/> to the model when the account's permissions allow the tag.
    /// </summary>
    public sealed class AgentTool
    {
        /// <summary>Initializes a new tagged agent tool.</summary>
        /// <param name="subAreaKey">The catalog sub-area key that gates this tool.</param>
        /// <param name="operationKey">The catalog operation key that gates this tool.</param>
        /// <param name="kind">Whether the tool reads or writes data.</param>
        /// <param name="function">The invokable function surfaced to the model.</param>
        /// <param name="additionalPermissions">Additional capability grants required by the tool.</param>
        public AgentTool(
            string subAreaKey,
            string operationKey,
            AgentPermissionKind kind,
            AIFunction function,
            params AgentToolPermissionRequirement[] additionalPermissions)
        {
            SubAreaKey = subAreaKey;
            OperationKey = operationKey;
            Kind = kind;
            Function = function;
            AdditionalPermissions = additionalPermissions;
        }

        /// <summary>Gets the catalog sub-area key that gates this tool.</summary>
        public string SubAreaKey { get; }

        /// <summary>Gets the catalog operation key that gates this tool.</summary>
        public string OperationKey { get; }

        /// <summary>Gets whether the tool reads or writes data.</summary>
        public AgentPermissionKind Kind { get; }

        /// <summary>Gets the invokable function surfaced to the model.</summary>
        public AIFunction Function { get; }

        /// <summary>The trusted preview and commit path required for a write.</summary>
        public AgentWriteContract? WriteContract { get; init; }

        /// <summary>Gets any additional grants that must be present before exposing the tool.</summary>
        public IReadOnlyList<AgentToolPermissionRequirement> AdditionalPermissions { get; }

        /// <summary>Checks the primary tag and every additional requirement against a permission set.</summary>
        /// <param name="capabilityKey">The capability that owns this tool.</param>
        /// <param name="permissions">The resolved account grants.</param>
        /// <returns><see langword="true"/> only when every required grant is present.</returns>
        public bool IsAllowed(string capabilityKey, AgentPermissionSet permissions)
        {
            return permissions.Allows(capabilityKey, SubAreaKey, OperationKey, Kind) &&
                AdditionalPermissions.All(requirement => permissions.Allows(
                    requirement.CapabilityKey ?? capabilityKey,
                    requirement.SubAreaKey,
                    requirement.OperationKey,
                    requirement.Kind));
        }
    }
}
