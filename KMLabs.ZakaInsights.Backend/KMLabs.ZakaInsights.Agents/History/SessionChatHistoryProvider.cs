using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;
using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <summary>
    /// Adapts user-owned ZakaInsights conversation history to the Microsoft Agents history pipeline.
    /// Each agent session is associated with a stable identifier and authenticated owner before
    /// messages are read from or written to the configured history service.
    /// </summary>
    public sealed class SessionChatHistoryProvider : ChatHistoryProvider
    {
        private readonly IChatHistoryService _chatHistoryService;
        private readonly ChatContextManager _context;
        private readonly ProviderSessionState<SessionState> _sessionState;

        /// <summary>
        /// Creates a user-owned agent history provider.
        /// </summary>
        /// <param name="chatHistoryService">The user-owned conversation history service.</param>
        /// <param name="context">Selects model-facing context for this request without changing storage.</param>
        public SessionChatHistoryProvider(IChatHistoryService chatHistoryService, ChatContextManager context)
        {
            _chatHistoryService = chatHistoryService;
            _context = context;
            _sessionState = new ProviderSessionState<SessionState>(
                stateInitializer: _ => throw new InvalidOperationException(
                    "The chat session must be initialized for an authenticated user."),
                stateKey: nameof(SessionChatHistoryProvider));
        }

        /// <summary>
        /// Starts a new conversation owned by the supplied user.
        /// </summary>
        /// <param name="session">The agent session receiving the conversation state.</param>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <param name="ct">Stops creation when cancellation is requested.</param>
        /// <returns>A task that represents initialization of the owned conversation.</returns>
        public async Task StartSessionAsync(
            AgentSession session,
            string userId,
            CancellationToken ct = default)
        {
            var sessionId = await _chatHistoryService.CreateAsync(userId, ct);
            _sessionState.SaveState(session, new SessionState(sessionId, userId));
        }

        /// <summary>
        /// Returns the stable session ID for the given agent session.
        /// </summary>
        /// <param name="session">The initialized agent session.</param>
        /// <returns>The opaque conversation identifier associated with the session.</returns>
        /// <exception cref="InvalidOperationException">The agent session has not been initialized for a user.</exception>
        public string GetSessionId(AgentSession session) =>
            _sessionState.GetOrInitializeState(session).SessionId;

        /// <summary>
        /// Stores a completed customer-visible turn for the conversation associated with an agent session.
        /// </summary>
        /// <param name="session">The initialized agent session.</param>
        /// <param name="prompt">The submitted customer prompt.</param>
        /// <param name="images">The images attached to the prompt.</param>
        /// <param name="response">The completed structured assistant response.</param>
        /// <param name="ct">Stops persistence when cancellation is requested.</param>
        /// <returns>A task that represents storage of the visible transcript entries.</returns>
        public Task StoreTranscriptTurnAsync(
            AgentSession session,
            string prompt,
            IReadOnlyList<AgentChatImage> images,
            FinancialChatResponse response,
            CancellationToken ct = default)
        {
            var state = _sessionState.GetOrInitializeState(session);
            return _chatHistoryService.AppendTranscriptTurnAsync(
                state.UserId,
                state.SessionId,
                prompt,
                images,
                response,
                ct);
        }

        /// <summary>
        /// Restores a prior session when it exists and is owned by the supplied user.
        /// </summary>
        /// <param name="session">The agent session receiving the restored state.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <param name="ct">Stops restoration when cancellation is requested.</param>
        /// <returns><see langword="true"/> when the owned conversation was restored.</returns>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        public async Task<bool> RestoreSessionAsync(
            AgentSession session,
            string sessionId,
            string userId,
            CancellationToken ct = default)
        {
            if (await _chatHistoryService.ReadAsync(userId, sessionId, ct) == null)
            {
                return false;
            }

            _sessionState.SaveState(session, new SessionState(sessionId, userId));
            return true;
        }

        /// <summary>Preserves reconciled write outcomes for the next turn without duplicating the interrupted prompt.</summary>
        /// <param name="session">The owned session.</param>
        /// <param name="confirmed">Records whose changes were confirmed by the service.</param>
        /// <param name="outcomeUnknown">Whether a started write requires verification before retry.</param>
        /// <param name="ct">Bounds recovery persistence independently of the interrupted request.</param>
        public Task RecordInterruptedWriteContextAsync(AgentSession session,
            IReadOnlyList<FinancialChatRecordDestination> confirmed, bool outcomeUnknown, CancellationToken ct)
        {
            var state = _sessionState.GetOrInitializeState(session);
            var ids = string.Join(", ", confirmed.Select(item => $"{item.Kind}: {item.RecordId}"));
            var text = $"The previous response was interrupted. Confirmed committed records: {ids}. " +
                (outcomeUnknown ? "A started write could not be confirmed. Verify its outcome before retrying. " : string.Empty) +
                "Do not repeat previous writes or tell the user that interrupting rolled them back.";
            return _chatHistoryService.AppendAsync(state.UserId, state.SessionId,
                [new ChatMessage(ChatRole.Assistant, text)], ct);
        }

        protected override async ValueTask<IEnumerable<ChatMessage>> ProvideChatHistoryAsync(
            InvokingContext context,
            CancellationToken cancellationToken = default)
        {
            var state = _sessionState.GetOrInitializeState(context.Session);
            var history = await _chatHistoryService.ReadAsync(
                state.UserId, state.SessionId, cancellationToken) ?? [];
            return await _context.SelectAsync(
                state.UserId, state.SessionId, history.ToArray(), context.RequestMessages, cancellationToken);
        }

        protected override async ValueTask StoreChatHistoryAsync(
            InvokedContext context,
            CancellationToken cancellationToken = default)
        {
            var state = _sessionState.GetOrInitializeState(context.Session);
            var newMessages = context.RequestMessages.Concat(context.ResponseMessages ?? []);
            await _chatHistoryService.AppendAsync(
                state.UserId,
                state.SessionId,
                newMessages,
                cancellationToken);

            _sessionState.SaveState(context.Session, state);
        }

        /// <summary>
        /// Identifies the user-owned conversation attached to an agent session.
        /// </summary>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="userId">The authenticated owner identifier.</param>
        public sealed class SessionState(string sessionId, string userId)
        {
            /// <summary>Gets the opaque conversation identifier.</summary>
            [JsonPropertyName("sessionId")]
            public string SessionId { get; } = sessionId;

            /// <summary>Gets the authenticated owner identifier.</summary>
            [JsonPropertyName("userId")]
            public string UserId { get; } = userId;
        }
    }
}
