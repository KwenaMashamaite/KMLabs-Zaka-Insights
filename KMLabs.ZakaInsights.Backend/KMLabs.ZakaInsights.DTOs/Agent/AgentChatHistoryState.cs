namespace KMLabs.ZakaInsights.DTOs.Agent
{
    /// <summary>
    /// Describes persistent chat availability and the signed-in user's retained conversations.
    /// </summary>
    public sealed record AgentChatHistoryState
    {
        /// <summary>Gets whether database-backed chat history is enabled.</summary>
        public bool PersistentStorageEnabled { get; init; }

        /// <summary>Gets the retained conversations ordered by latest activity.</summary>
        public IReadOnlyList<AgentChatSessionSummary> Sessions { get; init; } = [];
    }
}
