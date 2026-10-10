using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Interfaces
{
    /// <summary>
    /// Runs the financial insights agent for a given user session.
    /// </summary>
    public interface IFinancialInsightsAgent
    {
        /// <summary>
        /// Produces a structured financial response for the supplied message.
        /// </summary>
        /// <param name="message">The user's message.</param>
        /// <param name="images">The images supplied for financial analysis.</param>
        /// <param name="sessionId">
        /// An opaque session identifier from a previous response.
        /// Pass null to start a new conversation.
        /// </param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The structured response and session identifier used to continue the conversation.</returns>
        Task<AgentChatResponse> RunAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            CancellationToken ct = default);
    }
}
