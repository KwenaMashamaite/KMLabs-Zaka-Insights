namespace KMLabs.ZakaInsights.DTOs.Agent
{
    /// <summary>
    /// Contains a retained AI conversation and its customer-visible transcript.
    /// </summary>
    public sealed record AgentChatSession
    {
        /// <summary>Gets the opaque conversation identifier.</summary>
        public required string SessionId { get; init; }

        /// <summary>Gets the customer-visible conversation title.</summary>
        public required string Title { get; init; }

        /// <summary>Gets the UTC time of the conversation's latest activity.</summary>
        public DateTime UpdatedAt { get; init; }

        /// <summary>Gets the retained customer and assistant messages.</summary>
        public IReadOnlyList<AgentChatHistoryMessage> Messages { get; init; } = [];
    }
}
