using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Updates the explicit disabled Financial Chat scopes for the authenticated account.</summary>
public sealed class UpdateAgentToolPermissionsRequest
{
    /// <summary>Gets the complete set of keys to deny; unsupported keys are rejected.</summary>
    [Required]
    [MaxLength(128)]
    public IReadOnlyList<string>? DisabledScopes { get; init; }
}
