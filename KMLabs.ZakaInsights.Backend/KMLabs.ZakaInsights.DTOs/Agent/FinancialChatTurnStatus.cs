namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The settled outcome of an owner-scoped interactive turn.</summary>
/// <param name="State">Running, completed, interrupted, failed, or unknown.</param>
/// <param name="SessionId">The owned session allocated or restored for the turn.</param>
/// <param name="Reply">The previously completed reply, if completion won the race.</param>
/// <param name="ConfirmedWrites">Record destinations for confirmed writes before interruption.</param>
/// <param name="WriteOutcomeUnknown">Indicates a started mutation whose outcome could not be confirmed.</param>
public sealed record FinancialChatTurnStatus(
    string State,
    string? SessionId = null,
    AgentChatResponse? Reply = null,
    IReadOnlyList<FinancialChatRecordDestination>? ConfirmedWrites = null,
    bool WriteOutcomeUnknown = false);
