using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
        /// Sends a message to the financial insights agent and returns semantic response blocks.
        /// </summary>
        /// <remarks>
        /// Persist the returned session identifier and pass it as <c>sessionId</c> on the
        /// next request to continue the conversation.
        /// </remarks>
        /// <param name="request">The user message, optional image, and optional session identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The structured financial answer and conversation session identifier.</returns>
        [HttpPost("chat")]
        [ProducesResponseType(typeof(AgentChatResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AgentChatResponse>> Chat(
            [FromBody] AgentChatRequest request,
            CancellationToken ct)
        {
            _logger.LogInformation(
                "Agent chat requested. SessionId: {SessionId}",
                request.SessionId ?? "(new)");

            try
            {
                var response = await _agent.RunAsync(request.Message, request.Images, request.SessionId, ct);
                return Ok(response);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }
    }
}
