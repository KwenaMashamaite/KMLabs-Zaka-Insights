using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>An explicit interactive decision on one server-issued proposal.</summary>
public sealed class DecideAgentWriteApprovalRequest
{
    /// <summary>The current conversation's opaque server identifier.</summary>
    [Required]
    [MaxLength(64)]
    public string SessionId { get; init; } = string.Empty;

    /// <summary>True to execute the exact proposed write, false to reject without applying changes.</summary>
    public bool Approve { get; init; }
}
