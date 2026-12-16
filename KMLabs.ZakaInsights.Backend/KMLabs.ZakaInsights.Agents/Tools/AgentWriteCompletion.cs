using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>The outcome of a trusted commit, optionally with a service-returned record destination.</summary>
/// <param name="Applied">Whether the authorized mutation completed.</param>
/// <param name="Destination">An exact destination obtained from the successful service result.</param>
public sealed record AgentWriteCompletion(bool Applied, FinancialChatRecordDestination? Destination = null);
