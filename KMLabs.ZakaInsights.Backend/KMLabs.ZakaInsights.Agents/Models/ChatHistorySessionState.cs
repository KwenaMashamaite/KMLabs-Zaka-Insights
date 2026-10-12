using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Models
{
    /// <summary>
    /// Represents the storage-neutral state of a user-owned chat session, including both the
    /// model-facing continuation history and the customer-visible structured transcript.
    /// </summary>
    public sealed record ChatHistorySessionState
    {
        /// <summary>Gets the opaque conversation identifier.</summary>
        public required string SessionId { get; init; }

        /// <summary>Gets the authenticated owner identifier.</summary>
        public required string UserId { get; init; }

        /// <summary>Gets the customer-visible title.</summary>
        public required string Title { get; init; }

        /// <summary>
        /// Gets the complete model-facing message sequence supplied when the agent continues the conversation.
        /// </summary>
        public IReadOnlyList<ChatMessage> AgentHistory { get; init; } = [];

        /// <summary>
        /// Gets the structured customer and assistant entries rendered when the conversation is reopened.
        /// </summary>
        public IReadOnlyList<AgentChatHistoryMessage> Transcript { get; init; } = [];

        /// <summary>Gets the UTC creation time.</summary>
        public DateTime CreatedAt { get; init; }

        /// <summary>
        /// Gets the UTC time of the latest activity, which is also the basis for retention expiry.
        /// </summary>
        public DateTime UpdatedAt { get; init; }
    }
}
