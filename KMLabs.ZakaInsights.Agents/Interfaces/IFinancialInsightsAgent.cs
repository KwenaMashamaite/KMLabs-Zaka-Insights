namespace KMLabs.ZakaInsights.Agents.Interfaces
{
    /// <summary>
    /// Runs the financial insights agent for a given user session.
    /// </summary>
    public interface IFinancialInsightsAgent
    {
        /// <summary>
        /// Streams the agent's response token-by-token.
        /// </summary>
        /// <param name="message">The user's message.</param>
        /// <param name="sessionId">
        /// An opaque session identifier from a previous response.
        /// Pass null to start a new conversation.
        /// </param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>
        /// An async stream of text chunks followed by a final sentinel chunk
        /// containing the session identifier (prefixed with "[SESSION:").
        /// </returns>
        IAsyncEnumerable<string> StreamAsync(
            string message,
            string? sessionId,
            CancellationToken ct = default);
    }
}
