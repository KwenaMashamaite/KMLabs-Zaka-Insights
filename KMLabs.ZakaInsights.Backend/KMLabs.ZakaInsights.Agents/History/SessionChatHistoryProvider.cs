using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <summary>
    /// An in-memory, per-session chat history provider.
    /// Each session is identified by a stable string key that the caller
    /// can persist and pass back to resume a conversation.
    /// </summary>
    public sealed class SessionChatHistoryProvider : ChatHistoryProvider
    {
        private readonly UserChatSessionStore _store;
        private readonly ProviderSessionState<SessionState> _sessionState;

        /// <summary>
        /// Creates a user-owned agent history provider.
        /// </summary>
        /// <param name="store">The user-owned conversation store.</param>
        public SessionChatHistoryProvider(UserChatSessionStore store)
        {
            _store = store;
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
        public void StartSession(AgentSession session, string userId)
        {
            var sessionId = _store.Create(userId);
            _sessionState.SaveState(session, new SessionState(sessionId, userId));
        }

        /// <summary>
        /// Returns the stable session ID for the given agent session.
        /// </summary>
        public string GetSessionId(AgentSession session) =>
            _sessionState.GetOrInitializeState(session).SessionId;

        /// <summary>
        /// Restores a prior session when it exists and is owned by the supplied user.
        /// </summary>
        /// <param name="session">The agent session receiving the restored state.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <returns><see langword="true"/> when the owned conversation was restored.</returns>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        public bool RestoreSession(AgentSession session, string sessionId, string userId)
        {
            if (!_store.TryRead(userId, sessionId, out _))
            {
                return false;
            }

            _sessionState.SaveState(session, new SessionState(sessionId, userId));
            return true;
        }

        protected override ValueTask<IEnumerable<ChatMessage>> ProvideChatHistoryAsync(
            InvokingContext context,
            CancellationToken cancellationToken = default)
        {
            var state = _sessionState.GetOrInitializeState(context.Session);
            _store.TryRead(state.UserId, state.SessionId, out var messages);
            return new(messages);
        }

        protected override ValueTask StoreChatHistoryAsync(
            InvokedContext context,
            CancellationToken cancellationToken = default)
        {
            var state = _sessionState.GetOrInitializeState(context.Session);
            var newMessages = context.RequestMessages.Concat(context.ResponseMessages ?? []);
            _store.Append(state.UserId, state.SessionId, newMessages);

            _sessionState.SaveState(context.Session, state);
            return default;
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
