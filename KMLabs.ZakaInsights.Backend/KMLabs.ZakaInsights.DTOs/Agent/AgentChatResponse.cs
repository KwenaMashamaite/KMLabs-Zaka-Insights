namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Contains a structured financial assistant response and the session used to continue the conversation.
/// </summary>
/// <param name="SessionId">The opaque session identifier for the next conversation turn.</param>
/// <param name="Response">The semantic response blocks to render.</param>
/// <param name="Approval">A trusted pending write proposal, when this turn proposed one.</param>
/// <param name="ApprovalGroup">The sealed group of exact pending operations, when applicable.</param>
public sealed record AgentChatResponse(
    string SessionId,
    FinancialChatResponse Response,
    AgentWriteApproval? Approval = null,
    AgentWriteApprovalGroup? ApprovalGroup = null);
