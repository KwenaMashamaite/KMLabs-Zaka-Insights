namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>A typed, non-model-generated result for a consumed decision.</summary>
/// <param name="Status">Applied, rejected or unavailable, with no implied success on failure.</param>
/// <param name="Destination">The exact record destination, present only on a verified successful write.</param>
public sealed record AgentWriteDecisionResult(string Status, FinancialChatRecordDestination? Destination = null);
