namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>Persisted explicit restrictions and opt-ins; operation grants are computed by policy.</summary>
/// <param name="DisabledScopes">Capability, sub-area or exact operation denials.</param>
/// <param name="EnabledWriteOperations">Exact non-read operations explicitly enabled by the account.</param>
internal sealed record AgentToolPermissionPreferences(string[] DisabledScopes, string[] EnabledWriteOperations);
