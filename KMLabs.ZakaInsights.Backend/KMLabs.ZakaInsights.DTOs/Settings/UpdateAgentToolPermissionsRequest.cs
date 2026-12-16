using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Updates disabled Financial Chat scopes and explicit write opt-ins for the authenticated account.</summary>
public sealed class UpdateAgentToolPermissionsRequest
{
    /// <summary>Gets the complete set of keys to deny; unsupported keys are rejected.</summary>
    [Required]
    [MaxLength(128)]
    public IReadOnlyList<string>? DisabledScopes { get; init; }

    /// <summary>Gets the exact write operations explicitly enabled, or null to keep the current opt-ins.</summary>
    [MaxLength(128)]
    public IReadOnlyList<string>? EnabledWriteOperations { get; init; }
}
