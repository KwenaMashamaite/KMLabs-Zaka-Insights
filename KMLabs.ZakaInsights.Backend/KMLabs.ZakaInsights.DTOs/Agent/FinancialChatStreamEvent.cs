namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Carries a safe activity update or the terminal result of a financial chat stream.
/// </summary>
/// <param name="Kind">The activity, reply, or error event kind.</param>
/// <param name="Stage">An allowlisted activity code, when applicable.</param>
/// <param name="Reply">The same completed response returned by the JSON chat endpoint.</param>
/// <param name="StatusCode">A client-safe HTTP-equivalent status on a terminal failure.</param>
/// <param name="TraceReference">The support-safe server correlation reference on failures.</param>
public sealed record FinancialChatStreamEvent(
    string Kind,
    string? Stage = null,
    AgentChatResponse? Reply = null,
    int? StatusCode = null,
    string? TraceReference = null);
