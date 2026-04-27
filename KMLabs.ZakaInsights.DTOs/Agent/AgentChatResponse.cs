namespace KMLabs.ZakaInsights.DTOs.Agent
{
    public sealed record AgentChatResponse(
        /// <summary>
        /// The session identifier to pass on the next request to continue the conversation.
        /// </summary>
        string SessionId,

        /// <summary>
        /// The full agent response text (used for non-streaming responses).
        /// </summary>
        string? Message = null);
}
