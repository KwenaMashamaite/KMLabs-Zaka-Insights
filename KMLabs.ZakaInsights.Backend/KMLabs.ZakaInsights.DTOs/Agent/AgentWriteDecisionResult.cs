namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>A typed, non-model-generated result for a consumed decision.</summary>
/// <param name="Status">Applied, rejected or unavailable, with no implied success on failure.</param>
public sealed record AgentWriteDecisionResult(string Status);
