namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The outcome of one operation, which is not atomic with other approved writes.</summary>
/// <param name="Id">The reviewed approval identifier.</param>
/// <param name="Status">Applied, rejected, unavailable or unknown.</param>
/// <param name="Destination">The exact record destination, present only on a verified successful write.</param>
public sealed record AgentWriteGroupItemResult(string Id, string Status, FinancialChatRecordDestination? Destination = null);
