using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>An explicit decision on the full group reviewed by the user.</summary>
public sealed class DecideAgentWriteGroupRequest
{
    /// <summary>The original chat session.</summary>
    [Required, MaxLength(64)]
    public string SessionId { get; init; } = string.Empty;

    /// <summary>The exact, complete set of reviewed approval identifiers.</summary>
    [Required, MinLength(1), MaxLength(12)]
    public string[] ItemIds { get; init; } = [];

    /// <summary>True to approve reviewed writes, false to reject the complete group.</summary>
    public bool Approve { get; init; }
}
