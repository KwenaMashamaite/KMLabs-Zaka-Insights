using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Updates only the signed-in account's Financial Chat context strategy.</summary>
public sealed class UpdateChatContextSettingsRequest
{
    /// <summary>Gets the stable key from the currently available strategies.</summary>
    [Required]
    [StringLength(32)]
    public string StrategyKey { get; init; } = string.Empty;
}
