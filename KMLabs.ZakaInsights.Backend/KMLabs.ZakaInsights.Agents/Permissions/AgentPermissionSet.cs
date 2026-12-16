namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>
    /// An immutable, resolved snapshot of one account's agent permissions. Used at agent-build time to
    /// decide which tools may be exposed to the model. A sub-area not present here is denied.
    /// </summary>
    public sealed class AgentPermissionSet
    {
        private readonly IReadOnlyDictionary<(string Capability, string SubArea), (bool Read, bool Write)> _grants;
        private readonly IReadOnlyDictionary<(string Capability, string SubArea, string Operation), bool>
            _operationGrants;

        /// <summary>Initializes a new resolved permission set.</summary>
        /// <param name="grants">The resolved read and write grants keyed by capability and sub-area.</param>
        /// <param name="operationGrants">Explicit operation grants. Missing operations inherit their parent grant.</param>
        public AgentPermissionSet(
            IReadOnlyDictionary<(string Capability, string SubArea), (bool Read, bool Write)> grants,
            IReadOnlyDictionary<(string Capability, string SubArea, string Operation), bool>? operationGrants = null)
        {
            _grants = new Dictionary<(string, string), (bool, bool)>(grants);
            _operationGrants = operationGrants is null
                ? new Dictionary<(string, string, string), bool>()
                : new Dictionary<(string, string, string), bool>(operationGrants);
        }

        /// <summary>Determines whether reads are granted for the capability sub-area.</summary>
        /// <param name="capabilityKey">The capability key.</param>
        /// <param name="subAreaKey">The sub-area key.</param>
        /// <returns><see langword="true"/> when reads are granted; otherwise <see langword="false"/>.</returns>
        public bool CanRead(string capabilityKey, string subAreaKey)
        {
            return _grants.TryGetValue((capabilityKey, subAreaKey), out var grant) && grant.Read;
        }

        /// <summary>Determines whether writes are granted for the capability sub-area.</summary>
        /// <param name="capabilityKey">The capability key.</param>
        /// <param name="subAreaKey">The sub-area key.</param>
        /// <returns><see langword="true"/> when writes are granted; otherwise <see langword="false"/>.</returns>
        public bool CanWrite(string capabilityKey, string subAreaKey)
        {
            return _grants.TryGetValue((capabilityKey, subAreaKey), out var grant) && grant.Write;
        }

        /// <summary>Determines whether the given tool kind is granted for the capability sub-area.</summary>
        /// <param name="capabilityKey">The capability key.</param>
        /// <param name="subAreaKey">The sub-area key.</param>
        /// <param name="kind">The tool kind.</param>
        /// <returns><see langword="true"/> when the kind is granted; otherwise <see langword="false"/>.</returns>
        public bool Allows(string capabilityKey, string subAreaKey, AgentPermissionKind kind)
        {
            return kind == AgentPermissionKind.Read
                ? CanRead(capabilityKey, subAreaKey)
                : CanWrite(capabilityKey, subAreaKey);
        }

        /// <summary>Determines whether a specific operation is allowed by both parent and child grants.</summary>
        /// <param name="capabilityKey">The capability key.</param>
        /// <param name="subAreaKey">The sub-area key.</param>
        /// <param name="operationKey">The operation key.</param>
        /// <param name="kind">The operation's read or write kind.</param>
        /// <returns><see langword="true"/> only when the parent and operation grants both allow access.</returns>
        public bool Allows(
            string capabilityKey,
            string subAreaKey,
            string operationKey,
            AgentPermissionKind kind)
        {
            if (AgentCapabilityCatalog.FindOperation(capabilityKey, subAreaKey, operationKey)?.Kind != kind ||
                !Allows(capabilityKey, subAreaKey, kind))
            {
                return false;
            }

            if (_operationGrants.TryGetValue((capabilityKey, subAreaKey, operationKey), out var operationAllowed))
            {
                return operationAllowed;
            }

            // Writes require their own affirmative operation grant; switching on the parent cannot opt in to new writes.
            return kind == AgentPermissionKind.Read;
        }
    }
}
