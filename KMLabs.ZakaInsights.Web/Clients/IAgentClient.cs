using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Web.Clients
{
    /// <summary>
    /// Exchanges messages with the financial insights agent.
    /// </summary>
    public interface IAgentClient
    {
        /// <summary>
        /// Sends a message and returns semantic financial response blocks.
        /// </summary>
        /// <param name="message">The customer's message.</param>
        /// <param name="images">The images for the assistant to inspect.</param>
        /// <param name="sessionId">The optional session identifier used to continue a conversation.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The structured response and session identifier.</returns>
        Task<AgentChatResponse> SendAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            CancellationToken ct = default);
    }
}
