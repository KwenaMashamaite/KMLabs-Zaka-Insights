namespace KMLabs.ZakaInsights.Web.Clients
{
    /// <summary>
    /// Streams responses from the financial insights agent via Server-Sent Events.
    /// </summary>
    public interface IAgentClient
    {
        /// <summary>
        /// Sends a message and streams back text chunks.
        /// The final chunk contains the session ID in the format [SESSION:&lt;id&gt;].
        /// </summary>
        IAsyncEnumerable<string> StreamAsync(
            string message,
            string? sessionId,
            CancellationToken ct = default);
    }
}
