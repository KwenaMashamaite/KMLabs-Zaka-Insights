namespace KMLabs.ZakaInsights.DTOs.Agent
{
    /// <summary>
    /// Represents a retained customer prompt or assistant response.
    /// </summary>
    public sealed record AgentChatHistoryMessage
    {
        /// <summary>Gets whether this entry was submitted by the customer.</summary>
        public bool IsUser { get; init; }

        /// <summary>Gets the customer's prompt text.</summary>
        public string Text { get; init; } = string.Empty;

        /// <summary>Gets images attached to the customer prompt.</summary>
        public IReadOnlyList<AgentChatImage> Images { get; init; } = [];

        /// <summary>Gets the structured assistant response.</summary>
        public FinancialChatResponse? Response { get; init; }
    }
}
