using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Updates only the authenticated user's behavior after Financial Chat voice input.</summary>
public sealed class UpdateChatDictationSettingsRequest
{
    /// <summary>Gets the selected review or automatic-send mode.</summary>
    [Required]
    [StringLength(12)]
    public string Mode { get; init; } = string.Empty;
}
