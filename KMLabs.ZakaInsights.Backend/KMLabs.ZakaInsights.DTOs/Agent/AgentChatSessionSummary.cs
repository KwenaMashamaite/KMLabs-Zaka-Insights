namespace KMLabs.ZakaInsights.DTOs.Agent
{
    /// <summary>
    /// Summarizes one retained AI conversation for the chat history list.
    /// </summary>
    public sealed record AgentChatSessionSummary
    {
        /// <summary>Gets the opaque conversation identifier.</summary>
        public required string SessionId { get; init; }

        /// <summary>Gets the customer-visible conversation title.</summary>
        public required string Title { get; init; }

        /// <summary>Gets the UTC time of the conversation's latest activity.</summary>
        public DateTime UpdatedAt { get; init; }
    }
}
