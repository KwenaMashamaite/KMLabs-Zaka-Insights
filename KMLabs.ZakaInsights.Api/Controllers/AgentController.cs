using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides the financial insights agent chat endpoint.
    /// </summary>
    [ApiController]
    [Route("api/agent")]
    [Authorize]
    public sealed class AgentController : ControllerBase
    {
        private readonly IFinancialInsightsAgent _agent;
        private readonly ILogger<AgentController> _logger;

        /// <summary>
        /// Creates a new agent controller.
        /// </summary>
        /// <param name="agent">The financial insights agent used to process chat messages.</param>
        /// <param name="logger">The logger used for chat request diagnostics.</param>
        public AgentController(
            IFinancialInsightsAgent agent,
            ILogger<AgentController> logger)
        {
            _agent = agent;
            _logger = logger;
        }

        /// <summary>
        /// Sends a message to the financial insights agent and streams the response
        /// as Server-Sent Events (SSE).
        /// </summary>
        /// <remarks>
        /// Each SSE event carries a text chunk. The final event carries the session
        /// identifier in the format <c>[SESSION:&lt;id&gt;]</c>. Persist this value
        /// and pass it as <c>sessionId</c> on the next request to continue the conversation.
        /// </remarks>
        /// <param name="request">The user message and optional session identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        [HttpPost("chat")]
        [Produces("text/event-stream")]
        public async Task Chat([FromBody] AgentChatRequest request, CancellationToken ct)
        {
            Response.Headers.ContentType = "text/event-stream";
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection = "keep-alive";

            _logger.LogInformation(
                "Agent chat requested. SessionId: {SessionId}",
                request.SessionId ?? "(new)");

            try
            {
                await foreach (var chunk in _agent.StreamAsync(request.Message, request.SessionId, ct))
                {
                    var line = $"data: {EscapeSseData(chunk)}\n\n";
                    var bytes = Encoding.UTF8.GetBytes(line);
                    await Response.Body.WriteAsync(bytes, ct);
                    await Response.Body.FlushAsync(ct);
                }

                // Signal the end of the stream.
                var done = "data: [DONE]\n\n"u8.ToArray();
                await Response.Body.WriteAsync(done, ct);
                await Response.Body.FlushAsync(ct);
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogInformation(ex, "Agent chat stream cancelled by client.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Agent chat stream failed.");

                var error = $"data: [ERROR] {EscapeSseData(ex.Message)}\n\n";
                var bytes = Encoding.UTF8.GetBytes(error);
                await Response.Body.WriteAsync(bytes, ct);
                await Response.Body.FlushAsync(ct);
            }
        }

        /// <summary>
        /// Parses the session ID out of the sentinel chunk emitted at the end of a stream.
        /// Returns null if the chunk is not a session sentinel.
        /// </summary>
        /// <param name="chunk">The streamed response chunk to inspect.</param>
        /// <returns>The session identifier when the chunk contains one; otherwise, <see langword="null" />.</returns>
        public static string? TryParseSessionId(string chunk)
        {
            if (chunk.StartsWith(AgentRunnerService.SessionIdPrefix, StringComparison.Ordinal) &&
                chunk.EndsWith(AgentRunnerService.SessionIdSuffix, StringComparison.Ordinal))
            {
                return chunk[AgentRunnerService.SessionIdPrefix.Length..^AgentRunnerService.SessionIdSuffix.Length];
            }

            return null;
        }

        // SSE data lines must not contain raw newlines — replace with a space.
        private static string EscapeSseData(string value) =>
            value.Replace("\n", " ").Replace("\r", string.Empty);
    }
}
