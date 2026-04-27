using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Agent
{
    public sealed record AgentChatRequest
    {
        /// <summary>
        /// The user's message to the agent.
        /// </summary>
        [Required]
        public string Message { get; init; } = string.Empty;

        /// <summary>
        /// An opaque session identifier returned from a previous response.
        /// Pass null to start a new conversation.
        /// </summary>
        public string? SessionId { get; init; }
    }
}
