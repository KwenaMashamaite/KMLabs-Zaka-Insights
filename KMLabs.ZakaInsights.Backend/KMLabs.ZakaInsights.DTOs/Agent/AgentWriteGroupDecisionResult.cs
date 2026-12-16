namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The group's decision and independent per-operation execution outcomes.</summary>
/// <param name="Decision">Accepted, rejected or unavailable.</param>
/// <param name="Items">One result per operation when the full group was claimed.</param>
public sealed record AgentWriteGroupDecisionResult(string Decision, IReadOnlyList<AgentWriteGroupItemResult> Items);
