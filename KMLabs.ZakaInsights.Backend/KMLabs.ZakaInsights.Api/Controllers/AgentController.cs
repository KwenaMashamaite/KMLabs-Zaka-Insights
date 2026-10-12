using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using KMLabs.ZakaInsights.Application.Security;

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
        private readonly IChatHistoryService _chatHistoryService;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>
        /// Creates a new agent controller.
        /// </summary>
        /// <param name="agent">The financial insights agent used to process chat messages.</param>
        /// <param name="logger">The logger used for chat request diagnostics.</param>
        /// <param name="chatHistoryService">The service that manages retained conversations.</param>
        /// <param name="currentUser">The authenticated user context.</param>
        public AgentController(
            IFinancialInsightsAgent agent,
            ILogger<AgentController> logger,
            IChatHistoryService chatHistoryService,
            ICurrentUserContext currentUser)
        {
            _agent = agent;
            _logger = logger;
            _chatHistoryService = chatHistoryService;
            _currentUser = currentUser;
        }

        /// <summary>
        /// Lists persistent conversations owned by the signed-in user.
        /// </summary>
        /// <param name="ct">Stops the history query when the request is cancelled.</param>
        /// <returns>
        /// The persistence availability flag and retained conversation summaries ordered by latest activity.
        /// When persistence is disabled, the response contains an empty list.
        /// </returns>
        [HttpGet("sessions")]
        public async Task<ActionResult<AgentChatHistoryState>> GetSessions(CancellationToken ct)
        {
            var sessions = _chatHistoryService.PersistentStorageEnabled
                ? await _chatHistoryService.ListAsync(_currentUser.UserId, ct)
                : [];
            return Ok(new AgentChatHistoryState
            {
                PersistentStorageEnabled = _chatHistoryService.PersistentStorageEnabled,
                Sessions = sessions
            });
        }

        /// <summary>
        /// Gets the complete customer-visible transcript for an owned persistent conversation.
        /// </summary>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="ct">Stops the history query when the request is cancelled.</param>
        /// <returns>
        /// The retained conversation, <see cref="NotFoundResult"/> when unavailable,
        /// or <see cref="ForbidResult"/> when it belongs to another user.
        /// </returns>
        [HttpGet("sessions/{sessionId}")]
        public async Task<ActionResult<AgentChatSession>> GetSession(
            string sessionId,
            CancellationToken ct)
        {
            if (!_chatHistoryService.PersistentStorageEnabled)
            {
                return NotFound();
            }

            try
            {
                var session = await _chatHistoryService.GetTranscriptAsync(
                    _currentUser.UserId,
                    sessionId,
                    ct);
                return session == null ? NotFound() : Ok(session);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>
        /// Replaces the generated title of a retained conversation owned by the signed-in user.
        /// </summary>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="request">The validated customer-selected conversation title.</param>
        /// <param name="ct">Stops the update when the request is cancelled.</param>
        /// <returns>
        /// <see cref="NoContentResult"/> after the title is updated,
        /// <see cref="NotFoundResult"/> when the conversation is unavailable,
        /// or <see cref="ForbidResult"/> when it belongs to another user.
        /// </returns>
        [HttpPut("sessions/{sessionId}/title")]
        public async Task<IActionResult> UpdateSessionTitle(
            string sessionId,
            [FromBody] UpdateAgentChatSessionTitleRequest request,
            CancellationToken ct)
        {
            if (!_chatHistoryService.PersistentStorageEnabled)
            {
                return NotFound();
            }

            try
            {
                var updated = await _chatHistoryService.UpdateTitleAsync(
                    _currentUser.UserId,
                    sessionId,
                    request.Title,
                    ct);
                return updated ? NoContent() : NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>
        /// Permanently deletes a retained conversation owned by the signed-in user.
        /// </summary>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="ct">Stops the deletion when the request is cancelled.</param>
        /// <returns>
        /// <see cref="NoContentResult"/> after deletion, <see cref="NotFoundResult"/> when unavailable,
        /// or <see cref="ForbidResult"/> when the conversation belongs to another user.
        /// </returns>
        [HttpDelete("sessions/{sessionId}")]
        public async Task<IActionResult> DeleteSession(string sessionId, CancellationToken ct)
        {
            if (!_chatHistoryService.PersistentStorageEnabled)
            {
                return NotFound();
            }

            try
            {
                var deleted = await _chatHistoryService.DeleteAsync(
                    _currentUser.UserId,
                    sessionId,
                    ct);
                return deleted ? NoContent() : NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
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
