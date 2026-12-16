namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>The saved restrictions and effective catalog shown by both Financial Chat clients.</summary>
/// <param name="DisabledScopes">The explicit capability, sub-area or operation keys disabled by the user.</param>
/// <param name="Operations">The supported operations with their effective permission state.</param>
/// <param name="EnabledWriteOperations">Exact supported create, update or delete keys explicitly enabled by the user.</param>
public sealed record AgentToolPermissionsSettings(
    IReadOnlyList<string> DisabledScopes, IReadOnlyList<AgentToolPermissionOperation> Operations,
    IReadOnlyList<string> EnabledWriteOperations);
