namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>A sealed group of pending writes reviewed together but committed independently.</summary>
/// <param name="Id">The one-use group decision identifier.</param>
/// <param name="SessionId">The originating Financial Chat session.</param>
/// <param name="Items">The immutable membership shown to the user.</param>
public sealed record AgentWriteApprovalGroup(string Id, string SessionId, IReadOnlyList<AgentWriteApproval> Items);
