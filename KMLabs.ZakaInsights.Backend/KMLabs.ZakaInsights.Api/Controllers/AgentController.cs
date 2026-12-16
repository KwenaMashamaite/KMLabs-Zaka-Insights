using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Approvals;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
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

        /// <summary>Clears saved conversations by their latest activity in the confirmed local date range.</summary>
        /// <param name="request">The jointly confirmed dates and time zone.</param>
        /// <param name="ct">Cancels the database operation.</param>
        /// <returns>The actual deleted conversation count, or a failure without a success count.</returns>
        [HttpPost("sessions/delete-range")]
        public async Task<ActionResult<DeleteChatHistoryRangeResult>> DeleteSessionRange(
            [FromBody] DeleteChatHistoryRangeRequest request,
            CancellationToken ct)
        {
            if (!_chatHistoryService.PersistentStorageEnabled)
            {
                return Conflict("Saved chat history is unavailable.");
            }

            if (!request.Confirmed || !ChatHistoryLocalDateRange.TryResolve(
                    request.StartDate, request.EndDate, request.TimeZoneId, out var start, out var end))
            {
                return BadRequest("Confirm a valid date range and time zone.");
            }

            var deleted = start == end
                ? 0
                : await _chatHistoryService.DeleteByActivityRangeAsync(_currentUser.UserId, start, end, ct);
            return Ok(new DeleteChatHistoryRangeResult { DeletedCount = deleted });
        }

        /// <summary>Consumes an explicit decision for an owned, pending Financial Chat write.</summary>
        /// <param name="approvalId">The opaque approval identifier.</param>
        /// <param name="request">The signed-in user's decision and original chat session.</param>
        /// <param name="approvals">The per-request server-side approval coordinator.</param>
        /// <param name="ct">Cancels the decision request.</param>
        /// <returns>A safe status. A stale or foreign identifier does not expose proposal details.</returns>
        [HttpPost("approvals/{approvalId}/decision")]
        public async Task<ActionResult<AgentWriteDecisionResult>> DecideWrite(
            string approvalId, [FromBody] DecideAgentWriteApprovalRequest request,
            [FromServices] FinancialChatWriteApprovalService approvals, CancellationToken ct)
        {
            using var referenceScope = BeginTrace(out _);
            if (!Guid.TryParseExact(approvalId, "N", out _))
            {
                return BadRequest();
            }

            if (_chatHistoryService.PersistentStorageEnabled)
            {
                try
                {
                    if (await _chatHistoryService.GetTranscriptAsync(_currentUser.UserId, request.SessionId, ct) is null)
                    {
                        return Ok(new AgentWriteDecisionResult("unavailable"));
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    return Ok(new AgentWriteDecisionResult("unavailable"));
                }
            }

            var outcome = await approvals.DecideAsync(approvalId, request, ct);
            if (outcome.Status == "applied" && outcome.Destination is { IsValid: true } destination)
            {
                await RetainWriteOutcomeAsync(request.SessionId, [destination], "Change applied.", ct);
            }

            return Ok(outcome);
        }

        /// <summary>Consumes one explicit decision on an immutable group of owned pending writes.</summary>
        /// <param name="groupId">The server-issued group identifier.</param>
        /// <param name="request">The exact complete reviewed membership and decision.</param>
        /// <param name="approvals">The authenticated approval coordinator.</param>
        /// <param name="ct">Cancels the request.</param>
        /// <returns>The group decision and separate operation outcomes.</returns>
        [HttpPost("approval-groups/{groupId}/decision")]
        public async Task<ActionResult<AgentWriteGroupDecisionResult>> DecideWriteGroup(
            string groupId, [FromBody] DecideAgentWriteGroupRequest request,
            [FromServices] FinancialChatWriteApprovalService approvals, CancellationToken ct)
        {
            using var referenceScope = BeginTrace(out _);
            if (!Guid.TryParseExact(groupId, "N", out _) || request.ItemIds is null ||
                request.ItemIds.Any(item => !Guid.TryParseExact(item, "N", out _)))
            {
                return BadRequest();
            }

            if (_chatHistoryService.PersistentStorageEnabled)
            {
                try
                {
                    if (await _chatHistoryService.GetTranscriptAsync(_currentUser.UserId, request.SessionId, ct) is null)
                    {
                        return Ok(new AgentWriteGroupDecisionResult("unavailable", []));
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    return Ok(new AgentWriteGroupDecisionResult("unavailable", []));
                }
            }

            var outcome = await approvals.DecideGroupAsync(groupId, request, ct);
            var destinations = outcome.Items.Where(item => item.Status == "applied")
                .Select(item => item.Destination).OfType<FinancialChatRecordDestination>()
                .Where(destination => destination.IsValid).Distinct().ToArray();
            if (destinations.Length > 0)
            {
                await RetainWriteOutcomeAsync(request.SessionId, destinations, "Confirmed changes.", ct);
            }

            return Ok(outcome);
        }

        private async Task RetainWriteOutcomeAsync(string sessionId, IReadOnlyList<FinancialChatRecordDestination> destinations,
            string summary, CancellationToken ct)
        {
            if (!_chatHistoryService.PersistentStorageEnabled)
            {
                return;
            }

            try
            {
                await _chatHistoryService.AppendAssistantTranscriptAsync(_currentUser.UserId, sessionId,
                    new FinancialChatResponse { Summary = summary, WriteDestinations = destinations }, ct);
            }
            catch (Exception exception)
            {
                // The business mutation is already committed. Do not misreport it or encourage retries.
                _logger.LogWarning("Could not retain a confirmed Financial Chat record destination. FailureType={FailureType}", exception.GetType().Name);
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
        /// <param name="activity">The request's session and reconciliation observer.</param>
        /// <param name="turns">The owner-scoped turn coordinator.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The structured financial answer and conversation session identifier.</returns>
        [HttpPost("chat")]
        [ProducesResponseType(typeof(AgentChatResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AgentChatResponse>> Chat(
            [FromBody] AgentChatRequest request,
            [FromServices] FinancialChatActivity activity,
            [FromServices] FinancialChatTurnCoordinator turns,
            CancellationToken ct)
        {
            using var referenceScope = BeginTrace(out _);
            using var origin = BeginOrigin();
            using var span = FinancialChatDiagnostics.Start("financial_chat.request");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var outcome = "complete";
            try
            {
                var response = await turns.RunAsync(_currentUser.UserId, request, activity,
                    token => _agent.RunAsync(request.Message, request.Images, request.SessionId, token), ct);
                return Ok(response);
            }
            catch (FinancialChatTurnConflictException)
            {
                outcome = "busy";
                return Conflict();
            }
            catch (UnauthorizedAccessException)
            {
                outcome = "denied";
                return Forbid();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                outcome = "cancelled";
                throw;
            }
            catch (OperationCanceledException)
            {
                outcome = "interrupted";
                return Conflict();
            }
            catch
            {
                outcome = "failed";
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
            finally
            {
                FinancialChatDiagnostics.Record(_logger, span, "chat.json", outcome, timer.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Streams safe progress and the regular structured reply for one Financial Chat turn.
        /// </summary>
        /// <param name="request">The same validated request accepted by the JSON chat action.</param>
        /// <param name="activity">The observer scoped to this authenticated request.</param>
        /// <param name="turns">The owner-scoped turn coordinator.</param>
        /// <param name="jsonOptions">The API's existing JSON serialization settings.</param>
        /// <param name="ct">Stops work if the client disconnects.</param>
        [HttpPost("chat/stream")]
        [Produces("application/x-ndjson")]
        public async Task StreamChat(
            [FromBody] AgentChatRequest request,
            [FromServices] FinancialChatActivity activity,
            [FromServices] FinancialChatTurnCoordinator turns,
            [FromServices] IOptions<JsonOptions> jsonOptions,
            CancellationToken ct)
        {
            using var referenceScope = BeginTrace(out var reference);
            using var origin = BeginOrigin();
            using var span = FinancialChatDiagnostics.Start("financial_chat.stream");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var outcome = "complete";
            Response.ContentType = "application/x-ndjson";
            Response.Headers.CacheControl = "no-store";
            Response.Headers["X-Accel-Buffering"] = "no";
            HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            var serializer = jsonOptions.Value.JsonSerializerOptions;
            activity.Observe((stage, token) => WriteChatEventAsync(
                new FinancialChatStreamEvent("activity", JsonNamingPolicy.CamelCase.ConvertName(stage.ToString())),
                serializer,
                token));

            try
            {
                var reply = await turns.RunAsync(_currentUser.UserId, request, activity,
                    token => _agent.RunAsync(request.Message, request.Images, request.SessionId, token), ct);
                await WriteChatEventAsync(new FinancialChatStreamEvent("reply", Reply: reply), serializer, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                outcome = "cancelled";
            }
            catch (OperationCanceledException)
            {
                outcome = "interrupted";
                await ReportStreamErrorAsync(StatusCodes.Status409Conflict, reference, serializer, ct);
            }
            catch (FinancialChatTurnConflictException)
            {
                outcome = "busy";
                await ReportStreamErrorAsync(StatusCodes.Status409Conflict, reference, serializer, ct);
            }
            catch (UnauthorizedAccessException)
            {
                outcome = "denied";
                await ReportStreamErrorAsync(StatusCodes.Status403Forbidden, reference, serializer, ct);
            }
            catch
            {
                outcome = "failed";
                await ReportStreamErrorAsync(StatusCodes.Status500InternalServerError, reference, serializer, ct);
            }
            finally
            {
                FinancialChatDiagnostics.Record(_logger, span, "chat.stream", outcome, timer.ElapsedMilliseconds);
            }
        }

        /// <summary>Requests interruption of one owned turn, then reports its confirmed outcome.</summary>
        [HttpPost("turns/{turnId:guid}/interrupt")]
        public async Task<ActionResult<FinancialChatTurnStatus>> InterruptTurn(Guid turnId,
            [FromServices] FinancialChatTurnCoordinator turns, CancellationToken ct)
        {
            Response.Headers.CacheControl = "no-store";
            return Ok(await turns.InterruptAsync(_currentUser.UserId, turnId, ct));
        }

        /// <summary>Gets the public identity presented in Financial Chat.</summary>
        /// <param name="agentOptions">The host-managed assistant settings.</param>
        /// <returns>The approved display name or the current product name.</returns>
        [HttpGet("identity")]
        public ActionResult<FinancialChatIdentity> GetIdentity([FromServices] IOptions<AgentOptions> agentOptions) =>
            Ok(agentOptions.Value.GetAssistantIdentity());

        private IDisposable BeginOrigin()
        {
            var header = Request.Headers[AgentRunContext.Header];
            return AgentRunContext.BeginInteractive(header.Count == 1 ? header[0] : null,
                User.Identity?.IsAuthenticated == true && User.HasClaim("credential_type", "session"));
        }

        private IDisposable BeginTrace(out string reference)
        {
            var header = Request.Headers[FinancialChatDiagnostics.Header];
            var scope = FinancialChatDiagnostics.BeginRequest(header.Count == 1 ? header[0] : null, out reference);
            Response.Headers[FinancialChatDiagnostics.Header] = reference;
            return scope;
        }

        private async Task ReportStreamErrorAsync(int statusCode, string reference, JsonSerializerOptions serializer, CancellationToken ct)
        {
            if (ct.IsCancellationRequested)
            {
                return;
            }

            if (!Response.HasStarted)
            {
                Response.StatusCode = statusCode;
                return;
            }

            await WriteChatEventAsync(new FinancialChatStreamEvent("error", StatusCode: statusCode, TraceReference: reference), serializer, ct);
        }

        private async ValueTask WriteChatEventAsync(
            FinancialChatStreamEvent payload,
            JsonSerializerOptions serializer,
            CancellationToken ct)
        {
            await Response.WriteAsync(JsonSerializer.Serialize(payload, serializer) + "\n", ct);
            await Response.Body.FlushAsync(ct);
        }
    }
}
