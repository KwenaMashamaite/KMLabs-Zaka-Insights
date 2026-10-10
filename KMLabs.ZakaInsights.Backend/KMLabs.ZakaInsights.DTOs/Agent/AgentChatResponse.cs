namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Contains a structured financial assistant response and the session used to continue the conversation.
/// </summary>
/// <param name="SessionId">The opaque session identifier for the next conversation turn.</param>
/// <param name="Response">The semantic response blocks to render.</param>
public sealed record AgentChatResponse(
    string SessionId,
    FinancialChatResponse Response);
