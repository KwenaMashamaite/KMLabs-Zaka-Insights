using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Updates only how the signed-in user's Financial Chat opens.</summary>
public sealed class UpdateChatOpeningSettingsRequest
{
    /// <summary>Gets the selected new or last chat behavior.</summary>
    [Required]
    [StringLength(8)]
    public string Mode { get; init; } = string.Empty;
}
