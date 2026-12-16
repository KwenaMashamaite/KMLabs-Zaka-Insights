namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>A short-lived server-issued proposal rendered separately from model-authored chat content.</summary>
/// <param name="Id">The opaque one-time decision identifier.</param>
/// <param name="SessionId">The conversation the decision must match.</param>
/// <param name="Operation">The supported operation display label.</param>
/// <param name="Target">A safe display label for the exact affected record.</param>
/// <param name="Changes">Safe proposed values and effects produced by the registered provider.</param>
/// <param name="ExpiresAt">The expiry of this decision.</param>
public sealed record AgentWriteApproval(
    string Id, string SessionId, string Operation, string Target,
    IReadOnlyList<string> Changes, DateTimeOffset ExpiresAt);
